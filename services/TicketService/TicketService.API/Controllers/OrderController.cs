using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using TicketService.Application.DTOs.Requests;
using TicketService.Application.DTOs.Responses;
using TicketService.Application.Interfaces;
using TicketService.Application.Common;
using System.Text.Json;
using System.Net.Http.Headers;
using System.Security.Claims;
using Microsoft.AspNetCore.SignalR;
using SharedPref.Hubs;
using SharedPref.Enums;
using System.Web;
//using static TicketService.Application.DTOs.Responses.AIResponseHelper;

namespace TicketService.API.Controllers;

[ApiController]
[Route("api/[controller]")]
public class OrderController : ControllerBase
{
    private readonly IOrderService _orderService;
    private readonly IHubContext<NotificationHub> _hubContext;

    public OrderController(IOrderService orderService, IHubContext<NotificationHub> hubContext)
    {
        _orderService = orderService;
        _hubContext = hubContext;
    }

    [HttpGet("{id}")]
    public async Task<ApiResponse<OrderResponse>> GetById(string id)
    {
        return await _orderService.GetByIdAsync(id);
    }

    [HttpGet]
    public async Task<ApiResponse<PaginatedResponseDto<OrderResponse>>> GetAll(
        [FromQuery] string? searchTerm,
        [FromQuery] string? customerId,
        [FromQuery] string? eventId,
        [FromQuery] string? orderStatus,
        [FromQuery] decimal? minAmount,
        [FromQuery] decimal? maxAmount,
        [FromQuery] string? discountCode,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 10,
        [FromQuery] string? sortBy = null,
        [FromQuery] bool sortDescending = true)
    {
        try
        {
            // URL decode search term
            if (!string.IsNullOrWhiteSpace(searchTerm))
            {
                searchTerm = HttpUtility.UrlDecode(searchTerm);
            }

            // Parse order status
            TicketOrderStatus? status = null;
            if (!string.IsNullOrWhiteSpace(orderStatus) && Enum.TryParse<TicketOrderStatus>(orderStatus, out var parsedStatus))
            {
                status = parsedStatus;
            }

            var filter = new OrderFilterDto
            {
                SearchTerm = searchTerm,
                CustomerId = customerId,
                EventId = eventId,
                OrderStatus = status,
                MinAmount = minAmount,
                MaxAmount = maxAmount,
                DiscountCode = discountCode,
                Page = page,
                PageSize = pageSize,
                SortBy = sortBy,
                SortDescending = sortDescending
            };

            var result = await _orderService.GetOrdersWithFilterAsync(filter);
            
            if (result.Success)
            {
                await _hubContext.Clients.All.SendAsync("OrderListFetched", result.Data);
            }
            
            return result;
        }
        catch (Exception ex)
        {
            return ApiResponse<PaginatedResponseDto<OrderResponse>>.Fail($"An error occurred while retrieving orders: {ex.Message}");
        }
    }

    [HttpGet("customer/{customerId}")]
    public async Task<ApiResponse<PaginatedResponseDto<OrderResponse>>> GetByCustomerId(string customerId, [FromQuery] PaginationRequestDto pagination)
    {
        return await _orderService.GetByCustomerIdAsync(customerId, pagination);
    }

    [HttpGet("event/{eventId}")]
    public async Task<ApiResponse<PaginatedResponseDto<OrderResponse>>> GetByEventId(string eventId, [FromQuery] PaginationRequestDto pagination)
    {
        return await _orderService.GetByCustomerIdAsync(eventId, pagination);
    }

    [HttpPost]
    [Authorize]
    public async Task<ApiResponse<OrderResponse>> Create([FromBody] CreateOrderRequest request)
    {
        var result = await _orderService.CreateAsync(request);
        if (result.Success)
        {
            await _hubContext.Clients.All.SendAsync("OnOrderCreated", result.Data);
        }
        return result;
    }

