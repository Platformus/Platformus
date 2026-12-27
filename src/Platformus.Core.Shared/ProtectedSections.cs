// SPDX-FileCopyrightText: Dmitry Sikorsky <dmitry@sikorsky.pro>
// SPDX-License-Identifier: Apache-2.0

namespace Platformus.Core.Shared;

/// <summary>
/// The sections of the configuration that can't be set in the database (so in the admin panel), only by the ones who
/// deploy the application. Otherwise, a user who can only manage the configurations could e.g. sign the access tokens of
/// the administrators with a key of their own, or save the uploaded files to any directory of the server.
/// </summary>
public static class ProtectedSections
{
  /// <summary>
  /// Names of the sections: the key of the tokens, the address the links in the emails lead to (they have the tokens
  /// that reset the passwords), the databases, and the storage of the files.
  /// </summary>
  public static readonly IReadOnlyList<string> Names = ["AccessTokenGenerator", "Account", "ConnectionStrings", "FileStorage"];

  /// <summary>
  /// Checks whether the section, or the one the key is in, is protected.
  /// </summary>
  /// <param name="key">Section or key (e.g. "FileStorage" or "FileStorage:RootPath"), case-insensitive.</param>
  /// <returns><c>true</c> if it can't be set in the database.</returns>
  public static bool Contains(string? key)
  {
    return key != null && Names.Contains(key.Split(':')[0], StringComparer.OrdinalIgnoreCase);
  }
}
