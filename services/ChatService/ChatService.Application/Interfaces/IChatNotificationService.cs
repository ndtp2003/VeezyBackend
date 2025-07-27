namespace ChatService.Application.Interfaces
{
    public interface IChatNotificationService
    {
        Task NotifyRoomCreated(string roomId, object roomData);
        Task NotifyUserJoinedRoom(string userId, object joinData);
        Task NotifyParticipantAdded(string roomId, object participantData);
        Task NotifyParticipantRemoved(string roomId, object participantData);
    }
}
