using IdentityService.Application.DTOs.Requests;
using IdentityService.Application.DTOs.Responses;
using IdentityService.Application.Common;
using IdentityService.Application.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;
using System.Text.Json;
using System.Net.Http.Headers;
using Data.Mongo;
using MongoDB.Driver;
using Data.Mongo.Entities;
using Microsoft.AspNetCore.SignalR;
using SharedPref.Hubs;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Configuration;


namespace IdentityService.API.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class AccountController : ControllerBase
    {
        private readonly IAccountService _accountService;
        private readonly IUserService _userService;
        private readonly MongoDbContext _mongoDbContext;
        private readonly IHubContext<NotificationHub> _hubContext;
        private readonly ILogger<AccountController> _logger;
        private readonly IConfiguration _configuration;

        public AccountController(IAccountService accountService, IUserService userService, MongoDbContext mongoDbContext, IHubContext<NotificationHub> hubContext, ILogger<AccountController> logger, IConfiguration configuration)
        {
            _accountService = accountService;
            _userService = userService;
            _mongoDbContext = mongoDbContext;
            _hubContext = hubContext;
            _logger = logger;
            _configuration = configuration;
        }

        [HttpPost("register")]
        public async Task<ActionResult<ApiResponse<AuthResponseDto>>> Register(RegisterAccountDto registerDto)
        {
            if (!ModelState.IsValid)
            {
                return BadRequest(ApiResponseHelper.CreateErrorResponse<AuthResponseDto>(ModelState));
            }

            var result = await _accountService.RegisterAsync(registerDto);
            if (result.Flag)
            {
                var accountId = result.Data?.Account.AccountId;
                if (accountId != null)
                {
                    // Map accountId to userId for notification
                    var userResult = await _userService.GetUserByAccountIdAsync(accountId.ToString());
                    if (userResult.Flag && userResult.Data != null)
                    {
                        await _hubContext.Clients.All.SendAsync("UserRegistered", userResult.Data.UserId);
                    }
                    else
                    {
                        await _hubContext.Clients.All.SendAsync("UserRegistered", accountId);
                    }
                }
            }
            if (!result.Flag)
            {
                return StatusCode(result.Code, result);
            }
            return Ok(result);
        }

        /*[HttpPost("registerWithFace")]
        public async Task<ActionResult<ApiResponse<AuthResponseDto>>> RegisterWithFace(RegisterAccountWithFaceDto registerDto)
        {

            var result = await _accountService.RegisterWithFaceAsync(registerDto);
            if (!result.Flag)
            {
                return StatusCode(result.Code, result);
            }
            return Ok(result);
        }*/
        [HttpPost("registerWithFace")]
        public async Task<ActionResult<ApiResponse<AuthResponseDto>>> RegisterWithFace([FromForm] RegisterAccountWithFaceDto registerDto)
        {
            try
            {
                if (!ModelState.IsValid)
                {
                    return BadRequest(ApiResponseHelper.CreateErrorResponse<AuthResponseDto>(ModelState));
                }

                if (registerDto.FaceImage != null && registerDto.FaceImage.Length > 0)
                {
                    var allowedTypes = new[] { "image/jpeg", "image/jpg", "image/png" };
                    if (!allowedTypes.Contains(registerDto.FaceImage.ContentType?.ToLower()))
                    {
                        return BadRequest(new ApiResponse<AuthResponseDto>
                        {
                            Flag = false,
                            Code = 400,
                            Message = "Only accept JPG, JPEG or PNG",
                            Data = null
                        });
                    }

                    if (registerDto.FaceImage.Length > 5 * 1024 * 1024)
                    {
                        return BadRequest(new ApiResponse<AuthResponseDto>
                        {
                            Flag = false,
                            Code = 400,
                            Message = "Must smaller than 5MB",
                            Data = null
                        });
                    }

                    try
                    {
                        var faceEmbedding = await GetFaceEmbeddingWithDuplicateCheckAsync(registerDto.FaceImage);

                        if (faceEmbedding.Data != null && faceEmbedding.Data.Length > 0)
                        {
                            registerDto.FaceEmbedding = faceEmbedding.Data;
                        }
                        else
                        {
                            return BadRequest(new ApiResponse<AuthResponseDto>
                            {
                                Flag = faceEmbedding.Flag,
                                Code = faceEmbedding.Code,
                                Message = faceEmbedding.Message,
                                Data = null
                            });
                        }
                    }
                    catch (HttpRequestException httpEx)
                    {
                        registerDto.FaceEmbedding = null;
                        return BadRequest(new ApiResponse<AuthResponseDto>
                        {
                            Flag = false,
                            Code = 503,
                            Message = "AI service not response",
                            Data = null
                        });
                    }
                    catch (Exception ex)
                    {
                        registerDto.FaceEmbedding = null;
                        return StatusCode(500, new ApiResponse<AuthResponseDto>
                        {
                            Flag = false,
                            Code = 500,
                            Message = "An error occurred while processing the face image",
                            Data = null
                        });
                    }
                }
                else
                {
                    registerDto.FaceEmbedding = null;
                    return BadRequest(new ApiResponse<AuthResponseDto>
                    {
                        Flag = false,
                        Code = 400,
                        Message = "Face image is required",
                        Data = null
                    });
                }

                var result = await _accountService.RegisterWithFaceAsync(registerDto);

                if (result.Flag)
                {
                    var accountId = result.Data?.Account.AccountId;
                    if (accountId != null)
                        await _hubContext.Clients.All.SendAsync("UserRegisteredWithFace", accountId);
                }
                if (!result.Flag)
                {
                    return StatusCode(result.Code, result);
                }

                if (registerDto.FaceEmbedding != null)
                {
                    return Ok(new ApiResponse<AuthResponseDto>
                    {
                        Flag = true,
                        Code = 200,
                        Message = "Ok",
                        Data = result.Data
                    });
                }
                else
                {
                    return BadRequest(new ApiResponse<AuthResponseDto>
                    {
                        Flag = false,
                        Code = 400,
                        Message = "Face embedding is null",
                        Data = null
                    });
                }

                //return Ok(result);
            }
            catch (Exception ex)
            {
                return StatusCode(500, new ApiResponse<AuthResponseDto>
                {
                    Flag = false,
                    Code = 500,
                    Message = "An error while register",
                    Data = null
                });
            }
        }

        [HttpPut("updateFace")]
        [Authorize]
        public async Task<ActionResult<ApiResponse<bool>>> UpdateFace([FromForm] UpdateFaceDto updateFaceDto)
        {         
            var subClaim = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;    
            if (string.IsNullOrEmpty(subClaim))
            {
                return BadRequest(ApiResponse<bool>.Fail(400, "Invalid token: missing user id"));
            }
            
            if (!Guid.TryParse(subClaim, out Guid accountId))
            {
                return BadRequest(ApiResponse<bool>.Fail(400, "Invalid token: user id is not a valid GUID"));
            }

            var accountResult = await _accountService.GetAccountByIdAsync(accountId);
            if (!accountResult.Flag || accountResult.Data == null)
            {
                return BadRequest(ApiResponse<bool>.Fail(404, "Account not found"));
            }
            
            updateFaceDto.AccountId = accountResult.Data.AccountId;
            
            try
            {
                if (!ModelState.IsValid)
                {
                    return BadRequest(ApiResponseHelper.CreateErrorResponse<bool>(ModelState));
                }

                if (updateFaceDto.FaceImage != null && updateFaceDto.FaceImage.Length > 0)
                {
                    var allowedTypes = new[] { "image/jpeg", "image/jpg", "image/png" };
                    if (!allowedTypes.Contains(updateFaceDto.FaceImage.ContentType?.ToLower()))
                    {
                        return BadRequest(new ApiResponse<bool>
                        {
                            Flag = false,
                            Code = 400,
                            Message = "Only accept JPG, JPEG or PNG",
                            Data = false
                        });
                    }

                    if (updateFaceDto.FaceImage.Length > 5 * 1024 * 1024)
                    {
                        return BadRequest(new ApiResponse<bool>
                        {
                            Flag = false,
                            Code = 400,
                            Message = "Must smaller than 5MB",
                            Data = false
                        });
                    }
                    try
                    {
                        var currentAccountEntity = await _mongoDbContext.Accounts
                            .Find(a => a.AccountId == updateFaceDto.AccountId.Value)
                            .FirstOrDefaultAsync();
                        var hasExistingFaceAuth = currentAccountEntity != null && 
                                                currentAccountEntity.FaceEmbedding != null && 
                                                currentAccountEntity.FaceEmbedding.Length > 0;
                        
                        var accountIdForAI = hasExistingFaceAuth ? updateFaceDto.AccountId.ToString() : null;
                        
                        var faceEmbedding = await GetFaceEmbeddingWithDuplicateCheckAsync(updateFaceDto.FaceImage, accountIdForAI);
                        
                        if (faceEmbedding.Data != null && faceEmbedding.Data.Length > 0)
                        {
                            updateFaceDto.FaceEmbedding = faceEmbedding.Data;
                        }
                        else
                        {
                            return BadRequest(new ApiResponse<bool>
                            {
                                Flag = faceEmbedding.Flag,
                                Code = faceEmbedding.Code,
                                Message = faceEmbedding.Message,
                                Data = false
                            });
                        }
                    }
                    catch (HttpRequestException httpEx)
                    {
                        updateFaceDto.FaceEmbedding = null;
                        return BadRequest(new ApiResponse<bool>
                        {
                            Flag = false,
                            Code = 503,
                            Message = "AI service not response",
                            Data = false
                        });
                    }
                    catch (Exception ex)
                    {
                        updateFaceDto.FaceEmbedding = null;
                        return StatusCode(500, new ApiResponse<bool>
                        {
                            Flag = false,
                            Code = 500,
                            Message = "An error occurred while processing the face image",
                            Data = false
                        });
                    }
                }
                else
                {
                    updateFaceDto.FaceEmbedding = null;
                    return BadRequest(new ApiResponse<bool>
                    {
                        Flag = false,
                        Code = 400,
                        Message = "Face image is required",
                        Data = false
                    });
                }

                var result = await _accountService.UpdateFaceAsync(updateFaceDto);

                if (result.Flag)
                {
                    await _hubContext.Clients.User(subClaim).SendAsync("UserFaceUpdated", updateFaceDto);
                }
                if (!result.Flag)
                {
                    return StatusCode(result.Code, result);
                }

                if (updateFaceDto.FaceEmbedding != null)
                {
                    return Ok(new ApiResponse<bool>
                    {
                        Flag = true,
                        Code = 200,
                        Message = "Ok",
                        Data = true
                    });
                }
                else
                {
                    return BadRequest(new ApiResponse<bool>
                    {
                        Flag = false,
                        Code = 400,
                        Message = "Face embedding is null",
                        Data = false
                    });
                }
            }
            catch (Exception ex)
            {
                return StatusCode(500, new ApiResponse<bool>
                {
                    Flag = false,
                    Code = 500,
                    Message = "An error while update",
                    Data = false
                });
            }
        }

        private async Task<FaceDto> GetFaceEmbeddingWithDuplicateCheckAsync(IFormFile imageFile, string? accountIdToUpdate = null)
        {
            const string aiServiceUrl = "https://lovely-integral-buck.ngrok-free.app/ai/enroll";

            var jsonContent = new FaceDto
            {
                Flag = false,
                Code = 500,
                Message = "An error occurred while processing the face image",
                Data = null
            };

            try
            {
                using var multipartFormContent = new MultipartFormDataContent();
                using var memoryStream = new MemoryStream();

                await imageFile.CopyToAsync(memoryStream);
                memoryStream.Position = 0;

                var streamContent = new StreamContent(memoryStream);
                streamContent.Headers.ContentDisposition = new ContentDispositionHeaderValue("form-data")
                {
                    Name = "file",
                    FileName = imageFile.FileName
                };
                streamContent.Headers.ContentType = new MediaTypeHeaderValue(imageFile.ContentType ?? "application/octet-stream");

                multipartFormContent.Add(streamContent, "file", imageFile.FileName);

                // Add accountId for UPDATE operations
                if (!string.IsNullOrEmpty(accountIdToUpdate))
                {
                    multipartFormContent.Add(new StringContent(accountIdToUpdate), "accountId");
                }

                using var httpClient = new HttpClient();
                httpClient.Timeout = TimeSpan.FromSeconds(30); // Set timeout

                var response = await httpClient.PostAsync(aiServiceUrl, multipartFormContent);

                if (response.IsSuccessStatusCode)
                {
                    var jsonResponse = await response.Content.ReadAsStringAsync();

                    var embeddingResponse = JsonSerializer.Deserialize<EmbeddingResponse>(jsonResponse,
                        new JsonSerializerOptions { PropertyNameCaseInsensitive = true });
                    var faceDto = new FaceDto
                    {
                        Flag = true,
                        Code = 200,
                        Message = "Face embedding retrieved successfully",
                        Data = embeddingResponse?.Embedding
                    };
                    return faceDto;
                }
                else
                {
                    var errorContent = await response.Content.ReadAsStringAsync();
                    var faceDto = new FaceDto
                    {
                        Flag = false,
                        Code = (int)response.StatusCode,
                        Message = $"{errorContent}",
                        Data = null
                    };
                    return faceDto;
                }
            }
            catch (Exception ex)
            {
                throw ex;
            }
        }

        private async Task<FaceDto> GetFaceEmbeddingAsync(IFormFile imageFile)
        {
            const string aiServiceUrl = "https://lovely-integral-buck.ngrok-free.app/ai/enroll";

            var jsonContent = new FaceDto
            {
                Flag = false,
                Code = 500,
                Message = "An error occurred while processing the face image",
                Data = null
            };

            try
            {
                using var multipartFormContent = new MultipartFormDataContent();
                using var memoryStream = new MemoryStream();

                await imageFile.CopyToAsync(memoryStream);
                memoryStream.Position = 0;

                var streamContent = new StreamContent(memoryStream);
                streamContent.Headers.ContentDisposition = new ContentDispositionHeaderValue("form-data")
                {
                    Name = "file",
                    FileName = imageFile.FileName
                };
                streamContent.Headers.ContentType = new MediaTypeHeaderValue(imageFile.ContentType ?? "application/octet-stream");

                multipartFormContent.Add(streamContent, "file", imageFile.FileName);

                using var httpClient = new HttpClient();
                httpClient.Timeout = TimeSpan.FromSeconds(30); // Set timeout

                var response = await httpClient.PostAsync(aiServiceUrl, multipartFormContent);

                if (response.IsSuccessStatusCode)
                {
                    var jsonResponse = await response.Content.ReadAsStringAsync();

                    var embeddingResponse = JsonSerializer.Deserialize<EmbeddingResponse>(jsonResponse,
                        new JsonSerializerOptions { PropertyNameCaseInsensitive = true });
                    var faceDto = new FaceDto
                    {
                        Flag = true,
                        Code = 200,
                        Message = "Face embedding retrieved successfully",
                        Data = embeddingResponse?.Embedding
                    };
                    return faceDto;
                }
                else
                {
                    var errorContent = await response.Content.ReadAsStringAsync();
                    var faceDto = new FaceDto
                    {
                        Flag = false,
                        Code = (int)response.StatusCode,
                        Message = $"{errorContent}",
                        Data = null
                    };
                    return faceDto;
                }
            }
            catch (Exception ex)
            {
                throw ex;
            }
        }

        [HttpGet("hasFaceAuth")]
        [Authorize]
        public async Task<ActionResult<ApiResponse<bool>>> HasFaceAuthentication()
        {
            try
            {
                // Get account ID from JWT token claims
                var accountIdClaim = HttpContext.User.FindFirst("sub")?.Value;
                
                if (string.IsNullOrEmpty(accountIdClaim) || !Guid.TryParse(accountIdClaim, out var accountId))
                {
                    return Unauthorized(new ApiResponse<bool>
                    {
                        Flag = false,
                        Code = 401,
                        Message = "Invalid token or account ID not found",
                        Data = false
                    });
                }

                var currentAccountEntity = await _mongoDbContext.Accounts
                    .Find(a => a.AccountId == accountId)
                    .FirstOrDefaultAsync();
                
                if (currentAccountEntity == null)
                {
                    return NotFound(new ApiResponse<bool>
                    {
                        Flag = false,
                        Code = 404,
                        Message = "Account not found",
                        Data = false
                    });
                }

                var hasFaceAuth = currentAccountEntity.FaceEmbedding != null && currentAccountEntity.FaceEmbedding.Length > 0;
                
                return Ok(new ApiResponse<bool>
                {
                    Flag = true,
                    Code = 200,
                    Message = hasFaceAuth ? "User has face authentication" : "User does not have face authentication",
                    Data = hasFaceAuth
                });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new ApiResponse<bool>
                {
                    Flag = false,
                    Code = 500,
                    Message = "An error occurred while checking face authentication status",
                    Data = false
                });
            }
        }

        [HttpPost("loginByFace")]
        public async Task<ActionResult<ApiResponse<AuthResponseDto>>> LoginByFace([FromForm] UpdateFaceDto faceDto)
        {
            try
            {
                if (!ModelState.IsValid)
                {
                    return BadRequest(ApiResponseHelper.CreateErrorResponse<AuthResponseDto>(ModelState));
                }

                if (faceDto.FaceImage != null && faceDto.FaceImage.Length > 0)
                {
                    var allowedTypes = new[] { "image/jpeg", "image/jpg", "image/png" };
                    if (!allowedTypes.Contains(faceDto.FaceImage.ContentType?.ToLower()))
                    {
                        return StatusCode(400, new ApiResponse<AuthResponseDto>
                        {
                            Flag = false,
                            Code = 400,
                            Message = "Only accept JPG, JPEG or PNG",
                            Data = null
                        });
                    }

                    if (faceDto.FaceImage.Length > 5 * 1024 * 1024)
                    {
                        return StatusCode(400, new ApiResponse<AuthResponseDto>
                        {
                            Flag = false,
                            Code = 400,
                            Message = "Must smaller than 5MB",
                            Data = null
                        });
                    }
                    try
                    {
                        var faceIdentifyResult = await LoginFaceImage(faceDto.FaceImage);

                        if (faceIdentifyResult.Data != null && faceIdentifyResult.Flag is true)
                        {
                            var identifiedPerson = faceIdentifyResult.Data;
                            var userId = identifiedPerson._id;

                            // Get device info from request headers
                            var deviceInfo = HttpContext.Request.Headers["User-Agent"].FirstOrDefault() ?? "Unknown";
                            var ipAddress = HttpContext.Connection.RemoteIpAddress?.ToString();
                            var location = "Unknown"; // You can implement location detection if needed

                            // Perform face login using the identified user ID
                            var loginResult = await _accountService.LoginByFaceIdAsync(userId, deviceInfo, ipAddress, location);

                            if (!loginResult.Flag)
                            {
                                return StatusCode(loginResult.Code, loginResult);
                            }

                            return Ok(new ApiResponse<AuthResponseDto>
                            {
                                Flag = true,
                                Code = 200,
                                Message = "Face login successful",
                                Data = loginResult.Data
                            });
                        }
                        else
                        {
                            return StatusCode(401, new ApiResponse<AuthResponseDto>
                            {
                                Flag = false,
                                Code = 401,
                                Message = faceIdentifyResult.Message ?? "Face not recognized",
                                Data = null
                            });
                        }
                    }
                    catch (HttpRequestException httpEx)
                    {
                        return StatusCode(503, new ApiResponse<AuthResponseDto>
                        {
                            Flag = false,
                            Code = 503,
                            Message = "AI service not response",
                            Data = null
                        });
                    }
                    catch (Exception ex)
                    {
                        return StatusCode(500, new ApiResponse<AuthResponseDto>
                        {
                            Flag = false,
                            Code = 500,
                            Message = "An error occurred while processing the face image",
                            Data = null
                        });
                    }
                }
                else
                {
                    return StatusCode(400, new ApiResponse<AuthResponseDto>
                    {
                        Flag = false,
                        Code = 400,
                        Message = "Face image is required",
                        Data = null
                    });
                }
            }
            catch (Exception ex)
            {
                return StatusCode(500, new ApiResponse<AuthResponseDto>
                {
                    Flag = false,
                    Code = 500,
                    Message = "An error occurred during face login",
                    Data = null
                });
            }
        }

        [HttpPost("loginByFaceMobile")]
        public async Task<ActionResult<ApiResponse<AuthResponseDto>>> LoginByFaceMobile([FromForm] UpdateFaceDto faceDto)
        {
            try
            {
                if (!ModelState.IsValid)
                {
                    return BadRequest(ApiResponseHelper.CreateErrorResponse<AuthResponseDto>(ModelState));
                }

                if (faceDto.FaceImage != null && faceDto.FaceImage.Length > 0)
                {
                    var allowedTypes = new[] { "image/jpeg", "image/jpg", "image/png" };
                    if (!allowedTypes.Contains(faceDto.FaceImage.ContentType?.ToLower()))
                    {
                        return StatusCode(400, new ApiResponse<AuthResponseDto>
                        {
                            Flag = false,
                            Code = 400,
                            Message = "Only accept JPG, JPEG or PNG",
                            Data = null
                        });
                    }

                    if (faceDto.FaceImage.Length > 5 * 1024 * 1024)
                    {
                        return StatusCode(400, new ApiResponse<AuthResponseDto>
                        {
                            Flag = false,
                            Code = 400,
                            Message = "Must smaller than 5MB",
                            Data = null
                        });
                    }
                    try
                    {
                        var faceIdentifyResult = await LoginFaceImage(faceDto.FaceImage);

                        if (faceIdentifyResult.Data != null && faceIdentifyResult.Flag is true)
                        {
                            var identifiedPerson = faceIdentifyResult.Data;
                            var userId = identifiedPerson._id;

                            // Get device info from request headers
                            var deviceInfo = HttpContext.Request.Headers["User-Agent"].FirstOrDefault() ?? "Unknown";
                            var ipAddress = HttpContext.Connection.RemoteIpAddress?.ToString();
                            var location = "Unknown"; // You can implement location detection if needed

                            // Perform face login using the identified user ID
                            var loginResult = await _accountService.LoginByFaceIdMobileAsync(userId, deviceInfo, ipAddress, location);

                            if (!loginResult.Flag)
                            {
                                return StatusCode(loginResult.Code, loginResult);
                            }

                            return Ok(new ApiResponse<AuthResponseDto>
                            {
                                Flag = true,
                                Code = 200,
                                Message = "Face login successful",
                                Data = loginResult.Data
                            });
                        }
                        else
                        {
                            return StatusCode(401, new ApiResponse<AuthResponseDto>
                            {
                                Flag = false,
                                Code = 401,
                                Message = faceIdentifyResult.Message ?? "Face not recognized",
                                Data = null
                            });
                        }
                    }
                    catch (HttpRequestException httpEx)
                    {
                        return StatusCode(503, new ApiResponse<AuthResponseDto>
                        {
                            Flag = false,
                            Code = 503,
                            Message = "AI service not response",
                            Data = null
                        });
                    }
                    catch (Exception ex)
                    {
                        return StatusCode(500, new ApiResponse<AuthResponseDto>
                        {
                            Flag = false,
                            Code = 500,
                            Message = "An error occurred while processing the face image",
                            Data = null
                        });
                    }
                }
                else
                {
                    return StatusCode(400, new ApiResponse<AuthResponseDto>
                    {
                        Flag = false,
                        Code = 400,
                        Message = "Face image is required",
                        Data = null
                    });
                }
            }
            catch (Exception ex)
            {
                return StatusCode(500, new ApiResponse<AuthResponseDto>
                {
                    Flag = false,
                    Code = 500,
                    Message = "An error occurred during face login",
                    Data = null
                });
            }
        }

        private async Task<FaceLoginDto> LoginFaceImage(IFormFile imageFile)
        {
            const string aiServiceUrl = "https://lovely-integral-buck.ngrok-free.app/ai/identify";

            var jsonContent = new FaceLoginDto
            {
                Flag = false,
                Code = 500,
                Message = "An error occurred while processing the face image",
                Data = null
            };

            try
            {
                using var multipartFormContent = new MultipartFormDataContent();
                using var memoryStream = new MemoryStream();

                await imageFile.CopyToAsync(memoryStream);
                memoryStream.Position = 0;

                var streamContent = new StreamContent(memoryStream);
                streamContent.Headers.ContentDisposition = new ContentDispositionHeaderValue("form-data")
                {
                    Name = "file",
                    FileName = imageFile.FileName
                };
                streamContent.Headers.ContentType = new MediaTypeHeaderValue(imageFile.ContentType ?? "application/octet-stream");

                multipartFormContent.Add(streamContent, "file", imageFile.FileName);

                using var httpClient = new HttpClient();
                httpClient.Timeout = TimeSpan.FromSeconds(30); // Set timeout

                var response = await httpClient.PostAsync(aiServiceUrl, multipartFormContent);

                if (response.IsSuccessStatusCode)
                {
                    var jsonResponse = await response.Content.ReadAsStringAsync();

                    var dataResponse = JsonSerializer.Deserialize<LoginFaceFromAIResponse>(jsonResponse,
                        new JsonSerializerOptions { PropertyNameCaseInsensitive = true });
                                        
                    var loginDto = new FaceLoginDto
                    {
                        Flag = dataResponse?.LoginSuccessful ?? false,
                        Code = dataResponse?.LoginSuccessful == true ? 200 : 401,
                        Message = dataResponse?.Message ?? "Success",
                        Data = dataResponse?.IdentifiedPerson
                    };
                    return loginDto;
                }
                else
                {
                    var errorContent = await response.Content.ReadAsStringAsync();
                    var loginDto = new FaceLoginDto
                    {
                        Flag = false,
                        Code = (int)response.StatusCode,
                        Message = $"{errorContent}",
                        Data = null
                    };
                    return loginDto;
                }
            }
            catch (Exception ex)
            {
                throw ex;
            }
        }

        [HttpPost("create-admin")]
        //[Authorize(Roles = "Admin")]
        public async Task<ActionResult<ApiResponse<AuthResponseDto>>> CreateAdmin(RegisterAccountDto registerDto)
        {
            if (!ModelState.IsValid)
            {
                return BadRequest(ApiResponseHelper.CreateErrorResponse<AuthResponseDto>(ModelState));
            }

            var result = await _accountService.CreateAdminAsync(registerDto);
            if (result.Flag)
            {
                var accountId = result.Data?.Account?.AccountId;
                if (accountId != null)
                    await _hubContext.Clients.All.SendAsync("AdminCreated", accountId);
            }
            if (!result.Flag)
            {
                return StatusCode(result.Code, result);
            }
            return Ok(result);
        }

        [HttpPost("create-collaborator")]
        [Authorize(Roles = "EventManager")]
        public async Task<ActionResult<ApiResponse<AccountResponseForCollaboratorDto>>> CreateCollaborator(RegisterAccountForCollaboratorDto registerDto)
        {
            if (!ModelState.IsValid)
            {
                return BadRequest(ApiResponseHelper.CreateErrorResponse<AccountResponseForCollaboratorDto>(ModelState));
            }

            var result = await _accountService.CreateCollaboratorAsync(registerDto);
            if (result.Flag)
            {
                var accountId = result.Data?.AccountId;
                if (accountId != null)
                    await _hubContext.Clients.All.SendAsync("CollaboratorCreated", accountId);
            }
            if (!result.Flag)
            {
                return StatusCode(result.Code, result);
            }
            return Ok(result);
        }

        [HttpGet]
        [Authorize(Roles = "Admin")]
        public async Task<ActionResult<ApiResponse<PaginatedResponseDto<AccountResponseDto>>>> GetAllAccounts([FromQuery] PaginationRequestDto request)
        {
            var result = await _accountService.GetAllAccountsAsync(request.Page, request.PageSize);
            if (!result.Flag)
            {
                return StatusCode(result.Code, result);
            }
            return Ok(result);
        }

        [HttpGet("admins")]
        [Authorize(Roles = "Admin")]
        public async Task<ActionResult<ApiResponse<PaginatedResponseDto<AccountResponseDto>>>> GetAllAdmins([FromQuery] PaginationRequestDto request)
        {
            var result = await _accountService.GetAllAdminsAsync(request.Page, request.PageSize);
            if (!result.Flag)
            {
                return StatusCode(result.Code, result);
            }
            return Ok(result);
        }

        [HttpGet("customers")]
        [Authorize(Roles = "Admin")]
        public async Task<ActionResult<ApiResponse<PaginatedResponseDto<AccountResponseDto>>>> GetAllUsers([FromQuery] PaginationRequestDto request)
        {
            var result = await _accountService.GetAllUsersAsync(request.Page, request.PageSize);
            if (!result.Flag)
            {
                return StatusCode(result.Code, result);
            }
            return Ok(result);
        }

        [HttpGet("event-managers")]
        [Authorize(Roles = "Admin")]
        public async Task<ActionResult<ApiResponse<PaginatedResponseDto<AccountResponseDto>>>> GetAllEventManagers([FromQuery] PaginationRequestDto request)
        {
            var result = await _accountService.GetAllEventManagersAsync(request.Page, request.PageSize);
            if (!result.Flag)
            {
                return StatusCode(result.Code, result);
            }
            return Ok(result);
        }

        [HttpGet("collaborators")]
        [Authorize(Roles = "Admin")]
        public async Task<ActionResult<ApiResponse<PaginatedResponseDto<AccountResponseDto>>>> GetAllCollaborators([FromQuery] PaginationRequestDto request)
        {
            var result = await _accountService.GetAllCollaboratorsAsync(request.Page, request.PageSize);
            if (!result.Flag)
            {
                return StatusCode(result.Code, result);
            }
            return Ok(result);
        }

        [HttpGet("collaborators-by-eventManager")]
        [Authorize(Roles = "EventManager")]
        public async Task<ActionResult<ApiResponse<PaginatedResponseDto<AccountResponseForCollaboratorDto>>>> GetAllCollaboratorsByEventManager([FromQuery] PaginationRequestDto request)
        {
            var subClaim = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
            if (!Guid.TryParse(subClaim, out Guid accountId))
            {
                return BadRequest(ApiResponse<AccountResponseDto>.Fail(400, "Invalid token: accountId is not a valid GUID"));
            }
            var result = await _accountService.GetAllCollaboratorsByEventManagerAsync(request.Page, request.PageSize, accountId);
            if (!result.Flag)
            {
                return StatusCode(result.Code, result);
            }
            return Ok(result);
        }

        [HttpGet("{accountId}")]
        //[Authorize(Roles = "Admin")]
        public async Task<ActionResult<ApiResponse<AccountResponseDto>>> GetAccountById(Guid accountId)
        {
            var result = await _accountService.GetAccountByIdAsync(accountId);
            if (!result.Flag)
            {
                return StatusCode(result.Code, result);
            }
            return Ok(result);
        }

        [HttpPost("login")]
        public async Task<ActionResult<ApiResponse<AuthResponseDto>>> Login(LoginAccountDto loginDto)
        {
            try
            {
                _logger.LogInformation("🔄 Login started for user: {Username}", loginDto.Username);
                
                var result = await _accountService.LoginAsync(loginDto);
                _logger.LogInformation("✅ LoginAsync completed. Flag: {Flag}, Code: {Code}", result.Flag, result.Code);
                
                if (result.Flag)
                {
                    var accountId = result.Data?.Account.AccountId;
                    _logger.LogInformation("🎯 Login successful, AccountId: {AccountId}", accountId);
                    
                    if (accountId != null)
                    {
                        _logger.LogInformation("📡 Sending SignalR notifications...");
                        await _hubContext.Clients.All.SendAsync("UserOnline", accountId);
                        await _hubContext.Clients.User(accountId.ToString()).SendAsync("UserLoggedIn", accountId);
                        _logger.LogInformation("✅ SignalR notifications sent");
                    }
                }
                if (!result.Flag)
                {
                    _logger.LogWarning("❌ Login failed: {Message}", result.Message);
                    return StatusCode(result.Code, result);
                }
                
                _logger.LogInformation("✅ Login completed successfully");
                return Ok(result);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "💥 EXCEPTION in Login method");
                return StatusCode(500, new { flag = false, code = 500, data = (object)null, message = ex.Message, detail = ex.ToString() });
            }
        }

        [HttpPost("loginMobile")]
        public async Task<ActionResult<ApiResponse<AuthResponseDto>>> LoginMobile(LoginAccountDto loginDto)
        {
            try
            {
                var result = await _accountService.LoginMobileAsync(loginDto);
                if (result.Flag)
                {
                    var accountId = result.Data?.Account.AccountId;
                    if (accountId != null)
                    {
                        await _hubContext.Clients.All.SendAsync("UserOnline", accountId);
                        await _hubContext.Clients.User(accountId.ToString()).SendAsync("UserLoggedIn", accountId);
                    }
                }
                if (!result.Flag)
                {
                    return StatusCode(result.Code, result);
                }
                return Ok(result);
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { flag = false, code = 500, data = (object)null, message = ex.Message, detail = ex.ToString() });
            }
        }

        [HttpGet("profile")]
        [Authorize]
        public async Task<ActionResult<ApiResponse<AccountResponseDto>>> GetProfile()
        {
            var subClaim = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
            if (string.IsNullOrEmpty(subClaim))
            {
                return BadRequest(ApiResponse<AccountResponseDto>.Fail(400, "Invalid token: missing user id"));
            }

            if (!Guid.TryParse(subClaim, out Guid accountId))
            {
                return BadRequest(ApiResponse<AccountResponseDto>.Fail(400, "Invalid token: user id is not a valid GUID"));
            }

            var result = await _accountService.GetAccountByIdAsync(accountId);
            if (!result.Flag)
            {
                return StatusCode(result.Code, result);
            }
            return Ok(result);
        }

        [Authorize]
        [HttpPut("profile")]
        public async Task<ActionResult<ApiResponse<AccountResponseDto>>> UpdateProfile(UpdateProfileDto updateDto)
        {
            if (!ModelState.IsValid)
            {
                return BadRequest(ApiResponseHelper.CreateErrorResponse<AccountResponseDto>(ModelState));
            }

            var subClaim = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
            if (string.IsNullOrEmpty(subClaim))
            {
                return BadRequest(ApiResponse<AccountResponseDto>.Fail(400, "Invalid token: missing user id"));
            }

            if (!Guid.TryParse(subClaim, out Guid accountId))
            {
                return BadRequest(ApiResponse<AccountResponseDto>.Fail(400, "Invalid token: user id is not a valid GUID"));
            }

            var result = await _accountService.UpdateAccountAsync(accountId, updateDto);
            if (result.Flag)
            {
                await _hubContext.Clients.All.SendAsync("UserProfileUpdated", accountId);
                await _hubContext.Clients.User(subClaim).SendAsync("UserProfileUpdated", updateDto);
            }
            if (!result.Flag)
            {
                return StatusCode(result.Code, result);
            }
            return Ok(result);
        }

        [Authorize]
        [HttpPost("change-password")]
        public async Task<ActionResult<ApiResponse<bool>>> ChangePassword(ChangePasswordDto changePasswordDto)
        {
            var subClaim = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
            if (string.IsNullOrEmpty(subClaim))
            {
                return BadRequest(ApiResponse<bool>.Fail(400, "Invalid token: missing user id"));
            }
            if (!Guid.TryParse(subClaim, out Guid accountId))
            {
                return BadRequest(ApiResponse<bool>.Fail(400, "Invalid token: user id is not a valid GUID"));
            }
            var result = await _accountService.ChangePasswordAsync(accountId, changePasswordDto);
            if (result.Flag)
            {
                await _hubContext.Clients.All.SendAsync("UserPasswordChanged", accountId);
                await _hubContext.Clients.User(subClaim).SendAsync("UserPasswordChanged", null);
            }
            if (!result.Flag)
            {
                return StatusCode(result.Code, result);
            }
            return Ok(result);
        }

        [Authorize]
        [HttpPost("logout")]
        public async Task<ActionResult<ApiResponse<bool>>> Logout()
        {
            var subClaim = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
            if (string.IsNullOrEmpty(subClaim))
            {
                return BadRequest(ApiResponse<bool>.Fail(400, "Invalid token: missing user id"));
            }
            if (!Guid.TryParse(subClaim, out Guid accountId))
            {
                return BadRequest(ApiResponse<bool>.Fail(400, "Invalid token: user id is not a valid GUID"));
            }
            var result = await _accountService.LogoutAsync(accountId);
            if (result.Flag)
            {
                await _hubContext.Clients.All.SendAsync("UserOffline", accountId);
                await _hubContext.Clients.User(subClaim).SendAsync("UserLoggedOut", subClaim);
            }
            if (!result.Flag)
            {
                return StatusCode(result.Code, result);
            }
            return Ok(result);
        }

        [HttpPost("refresh-token")]
        public async Task<ActionResult<ApiResponse<AuthResponseDto>>> RefreshToken([FromBody] RefreshTokenDto refreshTokenDto)
        {
            var result = await _accountService.RefreshTokenAsync(refreshTokenDto.RefreshToken);
            if (result.Flag)
            {
                var accountId = result.Data?.Account.AccountId;
                if (accountId != null)
                {
                    await _hubContext.Clients.All.SendAsync("UserRefreshedToken", accountId);
                    await _hubContext.Clients.User(accountId.ToString()).SendAsync("TokenRefreshed", null);
                }
            }
            if (!result.Flag)
            {
                return StatusCode(result.Code, result);
            }
            return Ok(result);
        }

        [Authorize(Roles = "Admin")]
        [HttpPost("{accountId}/deactivate")]
        public async Task<ActionResult<ApiResponse<bool>>> DeactivateAccount(Guid accountId)
        {
            var result = await _accountService.DeactivateAccountAsync(accountId);
            if (!result.Flag)
            {
                return StatusCode(result.Code, result);
            }
            return Ok(result);
        }

        [Authorize]
        [HttpPost("activate")]
        public async Task<ActionResult<ApiResponse<bool>>> ActivateAccount()
        {
            var subClaim = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
            if (string.IsNullOrEmpty(subClaim))
            {
                return BadRequest(ApiResponse<bool>.Fail(400, "Invalid token: missing user id"));
            }
            if (!Guid.TryParse(subClaim, out Guid accountId))
            {
                return BadRequest(ApiResponse<bool>.Fail(400, "Invalid token: user id is not a valid GUID"));
            }
            var result = await _accountService.ActivateAccountAsync(accountId);
            if (result.Flag)
            {
                await _hubContext.Clients.All.SendAsync("UserActivated", accountId);
            }
            if (!result.Flag)
            {
                return StatusCode(result.Code, result);
            }
            return Ok(result);
        }

        [HttpGet("blocked")]
        [Authorize(Roles = "Admin")]
        public async Task<ActionResult<ApiResponse<PaginatedResponseDto<AccountResponseDto>>>> GetAllBlockedUsers([FromQuery] PaginationRequestDto request)
        {
            var result = await _accountService.GetAllBlockedUsersAsync(request.Page, request.PageSize);
            if (!result.Flag)
            {
                return StatusCode(result.Code, result);
            }
            return Ok(result);
        }

        [HttpGet("inactive")]
        [Authorize(Roles = "Admin")]
        public async Task<ActionResult<ApiResponse<PaginatedResponseDto<AccountResponseDto>>>> GetAllInactiveAccounts([FromQuery] PaginationRequestDto request)
        {
            var result = await _accountService.GetAllInactiveAccountsAsync(request.Page, request.PageSize);
            if (!result.Flag)
            {
                return StatusCode(result.Code, result);
            }
            return Ok(result);
        }

        [HttpGet("online")]
        [Authorize(Roles = "Admin")]
        public async Task<ActionResult<ApiResponse<PaginatedResponseDto<AccountResponseDto>>>> GetAllOnlineAccounts([FromQuery] PaginationRequestDto request)
        {
            var result = await _accountService.GetAllOnlineAccountsAsync(request.Page, request.PageSize);
            if (!result.Flag)
            {
                return StatusCode(result.Code, result);
            }
            return Ok(result);
        }

        [HttpGet("offline")]
        [Authorize(Roles = "Admin")]
        public async Task<ActionResult<ApiResponse<PaginatedResponseDto<AccountResponseDto>>>> GetAllOfflineAccounts([FromQuery] PaginationRequestDto request)
        {
            var result = await _accountService.GetAllOfflineAccountsAsync(request.Page, request.PageSize);
            if (!result.Flag)
            {
                return StatusCode(result.Code, result);
            }
            return Ok(result);
        }

        [HttpPut("{accountId}")]
        [Authorize(Roles = "Admin")]
        public async Task<ActionResult<ApiResponse<AccountResponseDto>>> UpdateAccount(Guid accountId, UpdateProfileDto updateDto)
        {
            var result = await _accountService.UpdateAccountAsync(accountId, updateDto);
            if (!result.Flag)
            {
                return StatusCode(result.Code, result);
            }
            return Ok(result);
        }

        // ✅ NEW: Manual cleanup endpoint for testing
        [HttpPost("cleanup-offline-users")]
        [Authorize(Roles = "Admin")]
        public async Task<ActionResult<ApiResponse<int>>> CleanupOfflineUsers([FromServices] IOnlineStatusService onlineStatusService)
        {
            try
            {
                var cleanedCount = await onlineStatusService.CleanupOfflineUsersAsync();
                return Ok(new ApiResponse<int>
                {
                    Flag = true,
                    Code = 200,
                    Message = $"Successfully cleaned up {cleanedCount} offline users (inactive > 5 minutes)",
                    Data = cleanedCount
                });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new ApiResponse<int>
                {
                    Flag = false,
                    Code = 500,
                    Message = "An error occurred while cleaning up offline users",
                    Data = 0
                });
            }
        }

        // ✅ NEW: Get online users count for monitoring
        [HttpGet("online-count")]
        [Authorize(Roles = "Admin")]
        public async Task<ActionResult<ApiResponse<int>>> GetOnlineUsersCount([FromServices] IOnlineStatusService onlineStatusService)
        {
            try
            {
                var count = await onlineStatusService.GetOnlineUsersCountAsync();
                return Ok(new ApiResponse<int>
                {
                    Flag = true,
                    Code = 200,
                    Message = $"Current online users count: {count}",
                    Data = count
                });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new ApiResponse<int>
                {
                    Flag = false,
                    Code = 500,
                    Message = "An error occurred while getting online users count",
                    Data = 0
                });
            }
        }

        // ✅ NEW: Get online users list for frontend
        [HttpGet("online-users")]
        [Authorize]
        public async Task<ActionResult<ApiResponse<List<object>>>> GetOnlineUsers([FromServices] IOnlineStatusService onlineStatusService)
        {
            try
            {
                var onlineAccounts = await onlineStatusService.GetOnlineUsersAsync();
                
                var result = new List<object>();
                foreach (var account in onlineAccounts)
                {
                    var user = await _mongoDbContext.Users
                        .Find(u => u.AccountId == account.AccountId.ToString())
                        .FirstOrDefaultAsync();
                    
                    if (user != null)
                    {
                        result.Add(new
                        {
                            userId = user.UserId.ToString(),
                            accountId = account.AccountId.ToString(),
                            username = account.Username,
                            fullName = user.FullName,
                            email = user.Email,
                            isOnline = account.IsOnline,
                            lastActiveAt = account.LastActiveAt
                        });
                    }
                }
                
                return Ok(new ApiResponse<List<object>>
                {
                    Flag = true,
                    Code = 200,
                    Message = $"Retrieved {result.Count} online users",
                    Data = result
                });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error getting online users");
                return StatusCode(500, new ApiResponse<List<object>>
                {
                    Flag = false,
                    Code = 500,
                    Message = "An error occurred while getting online users",
                    Data = new List<object>()
                });
            }
        }

        // ✅ NEW: Check if specific user is online
        [HttpGet("user/{accountId}/online-status")]
        [Authorize]
        public async Task<ActionResult<ApiResponse<object>>> GetUserOnlineStatus(string accountId, [FromServices] IOnlineStatusService onlineStatusService)
        {
            try
            {
                var isOnline = await onlineStatusService.IsUserOnlineAsync(accountId);
                
                // Get user info
                if (Guid.TryParse(accountId, out var accountGuid))
                {
                    var account = await _mongoDbContext.Accounts
                        .Find(a => a.AccountId == accountGuid)
                        .FirstOrDefaultAsync();
                    
                    if (account != null)
                    {
                        var user = await _mongoDbContext.Users
                            .Find(u => u.AccountId == accountId)
                            .FirstOrDefaultAsync();
                        
                        return Ok(new ApiResponse<object>
                        {
                            Flag = true,
                            Code = 200,
                            Message = $"User {account.Username} is {(isOnline ? "online" : "offline")}",
                            Data = new
                            {
                                userId = user?.UserId.ToString() ?? accountId,
                                accountId = accountId,
                                username = account.Username,
                                fullName = user?.FullName,
                                isOnline = isOnline,
                                lastActiveAt = account.LastActiveAt
                            }
                        });
                    }
                }
                
                return NotFound(new ApiResponse<object>
                {
                    Flag = false,
                    Code = 404,
                    Message = "User not found",
                    Data = null
                });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error checking user online status for {AccountId}", accountId);
                return StatusCode(500, new ApiResponse<object>
                {
                    Flag = false,
                    Code = 500,
                    Message = "An error occurred while checking user online status",
                    Data = null
                });
            }
        }

        [HttpPost("resend-verification")]
        public async Task<ActionResult<ApiResponse<bool>>> ResendVerification(ResendVerificationDto resendDto)
        {
            var result = await _accountService.ResendVerificationCodeAsync(resendDto);
            if (result.Flag)
            {
                await _hubContext.Clients.All.SendAsync("UserResentVerification", resendDto.Email);
            }
            if (!result.Flag)
            {
                return StatusCode(result.Code, result);
            }
            return Ok(result);
        }

        [HttpPost("verify-email")]
        public async Task<ActionResult<ApiResponse<bool>>> VerifyEmail(VerifyEmailDto verifyEmailDto)
        {
            var result = await _accountService.VerifyEmailAsync(verifyEmailDto);
            if (result.Flag)
            {
                await _hubContext.Clients.All.SendAsync("UserVerifiedEmail", verifyEmailDto.Email);
            }
            if (!result.Flag)
            {
                return StatusCode(result.Code, result);
            }
            return Ok(result);
        }

        [HttpPost("forgot-password")]
        public async Task<ActionResult<ApiResponse<bool>>> ForgotPassword(ForgotPasswordDto forgotPasswordDto)
        {
            var result = await _accountService.ForgotPasswordAsync(forgotPasswordDto);
            if (result.Flag)
            {
                await _hubContext.Clients.All.SendAsync("UserForgotPassword", forgotPasswordDto.Email);
                await _hubContext.Clients.All.SendAsync("ForgotPasswordRequested", forgotPasswordDto.Email);
            }
            if (!result.Flag)
            {
                return StatusCode(result.Code, result);
            }
            return Ok(result);
        }

        [HttpPost("reset-password")]
        public async Task<ActionResult<ApiResponse<bool>>> ResetPassword(ResetPasswordDto resetPasswordDto)
        {
            var result = await _accountService.ResetPasswordAsync(resetPasswordDto);
            if (result.Flag)
            {
                await _hubContext.Clients.All.SendAsync("UserResetPassword", resetPasswordDto.Email);
                await _hubContext.Clients.All.SendAsync("PasswordReset", resetPasswordDto.Email);
            }
            if (!result.Flag)
            {
                return StatusCode(result.Code, result);
            }
            return Ok(result);
        }

        [Authorize]
        [HttpPut("user-config")]
        public async Task<ActionResult<ApiResponse<bool>>> UpdateUserConfig(UserConfigDto configDto)
        {
            var subClaim = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
            if (string.IsNullOrEmpty(subClaim))
            {
                return BadRequest(ApiResponse<bool>.Fail(400, "Invalid token: missing user id"));
            }

            if (!Guid.TryParse(subClaim, out Guid accountId))
            {
                return BadRequest(ApiResponse<bool>.Fail(400, "Invalid token: user id is not a valid GUID"));
            }

            // Get userId from accountId
            var user = await _mongoDbContext.Users.Find(u => u.AccountId == accountId.ToString()).FirstOrDefaultAsync();
            if (user == null)
            {
                return BadRequest(ApiResponse<bool>.Fail(404, "User profile not found"));
            }

            var result = await _userService.UpdateUserConfigAsync(user.UserId, configDto);
            if (result.Flag)
            {
                await _hubContext.Clients.User(subClaim).SendAsync("UserConfigUpdated", configDto);
            }
            if (!result.Flag)
            {
                return StatusCode(result.Code, result);
            }
            return Ok(result);
        }

        [Authorize]
        [HttpPost("upload-avatar")]
        public async Task<ActionResult<ApiResponse<string>>> UploadAvatar(IFormFile avatarFile)
        {
            var subClaim = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
            if (string.IsNullOrEmpty(subClaim))
            {
                return BadRequest(ApiResponse<string>.Fail(400, "Invalid token: missing user id"));
            }

            if (!Guid.TryParse(subClaim, out Guid accountId))
            {
                return BadRequest(ApiResponse<string>.Fail(400, "Invalid token: user id is not a valid GUID"));
            }

            // Get userId from accountId
            var user = await _mongoDbContext.Users.Find(u => u.AccountId == accountId.ToString()).FirstOrDefaultAsync();
            if (user == null)
            {
                return BadRequest(ApiResponse<string>.Fail(404, "User profile not found"));
            }

            var result = await _userService.UpdateAvatarUrlAsync(user.UserId, avatarFile);
            if (result.Flag)
            {
                await _hubContext.Clients.User(subClaim).SendAsync("UserAvatarUpdated", result.Data);
            }
            if (!result.Flag)
            {
                return StatusCode(result.Code, result);
            }

            return Ok(new ApiResponse<object>
            {
                Flag = true,
                Code = 200,
                Message = "Avatar uploaded successfully",
                Data = new { avatarUrl = result.Data }
            });
        }

        [HttpPost("{userId}/avatar")]
        public async Task<ActionResult<ApiResponse<string>>> UpdateAvatar(Guid userId, IFormFile avatarFile)
        {
            var result = await _userService.UpdateAvatarUrlAsync(userId, avatarFile);
            if (result.Flag)
            {
                await _hubContext.Clients.User(userId.ToString()).SendAsync("UserAvatarUpdated", result.Data);
            }
            if (!result.Flag)
            {
                return StatusCode(result.Code, result);
            }
            return Ok(result);
        }

        // ✅ NEW: Manual cleanup endpoint for testing unverified accounts
        [HttpPost("cleanup-unverified-accounts")]
        [Authorize(Roles = "Admin")]
        public async Task<ActionResult<ApiResponse<int>>> CleanupUnverifiedAccounts()
        {
            try
            {
                var deletedCount = 0;
                var cutoffTime = DateTime.UtcNow.Subtract(TimeSpan.FromDays(7));
                
                var unverifiedAccountsFilter = Builders<Account>.Filter.And(
                    Builders<Account>.Filter.Eq(a => a.IsEmailVerified, false),
                    Builders<Account>.Filter.Lt(a => a.CreatedAt, cutoffTime),
                    Builders<Account>.Filter.In(a => a.Role, new[] { SharedPref.Enums.Role.Customer, SharedPref.Enums.Role.EventManager })
                );

                var unverifiedAccounts = await _mongoDbContext.Accounts
                    .Find(unverifiedAccountsFilter)
                    .ToListAsync();

                foreach (var account in unverifiedAccounts)
                {
                    try
                    {
                        await DeleteAccountAndRelatedDataAsync(account);
                        deletedCount++;
                        _logger.LogInformation("Manually deleted unverified account: {Email} (AccountId: {AccountId})", 
                            account.Email, account.AccountId);
                    }
                    catch (Exception ex)
                    {
                        _logger.LogError(ex, "Failed to delete unverified account: {Email}", account.Email);
                    }
                }

                return Ok(new ApiResponse<int>
                {
                    Flag = true,
                    Code = 200,
                    Message = $"Successfully deleted {deletedCount} unverified accounts (older than 7 days)",
                    Data = deletedCount
                });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error during manual cleanup of unverified accounts");
                return StatusCode(500, new ApiResponse<int>
                {
                    Flag = false,
                    Code = 500,
                    Message = "An error occurred while cleaning up unverified accounts",
                    Data = 0
                });
            }
        }

        private async Task DeleteAccountAndRelatedDataAsync(Account account)
        {
            var accountId = account.AccountId;
            var accountIdString = accountId.ToString();

            // 1. Xóa User data
            await _mongoDbContext.Users.DeleteOneAsync(u => u.AccountId == accountIdString);

            // 2. Xóa UserConfig
            await _mongoDbContext.UserConfigs.DeleteOneAsync(c => c.UserId == accountIdString);

            // 3. Xóa AuthSessions
            await _mongoDbContext.AuthSessions.DeleteManyAsync(s => s.AccountId == accountId);

            // 4. Xóa Notifications
            await _mongoDbContext.Notifications.DeleteManyAsync(n => n.UserId == accountIdString);

            // 5. Xóa VerificationCodes theo email
            await _mongoDbContext.VerificationCodes.DeleteManyAsync(v => v.Email == account.Email);

            // 6. Xóa dữ liệu ChatService (simplified version cho manual test)
            try
            {
                var chatConnectionString = _configuration["MongoDbSettings:ConnectionString"];
                var chatClient = new MongoClient(chatConnectionString);
                var chatDatabase = chatClient.GetDatabase("veezychat");
                
                var chatUsersCollection = chatDatabase.GetCollection<MongoDB.Bson.BsonDocument>("ChatUsers");
                await chatUsersCollection.DeleteManyAsync(
                    MongoDB.Driver.Builders<MongoDB.Bson.BsonDocument>.Filter.Eq("AccountId", accountIdString));
                
                _logger.LogInformation("Cleaned up ChatService data for account: {AccountId}", accountId);
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "Could not clean up ChatService data for account: {AccountId}", accountId);
            }

            // 7. Xóa Account cuối cùng
            await _mongoDbContext.Accounts.DeleteOneAsync(a => a.AccountId == accountId);
        }
    }
} 
