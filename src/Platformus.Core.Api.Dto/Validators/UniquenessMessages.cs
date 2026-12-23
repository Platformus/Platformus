// SPDX-FileCopyrightText: Dmitry Sikorsky <dmitry@sikorsky.pro>
// SPDX-License-Identifier: Apache-2.0

namespace Platformus.Core.Api.Dto.Validators;

/// <summary>
/// Messages of the uniqueness rules (see <see cref="IUniquenessChecker"/>).
/// </summary>
public static class UniquenessMessages
{
  /// <summary>
  /// The code is used by another item.
  /// </summary>
  public const string Code = "The code is already used.";

  /// <summary>
  /// The slug is used by another item.
  /// </summary>
  public const string Slug = "The slug is already used.";

  /// <summary>
  /// The identifier (e.g. an email) is used by another credential of the same type.
  /// </summary>
  public const string Identifier = "The identifier is already used.";

  /// <summary>
  /// The ID (e.g. of a culture) is used by another item.
  /// </summary>
  public const string Id = "The ID is already used.";
}
