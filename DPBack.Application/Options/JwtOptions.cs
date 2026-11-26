namespace DPBack.Application.Options;

public class JwtOptions
{
    public required string Secret { get; set; }
    public required string Issuer { get; set; }
    public required string Audience { get; set; }
    public required int TokenLifetimeInMinutes { get; set; }
    public required int RefreshTokenLifetimeInDays { get; set; }
}