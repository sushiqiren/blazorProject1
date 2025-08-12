using EventEase.Models;

namespace EventEase.Services
{
    public interface IUserSessionService : IDisposable
    {
        UserSession CurrentSession { get; }
        event Action? SessionChanged;
        event Action<string>? NotificationReceived;

        // Session Management
        Task InitializeSessionAsync();
        Task UpdateLastActivityAsync();
        Task RegisterUserAsync(UserProfile user);
        Task LogoutAsync();
        Task PersistSessionAsync();
        Task LoadSessionAsync();
        Task ClearSessionAsync();

        // Event Tracking
        Task AddEventViewAsync(int eventId);
        Task RegisterForEventAsync(int eventId, EventRegistration registration);
        Task CancelRegistrationAsync(int eventId);
        Task UpdateRegistrationAsync(string registrationId, EventRegistration registration);
        Task MarkAttendanceAsync(int eventId, AttendanceType attendanceType = AttendanceType.CheckIn);
        
        // Query Methods
        bool IsEventRegistered(int eventId);
        bool IsEventViewed(int eventId);
        bool IsEventAttended(int eventId);
        Task<List<Event>> GetViewedEventsAsync();
        Task<List<Event>> GetRegisteredEventsAsync();
        Task<List<Event>> GetAttendedEventsAsync();
        Task<EventRegistration?> GetRegistrationAsync(int eventId);
        Task<List<EventRegistration>> GetAllRegistrationsAsync();
        Task<List<AttendanceRecord>> GetAttendanceHistoryAsync();

        // Search and Preferences
        Task SaveSearchTermAsync(string searchTerm);
        Task ClearSearchHistoryAsync();
        Task SetPreferenceAsync(string key, string value);
        Task<string?> GetPreferenceAsync(string key);
        Task<Dictionary<string, string>> GetAllPreferencesAsync();

        // Statistics
        Task<UserSessionStats> GetSessionStatsAsync();
    }

    public class UserSessionStats
    {
        public int TotalEventsViewed { get; set; }
        public int TotalEventsRegistered { get; set; }
        public int TotalEventsAttended { get; set; }
        public int TotalSearches { get; set; }
        public TimeSpan TotalSessionTime { get; set; }
        public DateTime LastActivity { get; set; }
        public List<string> TopSearchTerms { get; set; } = new();
        public List<string> TopCategories { get; set; } = new();
        public double AttendanceRate => TotalEventsRegistered > 0 ? (double)TotalEventsAttended / TotalEventsRegistered * 100 : 0;
    }
}
