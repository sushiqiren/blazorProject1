using EventEase.Models;

namespace EventEase.Services
{
    public class EventService : IEventService
    {
        private readonly List<Event> _events;

        public EventService()
        {
            // Sample data for development
            _events = new List<Event>
            {
                new Event
                {
                    Id = 1,
                    Name = "Tech Conference 2025",
                    Date = DateTime.Now.AddDays(15),
                    Location = "Convention Center, Downtown",
                    Description = "Join industry leaders for the latest in technology trends, networking opportunities, and hands-on workshops.",
                    Category = "Technology",
                    Price = 299.99m,
                    ImageUrl = "https://via.placeholder.com/300x200/4285f4/ffffff?text=Tech+Conference",
                    IsFeatured = true
                },
                new Event
                {
                    Id = 2,
                    Name = "Local Food Festival",
                    Date = DateTime.Now.AddDays(7),
                    Location = "City Park",
                    Description = "Celebrate local cuisine with food trucks, live music, and family-friendly activities.",
                    Category = "Food & Drink",
                    Price = 0,
                    ImageUrl = "https://via.placeholder.com/300x200/34a853/ffffff?text=Food+Festival",
                    IsFeatured = false
                },
                new Event
                {
                    Id = 3,
                    Name = "Art Gallery Opening",
                    Date = DateTime.Now.AddDays(3),
                    Location = "Modern Art Museum",
                    Description = "Explore contemporary art from emerging local artists in this exclusive gallery opening.",
                    Category = "Arts & Culture",
                    Price = 25.00m,
                    ImageUrl = "https://via.placeholder.com/300x200/ea4335/ffffff?text=Art+Gallery",
                    IsFeatured = true
                },
                new Event
                {
                    Id = 4,
                    Name = "Running Marathon",
                    Date = DateTime.Now.AddDays(30),
                    Location = "Riverside Trail",
                    Description = "Annual city marathon with 5K, 10K, and full marathon distances. All fitness levels welcome.",
                    Category = "Sports",
                    Price = 45.00m,
                    ImageUrl = "https://via.placeholder.com/300x200/fbbc05/ffffff?text=Marathon",
                    IsFeatured = false
                },
                new Event
                {
                    Id = 5,
                    Name = "Business Networking Mixer",
                    Date = DateTime.Now.AddDays(5),
                    Location = "Hotel Grand Ballroom",
                    Description = "Connect with local business professionals, entrepreneurs, and industry leaders.",
                    Category = "Business",
                    Price = 35.00m,
                    ImageUrl = "https://via.placeholder.com/300x200/9c27b0/ffffff?text=Networking",
                    IsFeatured = false
                },
                new Event
                {
                    Id = 6,
                    Name = "Live Jazz Concert",
                    Date = DateTime.Now.AddDays(12),
                    Location = "Blue Note Club",
                    Description = "An intimate evening with renowned jazz musicians performing classic and contemporary pieces.",
                    Category = "Music",
                    Price = 55.00m,
                    ImageUrl = "https://via.placeholder.com/300x200/ff9800/ffffff?text=Jazz+Concert",
                    IsFeatured = true
                }
            };
        }

        public async Task<List<Event>> GetEventsAsync()
        {
            // Simulate async operation
            await Task.Delay(100);
            return _events.OrderBy(e => e.Date).ToList();
        }

        public async Task<Event?> GetEventByIdAsync(int id)
        {
            await Task.Delay(50);
            return _events.FirstOrDefault(e => e.Id == id);
        }

        public async Task<List<Event>> GetFeaturedEventsAsync()
        {
            await Task.Delay(100);
            return _events.Where(e => e.IsFeatured).OrderBy(e => e.Date).ToList();
        }

        public async Task<List<Event>> SearchEventsAsync(string searchTerm)
        {
            await Task.Delay(100);
            if (string.IsNullOrWhiteSpace(searchTerm))
                return await GetEventsAsync();

            var term = searchTerm.ToLower();
            return _events.Where(e => 
                e.Name.ToLower().Contains(term) ||
                e.Location.ToLower().Contains(term) ||
                e.Category.ToLower().Contains(term) ||
                e.Description.ToLower().Contains(term)
            ).OrderBy(e => e.Date).ToList();
        }
    }
}
