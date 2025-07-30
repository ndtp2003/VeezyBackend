using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using TicketService.Application.Common;
using TicketService.Application.DTOs.Responses;
using TicketService.Application.DTOs.Requests;
using TicketService.Application.Interfaces;
//using ZXing;
using System.Drawing;
using ZXing.Windows.Compatibility;
using System.Security.Claims;
using System.Text.Json;
using System.Net.Http.Headers;
using Data.Mongo.Entities;
using System.Collections.Generic;
//using static TicketService.Application.DTOs.Responses.AIResponseHelper;
using ClosedXML.Excel;
using SharedPref.Enums;
using TicketService.Infrastructure.Services;
using TicketService.Domain.ExportDtos;
using Microsoft.AspNetCore.SignalR;
using SharedPref.Hubs;
using Data.Mongo;
using MongoDB.Driver;

namespace TicketService.API.Controllers;

[ApiController]
[Route("api/[controller]")]
public class TicketIssuedController : ControllerBase
{
    private readonly ITicketIssuedService _ticketIssuedService;
    private readonly IHubContext<NotificationHub> _hubContext;
    private readonly MongoDbContext _mongoContext;
    private readonly IOrderService _orderService;

    public TicketIssuedController(ITicketIssuedService ticketIssuedService, IHubContext<NotificationHub> hubContext, MongoDbContext mongoContext, IOrderService orderService)
    {
        _ticketIssuedService = ticketIssuedService;
        _hubContext = hubContext;
        _mongoContext = mongoContext;
        _orderService = orderService;
    }

