// SPDX-FileCopyrightText: Dmitry Sikorsky <dmitry@sikorsky.pro>
// SPDX-License-Identifier: Apache-2.0

using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata;
using Platformus.Content.Data.Entities;
using Platformus.Content.Shared;
using Platformus.Core.Data.Entities;
using Platformus.Core.Data.Extensions;

namespace Platformus.Content.Data;

/// <summary>
/// Describes the whole content module schema (keys, foreign keys, indexes, lengths, and lookup data), so the database
/// can be created by EF Core (EnsureCreated or migrations) for any provider.
/// </summary>
/// <remarks>
/// SQL Server doesn't allow cascades from a table to itself or multiple cascade paths to a table, so such foreign keys
/// are <see cref="DeleteBehavior.NoAction"/>, and the services delete the dependent rows explicitly.
/// </remarks>
public static class PlatformusContentDbContext
{
  /// <summary>
  /// Configures the content module entities.
  /// Call it from <c>OnModelCreating</c> of the app database context, after the core module.
  /// </summary>
  /// <param name="dbContext">App database context.</param>
  /// <param name="modelBuilder">Model builder.</param>
  public static void OnModelCreating(DbContext dbContext, ModelBuilder modelBuilder)
  {
    modelBuilder.Entity<Entities.Object>(etb => {
      etb.HasKey(e => e.Id);
      etb.Property(e => e.Id).ValueGeneratedOnAdd();
      etb.Property(e => e.ClassId).Metadata.SetAfterSaveBehavior(PropertySaveBehavior.Ignore);
      etb.Property(e => e.Created).IsUtc().Metadata.SetAfterSaveBehavior(PropertySaveBehavior.Ignore);
      etb.Property(e => e.Modified).IsUtc();
      etb.HasOne(e => e.Class).WithMany(e => e.Objects).HasForeignKey(e => e.ClassId).OnDelete(DeleteBehavior.Cascade);
      etb.ToTable("Objects");
    });

    modelBuilder.Entity<Property>(etb => {
      etb.HasKey(e => e.Id);
      etb.Property(e => e.Id).ValueGeneratedOnAdd();
      etb.Property(e => e.ObjectId).Metadata.SetAfterSaveBehavior(PropertySaveBehavior.Ignore);
      etb.Property(e => e.MemberId).Metadata.SetAfterSaveBehavior(PropertySaveBehavior.Ignore);
      etb.Property(e => e.DecimalValue).HasPrecision(28, 8);
      etb.Property(e => e.FileValueId).HasMaxLength(Core.Shared.FileIds.Length);
      etb.HasOne(e => e.Object).WithMany(e => e.Properties).HasForeignKey(e => e.ObjectId).OnDelete(DeleteBehavior.Cascade);
      etb.HasOne(e => e.Member).WithMany(e => e.Properties).HasForeignKey(e => e.MemberId).OnDelete(DeleteBehavior.NoAction);

      // The relations to an object are deleted by the object service before the object (a second cascade path isn't allowed).
      etb.HasOne(e => e.ObjectValue).WithMany().HasForeignKey(e => e.ObjectValueId).OnDelete(DeleteBehavior.NoAction);

      // A deleted file just disappears from the properties (the file manager doesn't know about the objects).
      etb.HasOne(e => e.FileValue).WithMany().HasForeignKey(e => e.FileValueId).OnDelete(DeleteBehavior.SetNull);

      // The related objects are filtered by it (e.g. the products of a category).
      etb.HasIndex(e => new { e.MemberId, e.ObjectValueId });

      // The objects are filtered and sorted by the values of a member (e.g. by a price range or by a date), the numbers
      // and the flags are in the decimal values. The text ones aren't indexed, as their length isn't limited (e.g. HTML).
      etb.HasIndex(e => new { e.MemberId, e.DecimalValue });
      etb.HasIndex(e => new { e.MemberId, e.DateTimeValue });
      etb.ToTable("Properties");
    });

    modelBuilder.Entity<LocalizedProperty>(etb => {
      etb.HasKey(e => new { e.PropertyId, e.CultureId });
      etb.Property(e => e.CultureId).IsRequired().HasMaxLength(2);
      etb.HasOne(e => e.Property).WithMany(e => e.LocalizedProperties).HasForeignKey(e => e.PropertyId).OnDelete(DeleteBehavior.Cascade);
      etb.HasOne(e => e.Culture).WithMany().HasForeignKey(e => e.CultureId).OnDelete(DeleteBehavior.Cascade);
      etb.ToTable("LocalizedProperties");
    });

    modelBuilder.Entity<Menu>(etb => {
      etb.HasKey(e => e.Id);
      etb.Property(e => e.Id).ValueGeneratedOnAdd();
      etb.Property(e => e.Name).IsRequired().HasMaxLength(64);
      etb.Property(e => e.Code).IsRequired().HasMaxLength(32);
      etb.HasIndex(e => e.Code).IsUnique();
      etb.ToTable("Menus");
    });

    modelBuilder.Entity<MenuItem>(etb => {
      etb.HasKey(e => e.Id);
      etb.Property(e => e.Id).ValueGeneratedOnAdd();
      etb.Property(e => e.MenuId).Metadata.SetAfterSaveBehavior(PropertySaveBehavior.Ignore);
      etb.Property(e => e.ParentId).Metadata.SetAfterSaveBehavior(PropertySaveBehavior.Ignore);
      etb.Property(e => e.Path).IsRequired().HasMaxLength(256).Metadata.SetAfterSaveBehavior(PropertySaveBehavior.Ignore);
      etb.Property(e => e.Url).HasMaxLength(128);
      etb.HasOne(e => e.Menu).WithMany(e => e.MenuItems).HasForeignKey(e => e.MenuId).OnDelete(DeleteBehavior.Cascade);
      etb.HasOne(e => e.Parent).WithMany().HasForeignKey(e => e.ParentId).OnDelete(DeleteBehavior.NoAction);
      etb.HasIndex(e => e.Path);
      etb.ToTable("MenuItems");
    });

    modelBuilder.Entity<LocalizedMenuItem>(etb => {
      etb.HasKey(e => new { e.MenuItemId, e.CultureId });
      etb.Property(e => e.CultureId).IsRequired().HasMaxLength(2);
      etb.Property(e => e.Name).IsRequired().HasMaxLength(64);
      etb.HasOne(e => e.MenuItem).WithMany(e => e.LocalizedMenuItems).HasForeignKey(e => e.MenuItemId).OnDelete(DeleteBehavior.Cascade);
      etb.HasOne(e => e.Culture).WithMany().HasForeignKey(e => e.CultureId).OnDelete(DeleteBehavior.Cascade);
      etb.ToTable("LocalizedMenuItems");
    });

    modelBuilder.Entity<Form>(etb => {
      etb.HasKey(e => e.Id);
      etb.Property(e => e.Id).ValueGeneratedOnAdd();
      etb.Property(e => e.Name).IsRequired().HasMaxLength(64);
      etb.Property(e => e.Code).IsRequired().HasMaxLength(32);
      etb.Property(e => e.RedirectUrl).HasMaxLength(128);
      etb.HasIndex(e => e.Code).IsUnique();
      etb.ToTable("Forms");
    });

    modelBuilder.Entity<LocalizedForm>(etb => {
      etb.HasKey(e => new { e.FormId, e.CultureId });
      etb.Property(e => e.CultureId).IsRequired().HasMaxLength(2);
      etb.Property(e => e.SubmitButtonTitle).HasMaxLength(64);
      etb.HasOne(e => e.Form).WithMany(e => e.LocalizedForms).HasForeignKey(e => e.FormId).OnDelete(DeleteBehavior.Cascade);
      etb.HasOne(e => e.Culture).WithMany().HasForeignKey(e => e.CultureId).OnDelete(DeleteBehavior.Cascade);
      etb.ToTable("LocalizedForms");
    });

    modelBuilder.Entity<Field>(etb => {
      etb.HasKey(e => e.Id);
      etb.Property(e => e.Id).ValueGeneratedOnAdd();
      etb.Property(e => e.FormId).Metadata.SetAfterSaveBehavior(PropertySaveBehavior.Ignore);
      etb.Property(e => e.Code).IsRequired().HasMaxLength(32);
      etb.Property(e => e.FieldTypeId).IsRequired().HasMaxLength(32);
      etb.Property(e => e.FileExtensions).HasMaxLength(256);
      etb.HasOne(e => e.Form).WithMany(e => e.Fields).HasForeignKey(e => e.FormId).OnDelete(DeleteBehavior.Cascade);
      etb.HasOne(e => e.FieldType).WithMany(e => e.Fields).HasForeignKey(e => e.FieldTypeId).OnDelete(DeleteBehavior.Restrict);
      etb.HasIndex(e => new { e.FormId, e.Code }).IsUnique();
      etb.ToTable("Fields");
    });

    modelBuilder.Entity<LocalizedField>(etb => {
      etb.HasKey(e => new { e.FieldId, e.CultureId });
      etb.Property(e => e.CultureId).IsRequired().HasMaxLength(2);
      etb.Property(e => e.Name).IsRequired().HasMaxLength(64);
      etb.HasOne(e => e.Field).WithMany(e => e.LocalizedFields).HasForeignKey(e => e.FieldId).OnDelete(DeleteBehavior.Cascade);
      etb.HasOne(e => e.Culture).WithMany().HasForeignKey(e => e.CultureId).OnDelete(DeleteBehavior.Cascade);
      etb.ToTable("LocalizedFields");
    });

    modelBuilder.Entity<FieldOption>(etb => {
      etb.HasKey(e => e.Id);
      etb.Property(e => e.Id).ValueGeneratedOnAdd();
      etb.Property(e => e.FieldId).Metadata.SetAfterSaveBehavior(PropertySaveBehavior.Ignore);
      etb.HasOne(e => e.Field).WithMany(e => e.FieldOptions).HasForeignKey(e => e.FieldId).OnDelete(DeleteBehavior.Cascade);
      etb.ToTable("FieldOptions");
    });

    modelBuilder.Entity<LocalizedFieldOption>(etb => {
      etb.HasKey(e => new { e.FieldOptionId, e.CultureId });
      etb.Property(e => e.CultureId).IsRequired().HasMaxLength(2);
      etb.Property(e => e.Value).IsRequired().HasMaxLength(128);
      etb.HasOne(e => e.FieldOption).WithMany(e => e.LocalizedFieldOptions).HasForeignKey(e => e.FieldOptionId).OnDelete(DeleteBehavior.Cascade);
      etb.HasOne(e => e.Culture).WithMany().HasForeignKey(e => e.CultureId).OnDelete(DeleteBehavior.Cascade);
      etb.ToTable("LocalizedFieldOptions");
    });

    modelBuilder.Entity<FormHandler>(etb => {
      etb.HasKey(e => e.Id);
      etb.Property(e => e.Id).ValueGeneratedOnAdd();
      etb.Property(e => e.FormId).Metadata.SetAfterSaveBehavior(PropertySaveBehavior.Ignore);
      etb.Property(e => e.CSharpClassName).IsRequired().HasMaxLength(256);
      etb.HasOne(e => e.Form).WithMany().HasForeignKey(e => e.FormId).OnDelete(DeleteBehavior.Cascade);
      etb.ToTable("FormHandlers");
    });

    modelBuilder.Entity<FieldType>(etb => {
      etb.HasKey(e => e.Id);
      etb.Property(e => e.Id).IsRequired().HasMaxLength(32);
      etb.Property(e => e.Name).IsRequired().HasMaxLength(64);
      etb.Property(e => e.ValidatorCSharpClassName).HasMaxLength(256);

      // The validators are named as strings, as the data layer doesn't know the services (a test checks that they are
      // registered).
      etb.HasData(
        new FieldType { Id = FieldTypes.TextBox, Name = "FieldTypes.TextBox", Position = 1 },
        new FieldType { Id = FieldTypes.TextArea, Name = "FieldTypes.TextArea", Position = 2 },
        new FieldType { Id = FieldTypes.Checkbox, Name = "FieldTypes.Checkbox", Position = 3 },
        new FieldType { Id = FieldTypes.RadioButtonList, Name = "FieldTypes.RadioButtonList", Position = 4 },
        new FieldType { Id = FieldTypes.DropDownList, Name = "FieldTypes.DropDownList", Position = 5 },
        new FieldType { Id = FieldTypes.FileUpload, Name = "FieldTypes.FileUpload", Position = 6 },
        new FieldType {
          Id = FieldTypes.GoogleReCaptcha,
          Name = "FieldTypes.GoogleReCaptcha",
          ValidatorCSharpClassName = "Platformus.Content.Domain.Services.FormSubmissions.GoogleReCaptchaFieldValidator",
          Position = 7
        },
        new FieldType {
          Id = FieldTypes.CloudflareTurnstile,
          Name = "FieldTypes.CloudflareTurnstile",
          ValidatorCSharpClassName = "Platformus.Content.Domain.Services.FormSubmissions.CloudflareTurnstileFieldValidator",
          Position = 8
        }
      );

      etb.ToTable("FieldTypes");
    });

    modelBuilder.Entity<Class>(etb => {
      etb.HasKey(e => e.Id);
      etb.Property(e => e.Id).ValueGeneratedOnAdd();
      etb.Property(e => e.Name).IsRequired().HasMaxLength(64);
      etb.Property(e => e.PluralName).HasMaxLength(64);
      etb.Property(e => e.Code).IsRequired().HasMaxLength(32);
      etb.Property(e => e.Slug).IsRequired().HasMaxLength(64);
      etb.Property(e => e.Icon).HasMaxLength(64);
      etb.Property(e => e.Group).HasMaxLength(64);
      etb.HasIndex(e => e.Code).IsUnique();
      etb.HasIndex(e => e.Slug).IsUnique();
      etb.ToTable("Classes");
    });

    modelBuilder.Entity<Member>(etb => {
      etb.HasKey(e => e.Id);
      etb.Property(e => e.Id).ValueGeneratedOnAdd();
      etb.Property(e => e.ClassId).Metadata.SetAfterSaveBehavior(PropertySaveBehavior.Ignore);
      etb.Property(e => e.Name).IsRequired().HasMaxLength(64);
      etb.Property(e => e.Code).IsRequired().HasMaxLength(32);
      etb.Property(e => e.MemberTypeId).IsRequired().HasMaxLength(32);
      etb.HasOne(e => e.Class).WithMany(e => e.Members).HasForeignKey(e => e.ClassId).OnDelete(DeleteBehavior.Cascade);
      etb.HasIndex(e => new { e.ClassId, e.Code }).IsUnique();
      etb.ToTable("Members");
    });

    modelBuilder.Entity<ClassApiMethod>(etb => {
      etb.HasKey(e => new { e.ClassId, e.Method });
      etb.Property(e => e.Method).IsRequired().HasMaxLength(8);
      etb.Property(e => e.PolicyName).HasMaxLength(64);
      etb.HasOne(e => e.Class).WithMany(e => e.ApiMethods).HasForeignKey(e => e.ClassId).OnDelete(DeleteBehavior.Cascade);
      etb.ToTable("ClassApiMethods");
    });

    modelBuilder.Entity<Permission>().HasData(
      new Permission { Id = 201, Name = "View content", Code = Permissions.ContentView, Position = 10 },
      new Permission { Id = 202, Name = "Manage content", Code = Permissions.ContentManage, Position = 20 },
      new Permission { Id = 203, Name = "View data model", Code = Permissions.DataModelView, Position = 80 },
      new Permission { Id = 204, Name = "Manage data model", Code = Permissions.DataModelManage, Position = 90 }
    );

    modelBuilder.Entity<RolePermission>().HasData(
      // The administrator gets only the manage permissions (they include the view ones).
      new RolePermission { RoleId = Core.Shared.Roles.AdministratorId, PermissionId = 202 },
      new RolePermission { RoleId = Core.Shared.Roles.AdministratorId, PermissionId = 204 }
    );
  }
}
