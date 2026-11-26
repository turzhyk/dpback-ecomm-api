using DPBack.Domain.Enums;

namespace DPBack.Domain.Models
{
    public class User
    {
        public Guid Id { get; set; }
        public required string Login { get; set; }
        public string PasswordHash { get; set; } = "";
        public required string Email { get; set; }
        public required UserRole Role { get; set; }
        public required DateTime CreatedAt { get; set; }

        public User()
        {
        }

        public static User Register(string login, string email, DateTime now)
            => new()
            {
                Id = Guid.NewGuid(),
                Login = login,
                
                Email = email,
                CreatedAt = now,
                Role = UserRole.User
            };

        public static User Seed(Guid id, string login, string passwordHash, string email, UserRole role,
            DateTime createdAt)
            => new()
            {
                Id = id,
                Login = login,
                PasswordHash = passwordHash,
                Email = email,
                Role = role,
                CreatedAt = createdAt
            };

        public User(Guid id, string login, string passwordHash, string email, UserRole role, DateTime createdAt)
        {
            Id = id;
            Login = login;
            PasswordHash = passwordHash;
            Email = email;
            Role = role;
            CreatedAt = createdAt;
        }

        public void SetPasswordHash(string passwordHash)
        {
            PasswordHash = passwordHash;
        }
    }
}