    [HttpPost("generate/{orderId}")]
    [Authorize]
    public async Task<ApiResponse<List<TicketIssuedResponse>>> GenerateTickets(string orderId)
    {
        var result = await _ticketIssuedService.GenerateTicketsAsync(orderId);
        // Push realtime nếu phát hành thành công và có vé
        if (!result.Success && result.Data != null && result.Data.Count > 0)
        {
            var eventId = result.Data[0].EventId;
            await _hubContext.Clients.Group(eventId).SendAsync("OnTicketIssued", result.Data);
        }
        return result;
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
        var result = await _ticketIssuedService.GetCheckinHistoryByEventAsync(eventId);
        // Push realtime cho group eventId
        await _hubContext.Clients.Group(eventId).SendAsync("OnCheckinHistoryChanged", result.Data);
        return result;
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

            // Push realtime nếu check-in thành công
            if (checkin.Success is true)
            {
                var user = await _mongoContext.Users.Find(u => u.AccountId == accountId.ToString()).FirstOrDefaultAsync();
                if (user != null)
                {
                    await _hubContext.Clients.Group(user.UserId.ToString()).SendAsync("OnCollaboratorStaticChanged", null);
                }
            }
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

            // Map accountId to userId
            var userIdResult = await _orderService.GetUserIdByAccountIdAsync(accountId);
            if (!userIdResult.Success || string.IsNullOrEmpty(userIdResult.Data))
            {
                return ApiResponse<bool>.Fail("User not found for account ID");
            }
            var userId = Guid.Parse(userIdResult.Data);

            var checkinResult = await _ticketIssuedService.CheckinByQrCodeAsync(userId, request.QrContent);

            // Push realtime nếu check-in thành công
            if (checkinResult.Success is true)
            {
                await _hubContext.Clients.Group(userId.ToString()).SendAsync("OnCollaboratorStaticChanged", null);
            }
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

            // Push realtime cho group eventId
            await _hubContext.Clients.Group(eventId).SendAsync("OnCheckinLogHistoryChanged", result.Data);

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

    [HttpPost("checkinbyface")]
    [Authorize(Roles = "Admin,EventManager,Collaborator")]
    public async Task<ApiResponse<CheckInByFaceResponse>> CheckInByFace([FromForm] CheckInByFaceRequest request)
    {
        try
        {
            var subClaim = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
            if (string.IsNullOrEmpty(subClaim))
            {
                return ApiResponse<CheckInByFaceResponse>.Fail("Invalid token: missing user id");
            }

            if (!Guid.TryParse(subClaim, out Guid accountId))
            {
                return ApiResponse<CheckInByFaceResponse>.Fail("Invalid token: account id is not a valid GUID");
            }

            if (!ModelState.IsValid)
            {
                return ApiResponse<CheckInByFaceResponse>.Fail("Invalid request");
            }

            // Map accountId to userId
            var userIdResult = await _orderService.GetUserIdByAccountIdAsync(accountId);
            if (!userIdResult.Success || string.IsNullOrEmpty(userIdResult.Data))
            {
                return ApiResponse<CheckInByFaceResponse>.Fail("User not found for account ID");
            }
            var userId = Guid.Parse(userIdResult.Data);

            if (request.FaceImage != null && request.FaceImage.Length > 0)
            {
                var allowedTypes = new[] { "image/jpeg", "image/jpg", "image/png" };
                if (!allowedTypes.Contains(request.FaceImage.ContentType?.ToLower()))
                {
                    return ApiResponse<CheckInByFaceResponse>.Fail("Only accept JPG, JPEG or PNG");
                }

                if (request.FaceImage.Length > 5 * 1024 * 1024)
                {
                    return ApiResponse<CheckInByFaceResponse>.Fail("Must smaller than 5MB");
                }

                try
                {
                    var faceCheckInResult = await CheckInFaceImageAsync(request.FaceImage, request.EventId);

                    if (faceCheckInResult.Flag && !string.IsNullOrEmpty(faceCheckInResult.Data))
                    {
                        var orderId = faceCheckInResult.Data;

                        // Perform face check-in using the identified order ID
                        var checkInResult = await _ticketIssuedService.CheckInByFaceAsync(userId, request.EventId, orderId);

                        if (!checkInResult.Success)
                        {
                            return ApiResponse<CheckInByFaceResponse>.Fail(checkInResult.Message);
                        }

                        // Push realtime nếu check-in thành công
                        await _hubContext.Clients.Group(userId.ToString()).SendAsync("OnCollaboratorStaticChanged", null);

                        return ApiResponse<CheckInByFaceResponse>.Succeed(checkInResult.Data, "Face check-in completed successfully");
                    }
                    else
                    {
                        return ApiResponse<CheckInByFaceResponse>.Fail(faceCheckInResult.Message ?? "Face not recognized for this event");
                    }
                }
                catch (HttpRequestException httpEx)
                {
                    return ApiResponse<CheckInByFaceResponse>.Fail("AI service not responding");
                }
                catch (Exception ex)
                {
                    return ApiResponse<CheckInByFaceResponse>.Fail("An error occurred while processing the face image");
                }
            }
            else
            {
                return ApiResponse<CheckInByFaceResponse>.Fail("Face image is required");
            }
        }
        catch (Exception ex)
        {
            return ApiResponse<CheckInByFaceResponse>.Fail("An error occurred during face check-in");
        }
    }

    private async Task<FaceCheckInDto> CheckInFaceImageAsync(IFormFile imageFile, string eventId)
    {
        const string aiServiceUrl = "https://lovely-integral-buck.ngrok-free.app/ai/check_in_face"; // ✅ AI Service URL for face check-in identification

        var defaultResponse = new FaceCheckInDto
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
            httpClient.Timeout = TimeSpan.FromSeconds(30);

            var response = await httpClient.PostAsync(aiServiceUrl, multipartFormContent);

            var jsonResponse = await response.Content.ReadAsStringAsync();
            var aiResponse = JsonSerializer.Deserialize<AICheckInResponse>(jsonResponse,
                new JsonSerializerOptions { PropertyNameCaseInsensitive = true });

            if (response.IsSuccessStatusCode && AIResponseHelper.IsSuccess(aiResponse))
            {
                // ✅ SUCCESS: AI found matching face and returned orderId
                var checkInDto = new FaceCheckInDto
                {
                    Flag = true,
                    Code = 200,
                    Message = aiResponse?.Message ?? "Face check-in successful",
                    Data = aiResponse?.OrderId  // This should match the orderId from AI
                };
                return checkInDto;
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

                var checkInDto = new FaceCheckInDto
                {
                    Flag = false,
                    Code = (int)response.StatusCode,
                    Message = errorMessage,
                    Data = null
                };
                return checkInDto;
            }
        }
        catch (Exception ex)
        {
            throw ex;
        }
    }

