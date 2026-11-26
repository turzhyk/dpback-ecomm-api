namespace DPBack.Domain.Models;

public class RefreshToken
{
    public Guid Id { get; private set; }
    public Guid UserId { get; private set; }
    public User User { get; private set; } = null!;
    public string Token { get; private set; } = "";
    public DateTime ExpiresAt { get; private set; }
    public bool IsRevoked { get; private set; } = false;

    public static RefreshToken Create(Guid userId, string token, DateTime expiresAt)
        => new()
        {
            Id = Guid.NewGuid(),
            ExpiresAt = expiresAt,
            Token = token,
            UserId = userId
        };

    public void Revoke()
    {
        if (!IsRevoked)
            IsRevoked = true;
    }
}