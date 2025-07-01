using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using TicketService.Application.Common;
using TicketService.Application.DTOs.Responses;
using TicketService.Application.Interfaces;
//using ZXing;
using System.Drawing;
using ZXing.Windows.Compatibility;
using IdentityService.Application.DTOs.Responses;
using System.Security.Claims;

namespace TicketService.API.Controllers;

[ApiController]
[Route("api/[controller]")]
public class TicketIssuedController : ControllerBase
{
    private readonly ITicketIssuedService _ticketIssuedService;

    public TicketIssuedController(ITicketIssuedService ticketIssuedService)
    {
        _ticketIssuedService = ticketIssuedService;
    }

    [HttpPost("generate/{orderId}")]
    [Authorize]
    public async Task<ApiResponse<List<TicketIssuedResponse>>> GenerateTickets(string orderId)
    {
        return await _ticketIssuedService.GenerateTicketsAsync(orderId);
    }

    [HttpGet("{issuedId}")]
    public async Task<ApiResponse<TicketIssuedResponse>> GetById(string issuedId)
    {
        return await _ticketIssuedService.GetByIdAsync(issuedId);
    }

/*    [HttpGet("checkinDetail{issuedId}")]
    public async Task<ApiResponse<TicketIssuedResponse>> GetCheckinDetail(string issuedId)
    {
        return await _ticketIssuedService.GetByIdAsync(issuedId);
    }*/

    [HttpGet("order/{orderId}")]
    [Authorize]
    public async Task<ApiResponse<List<TicketIssuedResponse>>> GetByOrderId(string orderId)
    {
        return await _ticketIssuedService.GetByOrderIdAsync(orderId);
    }

    [HttpGet("event/{eventId}")]
    [Authorize]
    public async Task<ApiResponse<List<TicketIssuedResponse>>> GetByEventId(string eventId)
    {
        return await _ticketIssuedService.GetByEventIdAsync(eventId);
    }

    [HttpGet("qr/{qrCode}")]
    public async Task<ApiResponse<TicketIssuedResponse>> GetByQrCode(string qrCode)
    {
        return await _ticketIssuedService.GetByQrCodeAsync(qrCode);
    }

    [HttpGet("email/{email}")]
    [Authorize]
    public async Task<ApiResponse<List<TicketIssuedResponse>>> GetByEmail(string email)
    {
        return await _ticketIssuedService.GetByEmailAsync(email);
    }

    // NEW: Get check-in history for event
    [HttpGet("event/{eventId}/checkin-history")]
    [Authorize(Roles = "Admin,EventManager,Collaborator")]
    public async Task<ApiResponse<List<TicketIssuedResponse>>> GetCheckinHistoryByEvent(string eventId)
    {
        return await _ticketIssuedService.GetCheckinHistoryByEventAsync(eventId);
    }

    /*[HttpPost("checkin")]
    [Authorize(Roles = "Admin,EventManager")]
    public async Task<ApiResponse<TicketIssuedResponse>> UploadImage(IFormFile file)
    {
        try
        {
            if (file == null || file.Length == 0)
            {
                return ApiResponse<TicketIssuedResponse>.Fail("No file was uploaded");
            }

            // Ki?m tra ??nh d?ng file
            var extension = Path.GetExtension(file.FileName).ToLower();
            if (!new[] { ".jpg", ".jpeg", ".png", ".gif" }.Contains(extension))
            {
                return ApiResponse<TicketIssuedResponse>.Fail("Invalid file format. Only jpg, jpeg, png, and gif are allowed.");
            }

            // ??c file th�nh m?ng byte
            using var memoryStream = new MemoryStream();
            await file.CopyToAsync(memoryStream);
            var fileBytes = memoryStream.ToArray();

            // Convert sang base64 v� upload
            var base64String = Convert.ToBase64String(fileBytes);
            var mimeType = file.ContentType;
            var base64FileData = $"data:{mimeType};base64,{base64String}";

            // T?o t�n file v?i GUID
            var fileName = $"{Guid.NewGuid()}{extension}";
            

            var ticketIssuedResponse = await _ticketIssuedService.GetByQrCodeAsync(fileName);

            return ApiResponse<TicketIssuedResponse>.Succeed(ticketIssuedResponse);
        }
        catch (Exception ex)
        {
            return  ApiResponse<TicketIssuedResponse>.Fail("An error occurred while uploading the file");
        }
    }*/

