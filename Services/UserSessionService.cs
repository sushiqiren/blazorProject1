using EventEase.Models;
using EventEase.Services;
using Microsoft.JSInterop;
using Microsoft.Extensions.Logging;
using System.Text.Json;

namespace EventEase.Services
{
    public class UserSessionService : IUserSessionService
    {
        private readonly IJSRuntime _jsRuntime;
        private readonly IEventService _eventService;
        private readonly ILogger<UserSessionService> _logger;
        private UserSession _currentSession = new();
        private readonly Timer _activityTimer;
        private const string SESSION_STORAGE_KEY = "eventease_session";
        private const string REGISTRATIONS_STORAGE_KEY = "eventease_registrations";
        private const string ATTENDANCE_STORAGE_KEY = "eventease_attendance";

        public UserSession CurrentSession => _currentSession;
        public event Action? SessionChanged;
        public event Action<string>? NotificationReceived;

        public UserSessionService(IJSRuntime jsRuntime, IEventService eventService, ILogger<UserSessionService> logger)
        {
            _jsRuntime = jsRuntime;
            _eventService = eventService;
            _logger = logger;
            
            // Set up activity timer to update last activity every minute
            _activityTimer = new Timer(async _ => await UpdateLastActivityAsync(), null, 
                TimeSpan.FromMinutes(1), TimeSpan.FromMinutes(1));
        }

        public async Task InitializeSessionAsync()
        {
            try
            {
                await LoadSessionAsync();
                await UpdateLastActivityAsync();
                NotifySessionChanged();
                await SendNotificationAsync("Session initialized successfully");
                _logger.LogInformation("User session initialized successfully for session {SessionId}", _currentSession.SessionId);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error initializing session");
                await SendNotificationAsync("Error initializing session");
            }
        }

        public async Task UpdateLastActivityAsync()
        {
            _currentSession.LastActivity = DateTime.Now;
            await PersistSessionAsync();
        }

        public async Task RegisterUserAsync(UserProfile user)
        {
            _currentSession.User = user;
            await UpdateLastActivityAsync();
            NotifySessionChanged();
            await SendNotificationAsync($"Welcome, {user.FirstName}!");
        }

        public async Task LogoutAsync()
        {
            _currentSession.User = null;
            await PersistSessionAsync();
            NotifySessionChanged();
            await SendNotificationAsync("Logged out successfully");
        }

        public async Task AddEventViewAsync(int eventId)
        {
            if (!_currentSession.ViewedEvents.Contains(eventId))
            {
                _currentSession.ViewedEvents.Add(eventId);
                await UpdateLastActivityAsync();
                NotifySessionChanged();
            }
        }

        public async Task RegisterForEventAsync(int eventId, EventRegistration registration)
        {
            try
            {
                // Add to session
                if (!_currentSession.RegisteredEvents.Contains(eventId))
                {
                    _currentSession.RegisteredEvents.Add(eventId);
                }

                // Add to registrations
                _currentSession.Registrations.RemoveAll(r => r.EventId == eventId);
                _currentSession.Registrations.Add(registration);

                // Save to separate storage for persistence
                await SaveRegistrationAsync(registration);
                await UpdateLastActivityAsync();
                NotifySessionChanged();
                await SendNotificationAsync("Registration completed successfully!");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error registering for event {EventId}", eventId);
                await SendNotificationAsync("Error completing registration");
                throw;
            }
        }

        public async Task CancelRegistrationAsync(int eventId)
        {
            _currentSession.RegisteredEvents.Remove(eventId);
            var registration = _currentSession.Registrations.FirstOrDefault(r => r.EventId == eventId);
            if (registration != null)
            {
                registration.Status = RegistrationStatus.Cancelled;
                await SaveRegistrationAsync(registration);
            }
            
            await UpdateLastActivityAsync();
            NotifySessionChanged();
            await SendNotificationAsync("Registration cancelled");
        }

        public async Task UpdateRegistrationAsync(string registrationId, EventRegistration registration)
        {
            var existingRegistration = _currentSession.Registrations.FirstOrDefault(r => r.RegistrationId == registrationId);
            if (existingRegistration != null)
            {
                var index = _currentSession.Registrations.IndexOf(existingRegistration);
                _currentSession.Registrations[index] = registration;
                await SaveRegistrationAsync(registration);
                await UpdateLastActivityAsync();
                NotifySessionChanged();
            }
        }