    [HttpPost("createOrderWithFace")]
    [Authorize]
    public async Task<ApiResponse<OrderResponse>> CreateOrderWithFace([FromForm] CreateOrderWithFaceRequest request)
    {
        try
        {
            // ✅ SECURITY: Get customerId from JWT token
            var subClaim = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
            if (string.IsNullOrEmpty(subClaim))
            {
                return ApiResponse<OrderResponse>.Fail("Invalid token: missing user id");
            }

            if (!Guid.TryParse(subClaim, out Guid customerId))
            {
                return ApiResponse<OrderResponse>.Fail("Invalid token: user id is not a valid GUID");
            }

            var userId = await _orderService.GetUserIdByAccountIdAsync(customerId);
            // Override CustomerId from token for security
            request.CustomerId = userId.Data;

            if (!ModelState.IsValid)
            {
                return ApiResponse<OrderResponse>.Fail("Invalid Request");
            }

            if (request.FaceImage != null && request.FaceImage.Length > 0)
            {
                var allowedTypes = new[] { "image/jpeg", "image/jpg", "image/png" };
                if (!allowedTypes.Contains(request.FaceImage.ContentType?.ToLower()))
                {
                    return ApiResponse<OrderResponse>.Fail("Only accept JPG, JPEG or PNG");
                }

                if (request.FaceImage.Length > 5 * 1024 * 1024)
                {
                    return ApiResponse<OrderResponse>.Fail("Must smaller than 5MB");
                }

                try
                {
                    var faceEmbedding = await GetFaceEmbeddingAsync(request.FaceImage, request.EventId);

                    if (faceEmbedding.Data != null && faceEmbedding.Data.Length > 0)
                    {
                        request.FaceEmbedding = faceEmbedding.Data;
                    }
                    else
                    {
                        return ApiResponse<OrderResponse>.Fail(faceEmbedding.Message);
                    }
                }
                catch (HttpRequestException httpEx)
                {
                    request.FaceEmbedding = null;
                    return ApiResponse<OrderResponse>.Fail("AI service not response: " + httpEx.Message);
                }
                catch (Exception ex)
                {
                    request.FaceEmbedding = null;
                    return ApiResponse<OrderResponse>.Fail("An error occurred while processing the face image: " + ex.Message);
                }
            }
            else
            {
                request.FaceEmbedding = null;
                return ApiResponse<OrderResponse>.Fail("Face image is required");
            }

            var order = new CreateOrderRequest
            {
                EventId = request.EventId,
                CustomerId = request.CustomerId,
                Items = request.Items,
                DiscountCode = request.DiscountCode
            };
            var createOrder = await _orderService.CreateAsync(order);
            var faceLog = new FaceLogRequest
            {
                UserId = Guid.Parse(request.CustomerId),
                EventId = Guid.Parse(request.EventId),
                OrderId = createOrder.Data.OrderId,
                FaceEmbedding = request.FaceEmbedding
            };
            var createFaceLog = await _orderService.CreateFaceLogAsync(faceLog);

            if (!createOrder.Success || !createFaceLog.Success)
            {
                return ApiResponse<OrderResponse>.Fail("An error occurred while creating order or face log");
            }

            if (request.FaceEmbedding != null)
            {
                return ApiResponse<OrderResponse>.Succeed(createOrder.Data, "Order created successfully with face embedding");
            }
            else
            {
                return ApiResponse<OrderResponse>.Fail("Face embedding is null");
            }
        }
        catch (Exception ex)
        {
            return ApiResponse<OrderResponse>.Fail("An error occurred while creating order with face: " + ex.Message);
        }
    }

