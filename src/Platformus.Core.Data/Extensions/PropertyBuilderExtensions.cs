// SPDX-FileCopyrightText: Dmitry Sikorsky <dmitry@sikorsky.pro>
// SPDX-License-Identifier: Apache-2.0

using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Microsoft.EntityFrameworkCore.Storage.ValueConversion;

namespace Platformus.Core.Data.Extensions;

/// <summary>
/// Extensions of the entity property builders.
/// </summary>
public static class PropertyBuilderExtensions
{
  // A local time is converted to UTC when it's saved, and a time is read as UTC, as the database doesn't keep the kind.
  private static readonly ValueConverter<DateTime, DateTime> UtcConverter = new ValueConverter<DateTime, DateTime>(
    v => v.Kind == DateTimeKind.Local ? v.ToUniversalTime() : v,
    v => DateTime.SpecifyKind(v, DateTimeKind.Utc)
  );

  /// <summary>
  /// Marks the time as UTC: it's read with <see cref="DateTimeKind.Utc"/> (e.g. it's serialized with "Z"), and a local
  /// time is converted to UTC when it's saved.
  /// </summary>
  /// <param name="propertyBuilder">Builder of the time property.</param>
  /// <returns>Same builder.</returns>
  public static PropertyBuilder<DateTime> IsUtc(this PropertyBuilder<DateTime> propertyBuilder)
  {
    return propertyBuilder.HasConversion(UtcConverter);
  }

  /// <summary>
  /// Marks the time as UTC: it's read with <see cref="DateTimeKind.Utc"/> (e.g. it's serialized with "Z"), and a local
  /// time is converted to UTC when it's saved.
  /// </summary>
  /// <param name="propertyBuilder">Builder of the time property.</param>
  /// <returns>Same builder.</returns>
  public static PropertyBuilder<DateTime?> IsUtc(this PropertyBuilder<DateTime?> propertyBuilder)
  {
    return propertyBuilder.HasConversion(UtcConverter);
  }
}
