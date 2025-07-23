using System.Collections.Generic;
using System.Threading.Tasks;

namespace ChatService.Application.Interfaces
{
    public interface INotificationService
    {
        Task<bool> SendChatMessageNotificationAsync(
            IEnumerable<string> userIds,
            string chatRoomId,
            string senderId,
            string senderName,
            string messagePreview,
            string? redirectUrl = null);
    }
}