    private async Task<FaceDto> GetFaceEmbeddingAsync(IFormFile imageFile, string eventId)
    {
        const string aiServiceUrl = "https://lovely-integral-buck.ngrok-free.app/ai/buy_ticket_enroll_face";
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

            multipartFormContent.Add(new StringContent(eventId), "eventId");

            using var httpClient = new HttpClient();
            httpClient.Timeout = TimeSpan.FromSeconds(30); // Set timeout
            var response = await httpClient.PostAsync(aiServiceUrl, multipartFormContent);
            var jsonResponse = await response.Content.ReadAsStringAsync();
            var aiResponse = JsonSerializer.Deserialize<AIBuyTicketResponse>(jsonResponse,
                new JsonSerializerOptions { PropertyNameCaseInsensitive = true });

            if (response.IsSuccessStatusCode && AIResponseHelper.IsSuccess(aiResponse))
            {
                // ✅ SUCCESS: AI returned embedding
                var faceDto = new FaceDto
                {
                    Flag = true,
                    Code = 200,
                    Message = aiResponse?.Message ?? "Face embedding retrieved successfully",
                    Data = aiResponse?.Embedding
                };
                return faceDto;
            }
            else
            {
                // ❌ ERROR: Either HTTP error or AI service error
                string errorMessage;
                
                if (aiResponse != null && !string.IsNullOrEmpty(aiResponse.Error))
                {
                    // AI service returned structured error
                    errorMessage = aiResponse.Error;
                }
                else if (!response.IsSuccessStatusCode)
                {
                    // HTTP error
                    errorMessage = $"AI service error: {response.StatusCode} - {jsonResponse}";
                }
                else
                {
                    // Unknown error format
                    errorMessage = $"Unexpected AI service response: {jsonResponse}";
                }

                var faceDto = new FaceDto
                {
                    Flag = false,
                    Code = (int)response.StatusCode,
                    Message = errorMessage,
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

    //private async Task<FaceDto> GetFaceEmbeddingAsync(IFormFile imageFile, string eventId)
    //{
    //    const string aiServiceUrl = "";

    //    var jsonContent = new FaceDto
    //    {
    //        Flag = false,
    //        Code = 500,
    //        Message = "An error occurred while processing the face image",
    //        Data = null
    //    };

    //    try
    //    {
    //        using var multipartFormContent = new MultipartFormDataContent();
    //        using var memoryStream = new MemoryStream();

    //        await imageFile.CopyToAsync(memoryStream);
    //        memoryStream.Position = 0;

    //        var streamContent = new StreamContent(memoryStream);
    //        streamContent.Headers.ContentDisposition = new ContentDispositionHeaderValue("form-data")
    //        {
    //            Name = "file",
    //            FileName = imageFile.FileName
    //        };
    //        streamContent.Headers.ContentType = new MediaTypeHeaderValue(imageFile.ContentType ?? "application/octet-stream");

    //        multipartFormContent.Add(streamContent, "file", imageFile.FileName);

    //        using var httpClient = new HttpClient();
    //        httpClient.Timeout = TimeSpan.FromSeconds(30); // Set timeout

    //        var response = await httpClient.PostAsync(aiServiceUrl, multipartFormContent);

    //        if (response.IsSuccessStatusCode)
    //        {
    //            var jsonResponse = await response.Content.ReadAsStringAsync();

    //            var embeddingResponse = JsonSerializer.Deserialize<EmbeddingResponse>(jsonResponse,
    //                new JsonSerializerOptions { PropertyNameCaseInsensitive = true });
    //            var faceDto = new FaceDto
    //            {
    //                Flag = true,
    //                Code = 200,
    //                Message = "Face embedding retrieved successfully",
    //                Data = embeddingResponse?.Embedding
    //            };
    //            return faceDto;
    //        }
    //        else
    //        {
    //            var errorContent = await response.Content.ReadAsStringAsync();
    //            var faceDto = new FaceDto
    //            {
    //                Flag = false,
    //                Code = (int)response.StatusCode,
    //                Message = $"{errorContent}",
    //                Data = null
    //            };
    //            return faceDto;
    //        }
    //    }
    //    catch (Exception ex)
    //    {
    //        throw ex;
    //    }
    //}

    [HttpPut("{id}/status")]
    [Authorize(Roles = "Admin")]
    public async Task<ApiResponse<OrderResponse>> UpdateStatus(string id, [FromBody] UpdateOrderStatusRequest request)
    {
        var result = await _orderService.UpdateStatusAsync(id, request.Status.ToString());
        if (result.Success)
        {
            await _hubContext.Clients.All.SendAsync("OnOrderStatusUpdated", id.ToString(), request.Status.ToString());
        }
        return result;
    }

    [HttpDelete("{id}")]
    [Authorize(Roles = "Admin")]
    public async Task<ApiResponse<bool>> Delete(string id)
    {
        var result = await _orderService.DeleteAsync(id);
        if (result.Success)
        {
            await _hubContext.Clients.All.SendAsync("OnOrderDeleted", id);
        }
        return result;
    }

    // ✅ NEW: Manual cleanup endpoint cho Admin
    [HttpPost("cleanup-expired")]
    [Authorize(Roles = "Admin")]
    public async Task<ApiResponse<int>> CleanupExpiredOrders([FromServices] IOrderCleanupService cleanupService)
    {
        try
        {
            var cleanedCount = await cleanupService.CleanupExpiredOrdersAsync();
            return ApiResponse<int>.Succeed(cleanedCount, $"Successfully cleaned up {cleanedCount} expired orders");
        }
        catch (Exception ex)
        {
            return ApiResponse<int>.Fail($"Error during cleanup: {ex.Message}");
        }
    }

    [HttpPost("cleanup-expired/event/{eventId}")]
    [Authorize(Roles = "Admin")]
    public async Task<ApiResponse<int>> CleanupExpiredOrdersByEvent(
        string eventId, 
        [FromServices] IOrderCleanupService cleanupService)
    {
        try
        {
            var cleanedCount = await cleanupService.CleanupExpiredOrdersByEventAsync(eventId);
            return ApiResponse<int>.Succeed(cleanedCount, $"Successfully cleaned up {cleanedCount} expired orders for event {eventId}");
        }
        catch (Exception ex)
        {
            return ApiResponse<int>.Fail($"Error during cleanup for event {eventId}: {ex.Message}");
        }
    }
} 