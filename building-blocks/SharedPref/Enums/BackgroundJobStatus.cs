namespace SharedPref.Enums
{
    public enum BackgroundJobStatus
    {
        Pending = 0,
        Running = 1,
        Completed = 2, // ✅ NEW: For successfully completed jobs
        Failed = 3,
        Success = 4 // Keep backward compatibility
    }
}