        public async Task MarkAttendanceAsync(int eventId, AttendanceType attendanceType = AttendanceType.CheckIn)
        {
            if (!_currentSession.AttendedEvents.Contains(eventId))
            {
                _currentSession.AttendedEvents.Add(eventId);
            }

            // Update registration status
            var registration = _currentSession.Registrations.FirstOrDefault(r => r.EventId == eventId);
            if (registration != null)
            {
                registration.Status = RegistrationStatus.Attended;
                registration.AttendanceTime = DateTime.Now;
                await SaveRegistrationAsync(registration);
            }

            // Save attendance record
            var attendanceRecord = new AttendanceRecord
            {
                EventId = eventId,
                UserId = _currentSession.User?.UserId ?? "anonymous",
                AttendanceTime = DateTime.Now,
                Type = attendanceType
            };

            await SaveAttendanceRecordAsync(attendanceRecord);
            await UpdateLastActivityAsync();
            NotifySessionChanged();
            await SendNotificationAsync("Attendance marked successfully");
        }

        public bool IsEventRegistered(int eventId)
        {
            return _currentSession.RegisteredEvents.Contains(eventId);
        }

        public bool IsEventViewed(int eventId)
        {
            return _currentSession.ViewedEvents.Contains(eventId);
        }

        public bool IsEventAttended(int eventId)
        {
            return _currentSession.AttendedEvents.Contains(eventId);
        }

        public async Task<List<Event>> GetViewedEventsAsync()
        {
            var allEvents = await _eventService.GetEventsAsync();
            return allEvents.Where(e => _currentSession.ViewedEvents.Contains(e.Id)).ToList();
        }

        public async Task<List<Event>> GetRegisteredEventsAsync()
        {
            var allEvents = await _eventService.GetEventsAsync();
            return allEvents.Where(e => _currentSession.RegisteredEvents.Contains(e.Id)).ToList();
        }

        public async Task<List<Event>> GetAttendedEventsAsync()
        {
            var allEvents = await _eventService.GetEventsAsync();
            return allEvents.Where(e => _currentSession.AttendedEvents.Contains(e.Id)).ToList();
        }

        public Task<EventRegistration?> GetRegistrationAsync(int eventId)
        {
            return Task.FromResult(_currentSession.Registrations.FirstOrDefault(r => r.EventId == eventId));
        }

        public Task<List<EventRegistration>> GetAllRegistrationsAsync()
        {
            return Task.FromResult(_currentSession.Registrations.ToList());
        }