    [HttpGet("MyAttendances")]
    [Authorize]
    public async Task<ApiResponse<List<AttendanceResponse>>> MyAttendances()
    {
        try
        {
            var subClaim = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
            if (string.IsNullOrEmpty(subClaim))
            {
                return ApiResponse<List<AttendanceResponse>>.Fail("Invalid token: missing user id");
            }

            if (!Guid.TryParse(subClaim, out Guid accountId))
            {
                return ApiResponse<List<AttendanceResponse>>.Fail("Invalid token: account id is not a valid GUID");
            }

            var myAttendace = await _ticketIssuedService.MyAttendanceAsync(accountId);
            return myAttendace;
        }
        catch (Exception ex)
        {
            return ApiResponse<List<AttendanceResponse>>.Fail("An error occurred");
        }
    }

    [HttpGet("event/{eventId}/export-attendance-checkin")]
    [Authorize(Roles = "Admin,EventManager,Collaborator")]
    public async Task<IActionResult> ExportAttendanceAndCheckIn(string eventId, [FromQuery] Language language = Language.Default)
    {
        var (attendances, checkInLogs) = await _ticketIssuedService.ExportEventAttendanceAndCheckInAsync(eventId);

        using var workbook = new XLWorkbook();
        // Đặt tiêu đề và tên sheet theo ngôn ngữ
        string sheet1, sheet2;
        string[] headers1, headers2;
        if (language == Language.Eng)
        {
            sheet1 = "Attendees";
            sheet2 = "CheckInHistory";
            headers1 = new[] { "No.", "Full Name", "Email", "Phone", "Role", "Joined At" };
            headers2 = new[] { "No.", "Ticket Code", "Check-in Name", "Username", "Check-in Method", "Check-in Time" };
        }
        else
        {
            sheet1 = "DanhSachThamGia";
            sheet2 = "LichSuCheckIn";
            headers1 = new[] { "STT", "Họ tên", "Email", "Số điện thoại", "Vai trò", "Ngày tham gia" };
            headers2 = new[] { "STT", "Mã vé", "Tên người check-in", "Username", "Phương thức check-in", "Thời gian check-in" };
        }
        // Sheet 1
        var ws1 = workbook.Worksheets.Add(sheet1);
        for (int i = 0; i < headers1.Length; i++)
            ws1.Cell(1, i + 1).Value = headers1[i];
        for (int i = 0; i < attendances.Count; i++)
        {
            var a = attendances[i];
            ws1.Cell(i + 2, 1).Value = a.Index;
            ws1.Cell(i + 2, 2).Value = a.FullName;
            ws1.Cell(i + 2, 3).Value = a.Email;
            ws1.Cell(i + 2, 4).Value = a.Phone;
            ws1.Cell(i + 2, 5).Value = a.Role;
            ws1.Cell(i + 2, 6).Value = a.JoinedAt?.ToString("yyyy-MM-dd HH:mm") ?? "";
        }
        ws1.Columns().AdjustToContents();

        // Sheet 2
        var ws2 = workbook.Worksheets.Add(sheet2);
        for (int i = 0; i < headers2.Length; i++)
            ws2.Cell(1, i + 1).Value = headers2[i];
        for (int i = 0; i < checkInLogs.Count; i++)
        {
            var c = checkInLogs[i];
            ws2.Cell(i + 2, 1).Value = c.Index;
            ws2.Cell(i + 2, 2).Value = c.TicketIssuedId;
            ws2.Cell(i + 2, 3).Value = c.FullName;
            ws2.Cell(i + 2, 4).Value = c.Username;
            ws2.Cell(i + 2, 5).Value = c.CheckInMethod;
            ws2.Cell(i + 2, 6).Value = c.CheckInAt.ToString("yyyy-MM-dd HH:mm");
        }
        ws2.Columns().AdjustToContents();

        using var stream = new MemoryStream();
        workbook.SaveAs(stream);
        stream.Position = 0;
        var fileName = $"attendance-checkin-{eventId}-{DateTime.Now:yyyyMMddHHmmss}.xlsx";
        return File(stream.ToArray(), "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet", fileName);
    }

    [HttpGet("event/{eventId}/attendanceByEvent")]
    //[Authorize(Roles = "Admin,EventManager,Collaborator")]
    public async Task<ApiResponse<PaginatedResponseDto<AttendanceExportDto>>> GetAttendancByEvent(string eventId, [FromQuery] PaginationRequestDto pagination)
    {
        return await _ticketIssuedService.GetAttendancByEventIdAsync(eventId, pagination);

    }

    public class QrContentRequest
    {
        public string QrContent { get; set; }
    }
}