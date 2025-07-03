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

namespace IdentityService.API.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class AccountController : ControllerBase
    {
        private readonly IAccountService _accountService;
        private readonly IUserService _userService;
        private readonly MongoDbContext _mongoDbContext;

        public AccountController(IAccountService accountService, IUserService userService, MongoDbContext mongoDbContext)
        {
            _accountService = accountService;
            _userService = userService;
            _mongoDbContext = mongoDbContext;
        }

        [HttpPost("register")]
        public async Task<ActionResult<ApiResponse<AuthResponseDto>>> Register(RegisterAccountDto registerDto)
        {
            var result = await _accountService.RegisterAsync(registerDto);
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
                    var errors = ModelState
                        .Where(x => x.Value.Errors.Count > 0)
                        .Select(x => new { Field = x.Key, Errors = x.Value.Errors.Select(e => e.ErrorMessage) })
                        .ToList();

                    return BadRequest(new ApiResponse<AuthResponseDto>
                    {
                        Flag = false,
                        Code = 400,
                        Message = "Invalid Input",
                        Data = null
                    });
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
                        var faceEmbedding = await GetFaceEmbeddingAsync(registerDto.FaceImage);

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
            Console.WriteLine($"[UPDATE_FACE] UpdateFace endpoint hit");
            
            var subClaim = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
            if (string.IsNullOrEmpty(subClaim))
            {
                Console.WriteLine($"[UPDATE_FACE] Missing user id in token");
                return BadRequest(ApiResponse<bool>.Fail(400, "Invalid token: missing user id"));
            }
            
            if (!Guid.TryParse(subClaim, out Guid accountId))
            {
                Console.WriteLine($"[UPDATE_FACE] Invalid GUID in token: {subClaim}");
                return BadRequest(ApiResponse<bool>.Fail(400, "Invalid token: user id is not a valid GUID"));
            }

            Console.WriteLine($"[UPDATE_FACE] Getting account for ID: {accountId}");
            var accountResult = await _accountService.GetAccountByIdAsync(accountId);
            if (!accountResult.Flag || accountResult.Data == null)
            {
                Console.WriteLine($"[UPDATE_FACE] Account not found or error: Flag={accountResult.Flag}, Message={accountResult.Message}");
                return BadRequest(ApiResponse<bool>.Fail(404, "Account not found"));
            }
            
            Console.WriteLine($"[UPDATE_FACE] Account found: {accountResult.Data.Username}");
            updateFaceDto.AccountId = accountResult.Data.AccountId;
            try
            {
                Console.WriteLine($"[UPDATE_FACE] Validating model state");
                if (!ModelState.IsValid)
                {
                    var errors = ModelState
                        .Where(x => x.Value.Errors.Count > 0)
                        .Select(x => new { Field = x.Key, Errors = x.Value.Errors.Select(e => e.ErrorMessage) })
                        .ToList();

                    Console.WriteLine($"[UPDATE_FACE] ModelState invalid: {string.Join(", ", errors.Select(e => $"{e.Field}: {string.Join(", ", e.Errors)}"))}");
                    return BadRequest(new ApiResponse<bool>
                    {
                        Flag = false,
                        Code = 400,
                        Message = "Invalid Input",
                        Data = false
                    });
                }

                Console.WriteLine($"[UPDATE_FACE] Checking face image - HasFile: {updateFaceDto.FaceImage != null}, Length: {updateFaceDto.FaceImage?.Length ?? 0}");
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
                        Console.WriteLine($"[UPDATE_FACE] Calling AI service to get face embedding");
                        var faceEmbedding = await GetFaceEmbeddingAsync(updateFaceDto.FaceImage);
                        
                        Console.WriteLine($"[UPDATE_FACE] AI service response - Flag: {faceEmbedding.Flag}, Code: {faceEmbedding.Code}, HasEmbedding: {faceEmbedding.Data != null && faceEmbedding.Data.Length > 0}");
                        if (faceEmbedding.Data != null && faceEmbedding.Data.Length > 0)
                        {
                            updateFaceDto.FaceEmbedding = faceEmbedding.Data;
                        }
                        else
                        {
                            Console.WriteLine($"[UPDATE_FACE] AI service failed: {faceEmbedding.Message}");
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
                        Console.WriteLine($"[UPDATE_FACE] HTTP Exception calling AI service: {httpEx.Message}");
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
                        Console.WriteLine($"[UPDATE_FACE] Exception processing face image: {ex.Message}");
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
                    Console.WriteLine($"[UPDATE_FACE] No face image provided or empty file");
                    updateFaceDto.FaceEmbedding = null;
                    return BadRequest(new ApiResponse<bool>
                    {
                        Flag = false,
                        Code = 400,
                        Message = "Face image is required",
                        Data = false
                    });
                }

                Console.WriteLine($"[UPDATE_FACE] Calling AccountService.UpdateFaceAsync");
                var result = await _accountService.UpdateFaceAsync(updateFaceDto);

                Console.WriteLine($"[UPDATE_FACE] UpdateFaceAsync result - Flag: {result.Flag}, Code: {result.Code}, Message: {result.Message}");
                if (!result.Flag)
                {
                    return StatusCode(result.Code, result);
                }

                if (updateFaceDto.FaceEmbedding != null)
                {
                    Console.WriteLine($"[UPDATE_FACE] Success - Face updated successfully");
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
                    Console.WriteLine($"[UPDATE_FACE] Error - Face embedding is null after processing");
                    return BadRequest(new ApiResponse<bool>
                    {
                        Flag = false,
                        Code = 400,
                        Message = "Face embedding is null",
                        Data = false
                    });
                }

                //return Ok(result);
            }
            catch (Exception ex)
            {
                Console.WriteLine($"[UPDATE_FACE] Main Exception: {ex.Message}\nStackTrace: {ex.StackTrace}");
                return StatusCode(500, new ApiResponse<bool>
                {
                    Flag = false,
                    Code = 500,
                    Message = "An error while update",
                    Data = false
                });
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

        [HttpPost("loginByFace")]
        public async Task<ActionResult<ApiResponse<AuthResponseDto>>> LoginByFace([FromForm] UpdateFaceDto faceDto)
        {
            try
            {
                if (!ModelState.IsValid)
                {
                    var errors = ModelState
                        .Where(x => x.Value.Errors.Count > 0)
                        .Select(x => new { Field = x.Key, Errors = x.Value.Errors.Select(e => e.ErrorMessage) })
                        .ToList();

                    return StatusCode(400, new ApiResponse<AuthResponseDto>
                    {
                        Flag = false,
                        Code = 400,
                        Message = "Invalid Input",
                        Data = null
                    });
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
                        Console.WriteLine($"[FACE_LOGIN] Calling AI service to identify face");
                        var faceIdentifyResult = await LoginFaceImage(faceDto.FaceImage);
                        
                        Console.WriteLine($"[FACE_LOGIN] AI service response - Flag: {faceIdentifyResult.Flag}, Code: {faceIdentifyResult.Code}, Message: {faceIdentifyResult.Message}");
                        Console.WriteLine($"[FACE_LOGIN] Has identified person: {faceIdentifyResult.Data != null}");
                        
                        if (faceIdentifyResult.Data != null)
                        {
                            Console.WriteLine($"[FACE_LOGIN] Identified person ID: {faceIdentifyResult.Data._id}, Username: {faceIdentifyResult.Data.Username}, Distance: {faceIdentifyResult.Data.Distance}");
                        }

                        if (faceIdentifyResult.Data != null && faceIdentifyResult.Flag is true)
                        {
                            var identifiedPerson = faceIdentifyResult.Data;
                            var userId = identifiedPerson._id;

                            Console.WriteLine($"[FACE_LOGIN] Proceeding with login for userId: {userId}");

                            // Get device info from request headers
                            var deviceInfo = HttpContext.Request.Headers["User-Agent"].FirstOrDefault() ?? "Unknown";
                            var ipAddress = HttpContext.Connection.RemoteIpAddress?.ToString();
                            var location = "Unknown"; // You can implement location detection if needed

                            // Perform face login using the identified user ID
                            var loginResult = await _accountService.LoginByFaceIdAsync(userId, deviceInfo, ipAddress, location);

                            Console.WriteLine($"[FACE_LOGIN] LoginByFaceIdAsync result - Flag: {loginResult.Flag}, Code: {loginResult.Code}");

                            if (!loginResult.Flag)
                            {
                                return StatusCode(loginResult.Code, loginResult);
                            }

                            Console.WriteLine($"[FACE_LOGIN] Face login successful for user: {userId}");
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
                            Console.WriteLine($"[FACE_LOGIN] Face recognition failed - Flag: {faceIdentifyResult.Flag}, Message: {faceIdentifyResult.Message}");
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
                    Console.WriteLine($"[FACE_LOGIN] Raw AI service response: {jsonResponse}");

                    var dataResponse = JsonSerializer.Deserialize<LoginFaceFromAIResponse>(jsonResponse,
                        new JsonSerializerOptions { PropertyNameCaseInsensitive = true });
                    
                    Console.WriteLine($"[FACE_LOGIN] Deserialized response - LoginSuccessful: {dataResponse?.LoginSuccessful}, Message: {dataResponse?.Message}");
                    Console.WriteLine($"[FACE_LOGIN] IdentifiedPerson: {(dataResponse?.IdentifiedPerson != null ? $"ID={dataResponse.IdentifiedPerson._id}, Username={dataResponse.IdentifiedPerson.Username}" : "null")}");
                    
                    var loginDto = new FaceLoginDto
                    {
                        Flag = dataResponse?.LoginSuccessful ?? false,
                        Code = dataResponse?.LoginSuccessful == true ? 200 : 401,
                        Message = dataResponse?.Message ?? "Success",
                        Data = dataResponse?.IdentifiedPerson
                    };
                    
                    Console.WriteLine($"[FACE_LOGIN] Final FaceLoginDto - Flag: {loginDto.Flag}, Code: {loginDto.Code}, HasData: {loginDto.Data != null}");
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
            var result = await _accountService.CreateAdminAsync(registerDto);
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
            var result = await _accountService.CreateCollaboratorAsync(registerDto);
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
            Console.WriteLine($"[LOGIN] Endpoint hit with username: {loginDto?.Username}");
            try
            {
                var result = await _accountService.LoginAsync(loginDto);
                Console.WriteLine($"[LOGIN] Service result: Flag={result.Flag}, Code={result.Code}, Message={result.Message}");
                if (!result.Flag)
                {
                    return StatusCode(result.Code, result);
                }
                return Ok(result);
            }
            catch (Exception ex)
            {
                Console.WriteLine($"[LOGIN] Exception: {ex}");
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

        [Authorize(Roles = "Admin")]
        [HttpPost("{accountId}/activate")]
        public async Task<ActionResult<ApiResponse<bool>>> ActivateAccount(Guid accountId)
        {
            var result = await _accountService.ActivateAccountAsync(accountId);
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

        [HttpPost("resend-verification")]
        public async Task<ActionResult<ApiResponse<bool>>> ResendVerification(ResendVerificationDto resendDto)
        {
            var result = await _accountService.ResendVerificationCodeAsync(resendDto);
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
            if (!result.Flag)
            {
                return StatusCode(result.Code, result);
            }
            return Ok(result);
        }
    }
} 