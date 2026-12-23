using Microsoft.EntityFrameworkCore;
using Platformus.Content.Data;
using Platformus.Core.Data;

namespace PlatformusApp;

public class AppDbContext : DbContext
{
  public AppDbContext(DbContextOptions<AppDbContext> options) : base(options)
  {
  }

  protected override void OnModelCreating(ModelBuilder modelBuilder)
  {
    PlatformusCoreDbContext.OnModelCreating(this, modelBuilder);
    PlatformusContentDbContext.OnModelCreating(this, modelBuilder);
    base.OnModelCreating(modelBuilder);
  }
}
