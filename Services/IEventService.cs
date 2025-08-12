using EventEase.Models;

namespace EventEase.Services
{
    public interface IEventService
    {
        Task<List<Event>> GetEventsAsync();
        Task<Event?> GetEventByIdAsync(int id);
        Task<List<Event>> GetFeaturedEventsAsync();
        Task<List<Event>> SearchEventsAsync(string searchTerm);
    }
}
