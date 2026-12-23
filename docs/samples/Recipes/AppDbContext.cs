using App.Data.Entities;
using App.Registration;
using Microsoft.EntityFrameworkCore;
using Platformus.Content.Data;
using Platformus.Core.Data;
using Platformus.Core.Data.Entities;

namespace App;

public class AppDbContext : DbContext
{
  public AppDbContext(DbContextOptions<AppDbContext> options) : base(options)
  {
  }

  protected override void OnModelCreating(ModelBuilder modelBuilder)
  {
    PlatformusCoreDbContext.OnModelCreating(this, modelBuilder);
    PlatformusContentDbContext.OnModelCreating(this, modelBuilder);

    #region Address
    modelBuilder.Entity<Address>(etb => {
      etb.HasKey(e => e.Id);
      etb.Property(e => e.City).IsRequired().HasMaxLength(64);
      etb.Property(e => e.Street).IsRequired().HasMaxLength(128);
      etb.HasOne(e => e.User).WithMany().HasForeignKey(e => e.UserId).OnDelete(DeleteBehavior.Cascade);
      etb.ToTable("Addresses");
    });
    #endregion

    #region Role
    modelBuilder.Entity<Role>().HasData(new Role { Id = -1, Name = "Customer", Code = Customers.RoleCode, Position = 10 });
    #endregion
  }
}
