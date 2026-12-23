// SPDX-FileCopyrightText: Dmitry Sikorsky <dmitry@sikorsky.pro>
// SPDX-License-Identifier: Apache-2.0

namespace Platformus.Content.Api.Dto;

/// <summary>
/// What the import does with a class or a member.
/// </summary>
public static class DataModelImportActions
{
  /// <summary>
  /// It doesn't exist, so it's created.
  /// </summary>
  public const string Create = "create";

  /// <summary>
  /// It exists and is the same, so it's skipped.
  /// </summary>
  public const string Skip = "skip";

  /// <summary>
  /// It exists but differs (e.g. another member type), it's skipped anyway: the existing data model isn't changed.
  /// </summary>
  public const string SkipDifferent = "skipDifferent";
}
