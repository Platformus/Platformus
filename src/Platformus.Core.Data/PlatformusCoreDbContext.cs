// SPDX-FileCopyrightText: Dmitry Sikorsky <dmitry@sikorsky.pro>
// SPDX-License-Identifier: Apache-2.0

using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata;
using Platformus.Core.Data.Entities;
using Platformus.Core.Data.Extensions;
using Platformus.Core.Shared;

namespace Platformus.Core.Data;

/// <summary>
/// Describes the whole core module schema (keys, foreign keys, indexes, lengths, and lookup data), so the database can
/// be created by EF Core (EnsureCreated or migrations) for any provider.
/// </summary>
public static class PlatformusCoreDbContext
{
  /// <summary>
  /// Configures the core module entities. Call it from <c>OnModelCreating</c> of the app database context.
  /// </summary>
  /// <param name="dbContext">App database context.</param>
  /// <param name="modelBuilder">Model builder.</param>
  public static void OnModelCreating(DbContext dbContext, ModelBuilder modelBuilder)
  {
    modelBuilder.Entity<Entities.File>(etb => {
      etb.HasKey(e => e.Id);
      etb.Property(e => e.Id).IsRequired().HasMaxLength(FileIds.Length);
      etb.Property(e => e.ParentId).HasMaxLength(FileIds.Length);
      etb.Property(e => e.Name).IsRequired().HasMaxLength(256);
      etb.Property(e => e.StorageFilepath).HasMaxLength(256);
      etb.Property(e => e.ContentType).HasMaxLength(128);
      etb.Property(e => e.Created).IsUtc().Metadata.SetAfterSaveBehavior(PropertySaveBehavior.Ignore);
      etb.HasOne(e => e.Parent).WithMany().HasForeignKey(e => e.ParentId).OnDelete(DeleteBehavior.Restrict);
      // The names are unique in a folder, the service checks it (see FileService), and the folder is listed by it.
      etb.HasIndex(e => new { e.ParentId, e.Name });
      etb.HasIndex(e => e.StorageFilepath).IsUnique();
      etb.ToTable("Files");
    });

    modelBuilder.Entity<Entities.LocalizedFile>(etb => {
      etb.HasKey(e => new { e.FileId, e.CultureId });
      etb.Property(e => e.FileId).IsRequired().HasMaxLength(FileIds.Length);
      etb.Property(e => e.CultureId).IsRequired().HasMaxLength(2);
      etb.Property(e => e.Alt).HasMaxLength(256);
      etb.HasOne(e => e.File).WithMany(e => e.LocalizedFiles).HasForeignKey(e => e.FileId).OnDelete(DeleteBehavior.Cascade);
      etb.HasOne(e => e.Culture).WithMany().HasForeignKey(e => e.CultureId).OnDelete(DeleteBehavior.Cascade);
      etb.ToTable("LocalizedFiles");
    });

    modelBuilder.Entity<User>(etb => {
      etb.HasKey(e => e.Id);
      etb.Property(e => e.Id).ValueGeneratedOnAdd();
      etb.Property(e => e.Name).IsRequired().HasMaxLength(64);
      etb.Property(e => e.Created).IsUtc().Metadata.SetAfterSaveBehavior(PropertySaveBehavior.Ignore);
      etb.ToTable("Users");
    });

    modelBuilder.Entity<Credential>(etb => {
      etb.HasKey(e => e.Id);
      etb.Property(e => e.Id).ValueGeneratedOnAdd();
      etb.Property(e => e.UserId).Metadata.SetAfterSaveBehavior(PropertySaveBehavior.Ignore);
      etb.Property(e => e.CredentialTypeId).IsRequired().HasMaxLength(16);
      etb.Property(e => e.Identifier).IsRequired().HasMaxLength(64);
      etb.Property(e => e.Secret).HasMaxLength(1024);
      etb.Property(e => e.Extra).HasMaxLength(1024);
      etb.HasOne(e => e.User).WithMany(e => e.Credentials).HasForeignKey(e => e.UserId).OnDelete(DeleteBehavior.Cascade);
      etb.HasOne(e => e.CredentialType).WithMany(e => e.Credentials).HasForeignKey(e => e.CredentialTypeId).OnDelete(DeleteBehavior.Restrict);
      etb.HasIndex(e => new { e.CredentialTypeId, e.Identifier }).IsUnique();
      etb.ToTable("Credentials");
    });

    modelBuilder.Entity<CredentialType>(etb => {
      etb.HasKey(e => e.Id);
      etb.Property(e => e.Id).IsRequired().HasMaxLength(16);
      etb.Property(e => e.Name).IsRequired().HasMaxLength(64);
      etb.HasData(
        new CredentialType { Id = CredentialTypes.EmailAndPassword, Name = "CredentialTypes.EmailAndPassword", Position = 1 },
        new CredentialType { Id = CredentialTypes.ApiKey, Name = "CredentialTypes.ApiKey", Position = 2 }
      );

      etb.ToTable("CredentialTypes");
    });

    modelBuilder.Entity<RefreshToken>(etb => {
      etb.HasKey(e => e.Id);
      etb.Property(e => e.Id).IsRequired().HasMaxLength(64);
      etb.Property(e => e.UserId).Metadata.SetAfterSaveBehavior(PropertySaveBehavior.Ignore);
      etb.Property(e => e.Created).IsUtc().Metadata.SetAfterSaveBehavior(PropertySaveBehavior.Ignore);
      etb.Property(e => e.Used).IsUtc();
      etb.HasOne(e => e.User).WithMany().HasForeignKey(e => e.UserId).OnDelete(DeleteBehavior.Cascade);
      etb.ToTable("RefreshTokens");
    });

    modelBuilder.Entity<Role>(etb => {
      etb.HasKey(e => e.Id);
      etb.Property(e => e.Id).ValueGeneratedOnAdd();
      etb.Property(e => e.Name).IsRequired().HasMaxLength(64);
      etb.Property(e => e.Code).IsRequired().HasMaxLength(32);
      etb.HasIndex(e => e.Code).IsUnique();
      etb.HasData(
        new Role { Id = Roles.AdministratorId, Name = "Administrator", Code = Roles.AdministratorCode, Position = 1 }
      );

      etb.ToTable("Roles");
    });

    modelBuilder.Entity<UserRole>(etb => {
      etb.HasKey(e => new { e.UserId, e.RoleId });
      etb.HasOne(e => e.User).WithMany(e => e.UserRoles).HasForeignKey(e => e.UserId).OnDelete(DeleteBehavior.Cascade);
      etb.HasOne(e => e.Role).WithMany(e => e.UserRoles).HasForeignKey(e => e.RoleId).OnDelete(DeleteBehavior.Cascade);
      etb.ToTable("UserRoles");
    });

    modelBuilder.Entity<Permission>(etb => {
      etb.HasKey(e => e.Id);
      etb.Property(e => e.Id).ValueGeneratedOnAdd();
      // The codes and names of the permissions of the modules can be longer (e.g. "Content.NewsArticle.Manage" of a class).
      etb.Property(e => e.Name).IsRequired().HasMaxLength(128);
      etb.Property(e => e.Code).IsRequired().HasMaxLength(64);
      etb.HasIndex(e => e.Code).IsUnique();
      etb.HasData(
        new Permission { Id = 105, Name = "View files", Code = Permissions.FilesView, Position = 40 },
        new Permission { Id = 106, Name = "Manage files", Code = Permissions.FilesManage, Position = 50 },
        new Permission { Id = 101, Name = "View access", Code = Permissions.AccessView, Position = 60 },
        new Permission { Id = 102, Name = "Manage access", Code = Permissions.AccessManage, Position = 70 },
        new Permission { Id = 103, Name = "View configuration", Code = Permissions.ConfigurationView, Position = 100 },
        new Permission { Id = 104, Name = "Manage configuration", Code = Permissions.ConfigurationManage, Position = 110 }
      );

      etb.ToTable("Permissions");
    });

    modelBuilder.Entity<RolePermission>(etb => {
      etb.HasKey(e => new { e.RoleId, e.PermissionId });
      etb.HasOne(e => e.Role).WithMany(e => e.RolePermissions).HasForeignKey(e => e.RoleId).OnDelete(DeleteBehavior.Cascade);
      etb.HasOne(e => e.Permission).WithMany(e => e.RolePermissions).HasForeignKey(e => e.PermissionId).OnDelete(DeleteBehavior.Cascade);
      etb.HasData(
        // The administrator gets only the manage permissions (they include the view ones).
        new RolePermission { RoleId = Roles.AdministratorId, PermissionId = 106 },
        new RolePermission { RoleId = Roles.AdministratorId, PermissionId = 102 },
        new RolePermission { RoleId = Roles.AdministratorId, PermissionId = 104 }
      );

      etb.ToTable("RolePermissions");
    });

    modelBuilder.Entity<Culture>(etb => {
      etb.HasKey(e => e.Id);
      etb.Property(e => e.Id).IsRequired().HasMaxLength(2);
      etb.Property(e => e.Name).IsRequired().HasMaxLength(64);
      etb.HasData(new Culture { Id = "en", Name = "English", IsDefault = true });
      etb.ToTable("Cultures");
    });

    modelBuilder.Entity<Configuration>(etb => {
      etb.HasKey(e => e.Id);
      etb.Property(e => e.Id).ValueGeneratedOnAdd();
      etb.Property(e => e.Name).IsRequired().HasMaxLength(64);
      etb.Property(e => e.Code).IsRequired().HasMaxLength(32);
      etb.HasIndex(e => e.Code).IsUnique();
      etb.HasData(
        new Configuration { Id = 101, Name = "SMTP", Code = "Smtp", Position = 101 }
      );

      etb.ToTable("Configurations");
    });

    modelBuilder.Entity<Variable>(etb => {
      etb.HasKey(e => e.Id);
      etb.Property(e => e.Id).ValueGeneratedOnAdd();
      etb.Property(e => e.ConfigurationId).Metadata.SetAfterSaveBehavior(PropertySaveBehavior.Ignore);
      etb.Property(e => e.Name).IsRequired().HasMaxLength(64);
      etb.Property(e => e.Code).IsRequired().HasMaxLength(32);
      etb.Property(e => e.Value).HasMaxLength(1024);
      etb.HasOne(e => e.Configuration).WithMany(e => e.Variables).HasForeignKey(e => e.ConfigurationId).OnDelete(DeleteBehavior.Cascade);
      etb.HasIndex(e => new { e.ConfigurationId, e.Code }).IsUnique();
      etb.HasData(
        new Variable { Id = 101, ConfigurationId = 101, Name = "Host", Code = "Host", Value = string.Empty, Position = 101 },
        new Variable { Id = 102, ConfigurationId = 101, Name = "Port", Code = "Port", Value = "587", Position = 102 },
        new Variable { Id = 103, ConfigurationId = 101, Name = "Use SSL", Code = "UseSsl", Value = "true", Position = 103 },
        new Variable { Id = 104, ConfigurationId = 101, Name = "Username", Code = "Username", Value = string.Empty, Position = 104 },
        new Variable { Id = 105, ConfigurationId = 101, Name = "Password", Code = "Password", Value = string.Empty, Position = 105 },
        new Variable { Id = 106, ConfigurationId = 101, Name = "Sender email", Code = "SenderEmail", Value = string.Empty, Position = 106 },
        new Variable { Id = 107, ConfigurationId = 101, Name = "Sender name", Code = "SenderName", Value = string.Empty, Position = 107 }
      );

      etb.ToTable("Variables");
    });
  }
}
