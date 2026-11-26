using DPBack.Application.Abstractions;
using DPBack.Domain.Models;
using DPBack.Infrastructure.Contexts;
using Microsoft.EntityFrameworkCore;

namespace DPBack.Infrastructure.Repositories;

public class UsersRepository(UserStoreDbContext context) : IUsersRepository
{
    public async Task<bool> UserWithIdExistsAsync(Guid id, CancellationToken cToken)
    {
        return await context.Users.AnyAsync(x => x.Id == id, cToken);
    }

    public async Task<User?> GetByEmailAsync(string email, CancellationToken cToken)
    {
        var user = await context.Users.FirstOrDefaultAsync(u => u.Email == email, cToken);
        if (user == null)
            return null;
        return user;
    }

    public async Task<User?> GetByIdAsync(Guid id, CancellationToken cToken)
    {
        var user = await context.Users.FirstOrDefaultAsync(u => u.Id == id, cToken);
        if (user == null)
            return null;
        return user;
    }

    public async Task<Guid> CreateAsync(User user, CancellationToken cToken)
    {
        await context.Users.AddAsync(user, cToken);
        await context.SaveChangesAsync(cToken);
        return user.Id;
    }


    public async Task AddRefreshTokenAsync(RefreshToken token, CancellationToken cToken) =>
        await context.RefreshTokens.AddAsync(token, cToken);


    public async Task<RefreshToken?> GetRefreshTokenByTokenAsync(string token, CancellationToken cToken)
    {
        var entity = await context.RefreshTokens
            .FirstOrDefaultAsync(x => x.Token == token, cToken);
        if (entity == null)
            return null;
        return entity;
    }


    public async Task<int> DeleteExpiredTokensAsync(DateTime now, CancellationToken cToken)
    {
        return await context.RefreshTokens.Where(x => x.ExpiresAt < now).ExecuteDeleteAsync(cToken);
    }

    public async Task SaveChangesAsync(CancellationToken cToken) =>
        await context.SaveChangesAsync(cToken);
}