using System.Security.Cryptography;
using System.Text;
using System.Text.Json;

namespace OPCApiService.Services
{
    public class UserRecord
    {
        public string Username { get; set; } = "";
        public string PasswordHash { get; set; } = "";
    }

    public class UserService
    {
        private readonly string _filePath;
        private readonly List<UserRecord> _users;

        public UserService(IWebHostEnvironment env)
        {
            _filePath = Path.Combine(env.ContentRootPath, "Data", "users.json");

            if (!File.Exists(_filePath))
                throw new Exception("users.json not found");

            var json = File.ReadAllText(_filePath);
            _users = JsonSerializer.Deserialize<List<UserRecord>>(json)
                     ?? new List<UserRecord>();
        }

        public bool ValidateUser(string username, string password)
        {
            var hash = Md5(password);

            return _users.Any(u =>
                u.Username.Equals(username, StringComparison.OrdinalIgnoreCase) &&
                u.PasswordHash == hash
            );
        }

        public bool UserExists(string username)
        {
            return _users.Any(u => u.Username.Equals(username, StringComparison.OrdinalIgnoreCase));
        }

        public bool Register(string username, string password)
        {
            if (UserExists(username))
                return false;

            var record = new UserRecord
            {
                Username = username,
                PasswordHash = Md5(password)
            };

            _users.Add(record);
            SaveChanges();
            return true;
        }

        private void SaveChanges()
        {
            var json = JsonSerializer.Serialize(_users, new JsonSerializerOptions
            {
                WriteIndented = true
            });

            File.WriteAllText(_filePath, json);
        }

        private static string Md5(string input)
        {
            using var md5 = MD5.Create();
            var bytes = md5.ComputeHash(Encoding.UTF8.GetBytes(input));
            return BitConverter.ToString(bytes).Replace("-", "").ToLower();
        }
    }
}
