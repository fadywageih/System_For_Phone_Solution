using System.Text.Json;
using System_For_Phone.Models.Auth;

namespace System_For_Phone.Services
{
    public class JsonUserService
    {
        private readonly string _filePath;
        private readonly SemaphoreSlim _semaphore = new SemaphoreSlim(1, 1);
        private List<JsonUser> _usersCache = new List<JsonUser>();

        public JsonUserService()
        {
            _filePath = Path.Combine(Directory.GetCurrentDirectory(), "Data", "users.json");
            LoadUsers();
        }

        private void LoadUsers()
        {
            if (File.Exists(_filePath))
            {
                var json = File.ReadAllText(_filePath);
                _usersCache = JsonSerializer.Deserialize<List<JsonUser>>(json)
                    ?? new List<JsonUser>();
            }
            else
            {
                _usersCache = new List<JsonUser>();
            }
        }

        public List<JsonUser> GetAllUsers() => _usersCache;

        public JsonUser? GetUserByUsername(string username)
        {
            return _usersCache.FirstOrDefault(u =>
                u.Username.Equals(username, StringComparison.OrdinalIgnoreCase));
        }

        public JsonUser? GetUserById(string id)
        {
            return _usersCache.FirstOrDefault(u => u.Id == id);
        }

        public async Task<bool> UpdateUserPasswordAsync(string username, string newPasswordHash)
        {
            await _semaphore.WaitAsync();
            try
            {
                var user = _usersCache.FirstOrDefault(u =>
                    u.Username.Equals(username, StringComparison.OrdinalIgnoreCase));

                if (user == null) return false;

                user.PasswordHash = newPasswordHash;
                await SaveUsersAsync();
                return true;
            }
            finally
            {
                _semaphore.Release();
            }
        }

        private async Task SaveUsersAsync()
        {
            var json = JsonSerializer.Serialize(_usersCache, new JsonSerializerOptions
            {
                WriteIndented = true
            });
            await File.WriteAllTextAsync(_filePath, json);
        }
    }
}
