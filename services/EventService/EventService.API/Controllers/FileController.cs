using Microsoft.AspNetCore.Mvc;
using EventService.Application.Interfaces;
using Microsoft.AspNetCore.Authorization;

namespace EventService.API.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class FileController : ControllerBase
    {
        private readonly IStorageService _storageService;

        public FileController(IStorageService storageService)
        {
            _storageService = storageService;
        }

        [HttpPost("upload")]
        [Authorize(Roles = "Admin,EventManager")]
        public async Task<ActionResult<string>> UploadFile(IFormFile file)
        {
            try
            {
                if (file == null || file.Length == 0)
                {
                    return BadRequest(new { message = "No file was uploaded" });
                }

                // Kiểm tra định dạng file
                var extension = Path.GetExtension(file.FileName).ToLower();
                if (!new[] { ".jpg", ".jpeg", ".png", ".gif" }.Contains(extension))
                {
                    return BadRequest(new { message = "Invalid file format. Only jpg, jpeg, png, and gif are allowed." });
                }

                // Đọc file thành mảng byte
                using var memoryStream = new MemoryStream();
                await file.CopyToAsync(memoryStream);
                var fileBytes = memoryStream.ToArray();

                // Convert sang base64 và upload
                var base64String = Convert.ToBase64String(fileBytes);
                var mimeType = file.ContentType;
                var base64FileData = $"data:{mimeType};base64,{base64String}";

                // Upload và lấy URL
                var fileName = $"{Guid.NewGuid()}{extension}";
                var imageUrl = await _storageService.UploadEventImageAsync(base64FileData, fileName);

                return Ok(new { url = imageUrl });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { message = "An error occurred while uploading the file", error = ex.Message });
            }
        }

        [HttpDelete("delete")]
        [Authorize(Roles = "Admin,EventManager")]
        public async Task<ActionResult> DeleteFile([FromQuery] string fileUrl)
        {
            try
            {
                var success = await _storageService.DeleteImageAsync(fileUrl);
                if (success)
                {
                    return Ok(new { message = "File deleted successfully" });
                }
                return NotFound(new { message = "File not found" });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { message = "An error occurred while deleting the file", error = ex.Message });
            }
        }
    }
} 