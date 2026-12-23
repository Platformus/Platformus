// SPDX-FileCopyrightText: Dmitry Sikorsky <dmitry@sikorsky.pro>
// SPDX-License-Identifier: Apache-2.0

using Microsoft.EntityFrameworkCore;
using Platformus.Content.Data;
using Platformus.Core.Data;
using Platformus.TestHost.Products;

namespace Platformus.TestHost;

/// <summary>
/// Database context of the test host: the Platformus modules and the test entity.
/// </summary>
public class TestDbContext : DbContext
{
  /// <summary>
  /// Creates the context.
  /// </summary>
  public TestDbContext(DbContextOptions<TestDbContext> options) : base(options)
  {
  }

  /// <inheritdoc/>
  protected override void OnModelCreating(ModelBuilder modelBuilder)
  {
    PlatformusCoreDbContext.OnModelCreating(this, modelBuilder);
    PlatformusContentDbContext.OnModelCreating(this, modelBuilder);

    modelBuilder.Entity<ProductEntity>(etb => {
      etb.HasKey(e => e.Id);
      etb.Property(e => e.Id).ValueGeneratedOnAdd();
      etb.Property(e => e.Name).IsRequired().HasMaxLength(128);
      etb.Property(e => e.Price).HasPrecision(18, 2);
      etb.HasOne(e => e.Image).WithMany().HasForeignKey(e => e.ImageId).OnDelete(DeleteBehavior.Restrict);
      etb.ToTable("Products");
    });

    base.OnModelCreating(modelBuilder);
  }
}
