using DPBack.Domain.Models;
using Microsoft.EntityFrameworkCore;

namespace DPBack.Infrastructure.Contexts;

public class UserStoreDbContext : DbContext
{
    public UserStoreDbContext(DbContextOptions<UserStoreDbContext> options) : base(options)
    {
    }

    public DbSet<User> Users { get; set; }
    public DbSet<CustomerAddress> Addresses { get; set; }
    public DbSet<RefreshToken> RefreshTokens { get; set; }
  


}