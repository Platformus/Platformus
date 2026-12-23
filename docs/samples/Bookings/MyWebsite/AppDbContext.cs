using Microsoft.EntityFrameworkCore;
using MyWebsite.Bookings;
using MyWebsite.Bookings.Data.Entities;
using Platformus.Content.Data;
using Platformus.Core.Data;
using Platformus.Core.Data.Entities;
using Platformus.Core.Shared;

namespace MyWebsite;

public class AppDbContext : DbContext
{
  public AppDbContext(DbContextOptions<AppDbContext> options) : base(options)
  {
  }

  protected override void OnModelCreating(ModelBuilder modelBuilder)
  {
    PlatformusCoreDbContext.OnModelCreating(this, modelBuilder);
    PlatformusContentDbContext.OnModelCreating(this, modelBuilder);

    modelBuilder.Entity<Booking>(etb => {
      etb.HasKey(e => e.Id);
      etb.Property(e => e.Name).IsRequired().HasMaxLength(64);
      etb.Property(e => e.Phone).IsRequired().HasMaxLength(32);
      etb.HasIndex(e => e.Date);
      etb.ToTable("Bookings");
    });

    #region Permissions
    // The negative IDs never clash with the generated ones (each new class gets its permissions too).
    modelBuilder.Entity<Permission>().HasData(
      new Permission { Id = -1, Name = "View bookings", Code = BookingPermissions.View, Position = 30 },
      new Permission { Id = -2, Name = "Manage bookings", Code = BookingPermissions.Manage, Position = 31 }
    );

    // The administrators get the manage permission, it includes the view one.
    modelBuilder.Entity<RolePermission>().HasData(new RolePermission { RoleId = Roles.AdministratorId, PermissionId = -2 });
    #endregion
  }
}