        public async Task<List<AttendanceRecord>> GetAttendanceHistoryAsync()
        {
            try
            {
                var json = await _jsRuntime.InvokeAsync<string>("localStorage.getItem", ATTENDANCE_STORAGE_KEY);
                if (!string.IsNullOrEmpty(json))
                {
                    return JsonSerializer.Deserialize<List<AttendanceRecord>>(json) ?? new List<AttendanceRecord>();
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error loading attendance history");
            }
            return new List<AttendanceRecord>();
        }

        public async Task SaveSearchTermAsync(string searchTerm)
        {
            if (!string.IsNullOrWhiteSpace(searchTerm))
            {
                _currentSession.LastSearchTerm = searchTerm;
                if (!_currentSession.SearchHistory.Contains(searchTerm))
                {
                    _currentSession.SearchHistory.Insert(0, searchTerm);
                    // Keep only last 20 searches
                    if (_currentSession.SearchHistory.Count > 20)
                    {
                        _currentSession.SearchHistory = _currentSession.SearchHistory.Take(20).ToList();
                    }
                }
                await UpdateLastActivityAsync();
            }
        }

        public async Task ClearSearchHistoryAsync()
        {
            _currentSession.SearchHistory.Clear();
            _currentSession.LastSearchTerm = null;
            await PersistSessionAsync();
            NotifySessionChanged();
        }

        public async Task SetPreferenceAsync(string key, string value)
        {
            _currentSession.Preferences[key] = value;
            await PersistSessionAsync();
            NotifySessionChanged();
        }

        public Task<string?> GetPreferenceAsync(string key)
        {
            return Task.FromResult(_currentSession.Preferences.TryGetValue(key, out var value) ? value : null);
        }

        public Task<Dictionary<string, string>> GetAllPreferencesAsync()
        {
            return Task.FromResult(new Dictionary<string, string>(_currentSession.Preferences));
        }

        public Task<UserSessionStats> GetSessionStatsAsync()
        {
            var sessionTime = DateTime.Now - _currentSession.CreatedAt;
            var topSearchTerms = _currentSession.SearchHistory
                .GroupBy(s => s)
                .OrderByDescending(g => g.Count())
                .Take(5)
                .Select(g => g.Key)
                .ToList();

            return Task.FromResult(new UserSessionStats
            {
                TotalEventsViewed = _currentSession.TotalEventsViewed,
                TotalEventsRegistered = _currentSession.TotalEventsRegistered,
                TotalEventsAttended = _currentSession.TotalEventsAttended,
                TotalSearches = _currentSession.SearchHistory.Count,
                TotalSessionTime = sessionTime,
                LastActivity = _currentSession.LastActivity,
                TopSearchTerms = topSearchTerms,
                TopCategories = new List<string>() // Could be enhanced with category tracking
            });
        }

        public async Task PersistSessionAsync()
        {
            var json = JsonSerializer.Serialize(_currentSession);
            await SetLocalStorageItemAsync(SESSION_STORAGE_KEY, json);
        }

        public async Task LoadSessionAsync()
        {
            try
            {
                var json = await GetLocalStorageItemAsync(SESSION_STORAGE_KEY);
                if (!string.IsNullOrEmpty(json))
                {
                    var session = JsonSerializer.Deserialize<UserSession>(json);
                    if (session != null)
                    {
                        _currentSession = session;
                        _currentSession.LastActivity = DateTime.Now;
                    }
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error loading session");
                _currentSession = new UserSession();
            }
        }

        public async Task ClearSessionAsync()
        {
            _currentSession = new UserSession();
            await RemoveLocalStorageItemAsync(SESSION_STORAGE_KEY);
            await RemoveLocalStorageItemAsync(REGISTRATIONS_STORAGE_KEY);
            await RemoveLocalStorageItemAsync(ATTENDANCE_STORAGE_KEY);
            NotifySessionChanged();
            await SendNotificationAsync("Session cleared");
        }

        private async Task SaveRegistrationAsync(EventRegistration registration)
        {
            try
            {
                var registrations = await GetAllStoredRegistrationsAsync();
                registrations.RemoveAll(r => r.RegistrationId == registration.RegistrationId);
                registrations.Add(registration);
                
                var json = JsonSerializer.Serialize(registrations);
                await _jsRuntime.InvokeVoidAsync("localStorage.setItem", REGISTRATIONS_STORAGE_KEY, json);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error saving registration");
            }
        }

        private async Task SaveAttendanceRecordAsync(AttendanceRecord record)
        {
            try
            {
                var records = await GetAttendanceHistoryAsync();
                records.Add(record);
                
                var json = JsonSerializer.Serialize(records);
                await _jsRuntime.InvokeVoidAsync("localStorage.setItem", ATTENDANCE_STORAGE_KEY, json);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error saving attendance record");
            }
        }

        private async Task<List<EventRegistration>> GetAllStoredRegistrationsAsync()
        {
            try
            {
                var json = await _jsRuntime.InvokeAsync<string>("localStorage.getItem", REGISTRATIONS_STORAGE_KEY);
                if (!string.IsNullOrEmpty(json))
                {
                    return JsonSerializer.Deserialize<List<EventRegistration>>(json) ?? new List<EventRegistration>();
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error loading registrations");
            }
            return new List<EventRegistration>();
        }

        private void NotifySessionChanged()
        {
            SessionChanged?.Invoke();
        }

        private async Task SendNotificationAsync(string message)
        {
            NotificationReceived?.Invoke(message);
            await Task.CompletedTask;
        }

        private async Task<string?> GetLocalStorageItemAsync(string key)
        {
            try
            {
                return await _jsRuntime.InvokeAsync<string>("localStorage.getItem", key);
            }
            catch (InvalidOperationException)
            {
                // JavaScript interop not available during prerendering
                return null;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error reading from localStorage key: {Key}", key);
                return null;
            }
        }

        private async Task SetLocalStorageItemAsync(string key, string value)
        {
            try
            {
                await _jsRuntime.InvokeVoidAsync("localStorage.setItem", key, value);
            }
            catch (InvalidOperationException)
            {
                // JavaScript interop not available during prerendering - this is expected
                _logger.LogDebug("JavaScript interop not available during prerendering");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error writing to localStorage key: {Key}", key);
            }
        }

        private async Task RemoveLocalStorageItemAsync(string key)
        {
            try
            {
                await _jsRuntime.InvokeVoidAsync("localStorage.removeItem", key);
            }
            catch (InvalidOperationException)
            {
                // JavaScript interop not available during prerendering - this is expected
                _logger.LogDebug("JavaScript interop not available during prerendering");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error removing from localStorage key: {Key}", key);
            }
        }

        public void Dispose()
        {
            _activityTimer?.Dispose();
        }
    }
}