    [HttpPost("checkinByQrCodeWeb")]
    [Authorize(Roles = "Admin,EventManager")]
    public async Task<ApiResponse<bool>> UploadImage(IFormFile file)
    {
        try
        {
            var subClaim = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
            if (string.IsNullOrEmpty(subClaim))
            {
                return ApiResponse<bool>.Fail("Invalid token: missing user id");
            }

            if (!Guid.TryParse(subClaim, out Guid accountId))
            {
                return ApiResponse<bool>.Fail("Invalid token: user id is not a valid GUID");
            }

            if (file == null || file.Length == 0)
                return ApiResponse<bool>.Fail("No file was uploaded");

            var extension = Path.GetExtension(file.FileName).ToLower();
            if (!new[] { ".jpg", ".jpeg", ".png", ".gif" }.Contains(extension))
                return ApiResponse<bool>.Fail("Invalid file format. Only jpg, jpeg, png, and gif are allowed.");

            using var memoryStream = new MemoryStream();
            await file.CopyToAsync(memoryStream);
            var fileBytes = memoryStream.ToArray();

            var decodedContent = DecodeQrCodeFromImage(fileBytes);
            if (string.IsNullOrEmpty(decodedContent))
                return ApiResponse<bool>.Fail("Could not decode QR code from the image.");

            var ticketIssuedResponse = await _ticketIssuedService.GetByQrCodeAsync(decodedContent);
            var checkin = await _ticketIssuedService.CheckinByQrCodeAsync(accountId, decodedContent);
            return checkin;
        }
        catch (Exception ex)
        {
            return ApiResponse<bool>.Fail("An error occurred while processing the image.");
        }
    }
    private string? DecodeQrCodeFromImage(byte[] imageBytes)
    {
        using var ms = new MemoryStream(imageBytes);
        using var bitmap = new Bitmap(ms);

        var reader = new BarcodeReader
        {
            AutoRotate = true,
            TryInverted = true
        };

        var result = reader.Decode(bitmap);
        return result?.Text;
    }

    [HttpPost("checkinMobile")]
    [Authorize(Roles = "Admin,EventManager,Collaborator")]
    public async Task<ApiResponse<bool>> CheckInByQrContent([FromBody] QrContentRequest request)
    {
        try
        {
            var subClaim = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
            if (string.IsNullOrEmpty(subClaim))
            {
                return ApiResponse<bool>.Fail("Invalid token: missing user id");
            }

            if (!Guid.TryParse(subClaim, out Guid accountId))
            {
                return ApiResponse<bool>.Fail("Invalid token: account id is not a valid GUID");
            }

            if (string.IsNullOrWhiteSpace(request.QrContent))
                return ApiResponse<bool>.Fail("QR content is required");

            var checkinResult = await _ticketIssuedService.CheckinByQrCodeAsync(accountId, request.QrContent);
            return checkinResult;
        }
        catch (Exception ex)
        {
            return ApiResponse<bool>.Fail("An error occurred during check-in");
        }
    }

    // NEW: Get check-in log history with pagination for mobile
    [HttpGet("checkinloghistory/{eventId}")]
    [Authorize(Roles = "Admin,EventManager,Collaborator")]
    public async Task<ApiResponse<PaginatedResponseDto<CheckInHistoryResponseDto>>> GetCheckinLogHistory(
        string eventId,
        [FromQuery] int pageNumber = 1,
        [FromQuery] int pageSize = 10)
    {
        try
        {
            if (string.IsNullOrWhiteSpace(eventId))
                return ApiResponse<PaginatedResponseDto<CheckInHistoryResponseDto>>.Fail("Event ID is required");

            var result = await _ticketIssuedService.GetCheckinLogHistoryByEventAsync(eventId, pageNumber, pageSize);
            return result;
        }
        catch (Exception ex)
        {
            return ApiResponse<PaginatedResponseDto<CheckInHistoryResponseDto>>.Fail("An error occurred while retrieving check-in history");
        }
    }

    // NEW: Get ticket detail by QR code
    [HttpGet("qrdetail/{qrCode}")]
    //[Authorize(Roles = "Admin,EventManager,Collaborator")]
    public async Task<ApiResponse<QrCodeDetailResponseDto>> GetTicketDetailByQrCode(string qrCode)
    {
        try
        {
            if (string.IsNullOrWhiteSpace(qrCode))
                return ApiResponse<QrCodeDetailResponseDto>.Fail("QR code is required");

            var result = await _ticketIssuedService.GetTicketDetailByQrCodeAsync(qrCode);
            return result;
        }
        catch (Exception ex)
        {
            return ApiResponse<QrCodeDetailResponseDto>.Fail("An error occurred while retrieving ticket details");
        }
    }

    public class QrContentRequest
    {
        public string QrContent { get; set; }
    }
}