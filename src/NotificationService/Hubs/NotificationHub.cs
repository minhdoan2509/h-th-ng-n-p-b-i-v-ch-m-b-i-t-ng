using Microsoft.AspNetCore.SignalR;

namespace NotificationService.Hubs;

/// <summary>
/// SignalR Hub đẩy thông báo kết quả chấm bài realtime đến trình duyệt sinh viên.
/// </summary>
public class NotificationHub : Hub
{
    public static string GetStudentGroup(string studentId) => $"student:{studentId.ToLowerInvariant()}";

    public Task JoinStudentGroup(string studentId) =>
        Groups.AddToGroupAsync(Context.ConnectionId, GetStudentGroup(studentId));

    public Task LeaveStudentGroup(string studentId) =>
        Groups.RemoveFromGroupAsync(Context.ConnectionId, GetStudentGroup(studentId));
}
