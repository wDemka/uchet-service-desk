using Microsoft.EntityFrameworkCore;
using Uchet.Api.Models;

namespace Uchet.Api.Data;

public class AppDbContext : DbContext
{
    public AppDbContext(DbContextOptions<AppDbContext> options) : base(options) { }

    public DbSet<Device> Devices => Set<Device>();
    public DbSet<Request> Requests => Set<Request>();
    public DbSet<User> Users => Set<User>();

    protected override void OnModelCreating(ModelBuilder b)
    {
        b.Entity<Device>().HasIndex(d => d.Inv).IsUnique();
        b.Entity<Request>().HasIndex(r => r.Number).IsUnique();
        b.Entity<User>().HasIndex(u => u.Login).IsUnique();
    }
}