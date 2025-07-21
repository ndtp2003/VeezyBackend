namespace TicketService.Domain.ExportDtos
{
    public class CheckInLogExportDto
    {
        public int Index { get; set; }
        public string TicketIssuedId { get; set; } = string.Empty;
        public string FullName { get; set; } = string.Empty;
        public string Username { get; set; } = string.Empty;
        public string CheckInMethod { get; set; } = string.Empty;
        public DateTime CheckInAt { get; set; }
    }
} 