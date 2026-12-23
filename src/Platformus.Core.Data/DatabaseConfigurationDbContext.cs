// SPDX-FileCopyrightText: Dmitry Sikorsky <dmitry@sikorsky.pro>
// SPDX-License-Identifier: Apache-2.0

using Microsoft.EntityFrameworkCore;
using ConfigurationEntity = Platformus.Core.Data.Entities.Configuration;
using VariableEntity = Platformus.Core.Data.Entities.Variable;

namespace Platformus.Core.Data;

// Minimal database context for DatabaseConfigurationProvider. It can't use the app one, as the configuration is loaded
// before the DI container is built.
internal sealed class DatabaseConfigurationDbContext : DbContext
{
  /// <summary>
  /// Creates the database context.
  /// </summary>
  public DatabaseConfigurationDbContext(DbContextOptions<DatabaseConfigurationDbContext> options) : base(options)
  {
  }

  /// <inheritdoc/>
  /// <remarks>
  /// Maps only the configurations and variables.
  /// </remarks>
  protected override void OnModelCreating(ModelBuilder modelBuilder)
  {
    modelBuilder.Entity<ConfigurationEntity>(etb => {
      etb.HasKey(e => e.Id);
      etb.ToTable("Configurations");
    });

    modelBuilder.Entity<VariableEntity>(etb => {
      etb.HasKey(e => e.Id);
      etb.HasOne(e => e.Configuration).WithMany(e => e.Variables).HasForeignKey(e => e.ConfigurationId);
      etb.ToTable("Variables");
    });
  }
}
