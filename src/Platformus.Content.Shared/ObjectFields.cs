// SPDX-FileCopyrightText: Dmitry Sikorsky <dmitry@sikorsky.pro>
// SPDX-License-Identifier: Apache-2.0

namespace Platformus.Content.Shared;

/// <summary>
/// Keys of the object fields that aren't members, in the values, filters, and sort of the objects.
/// The members can't have them as the codes (they are compared ignoring case).
/// </summary>
public static class ObjectFields
{
  /// <summary>
  /// Object ID.
  /// </summary>
  public const string Id = "id";

  /// <summary>
  /// Code of the class of the object (e.g. to show it with the template of its class). It's always returned, as the ID,
  /// and can't be set.
  /// </summary>
  public const string ClassCode = "classCode";

  /// <summary>
  /// Publication status. It's the only field that can be set.
  /// </summary>
  public const string IsPublished = "isPublished";

  /// <summary>
  /// Creation time (UTC), set by the server.
  /// </summary>
  public const string Created = "created";

  /// <summary>
  /// Last change time (UTC), set by the server.
  /// </summary>
  public const string Modified = "modified";

  /// <summary>
  /// All the fields.
  /// </summary>
  public static readonly IReadOnlyList<string> All = [Id, ClassCode, IsPublished, Created, Modified];

  /// <summary>
  /// Checks whether the key is one of the fields, ignoring case.
  /// </summary>
  /// <param name="key">Member code (as is or in camel case) or object key.</param>
  /// <returns><c>true</c> if it's a field.</returns>
  public static bool Contains(string? key)
  {
    return key != null && All.Contains(key, StringComparer.OrdinalIgnoreCase);
  }
}
