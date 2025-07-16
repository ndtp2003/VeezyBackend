namespace SharedPref.Enums;

/// <summary>
/// Loại background job
/// </summary>
public enum BackgroundJobType
{
    /// <summary>
    /// Job được schedule tự động (VD: mỗi 5 phút)
    /// </summary>
    Scheduled = 0,

    /// <summary>
    /// Job được trigger manual bởi admin
    /// </summary>
    Manual = 1,

    /// <summary>
    /// Job được trigger bởi event/action (VD: khi user tạo order)
    /// </summary>
    Triggered = 2,

    /// <summary>
    /// Job chạy một lần khi khởi động
    /// </summary>
    Startup = 3
} 