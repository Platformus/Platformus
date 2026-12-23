// SPDX-FileCopyrightText: Dmitry Sikorsky <dmitry@sikorsky.pro>
// SPDX-License-Identifier: Apache-2.0

namespace Platformus.Core.Shared;

/// <summary>
/// Normalizes the emails used as the identifiers of the credentials.
/// </summary>
public static class EmailNormalizer
{
  /// <summary>
  /// Normalizes the email, so it's stored and compared the same way whatever the user types: without the leading and
  /// trailing spaces and in lower case (the databases compare text differently, e.g. SQLite and PostgreSQL take the
  /// case into account, while SQL Server usually doesn't).
  /// </summary>
  /// <param name="email">Email.</param>
  /// <returns>Normalized email.</returns>
  public static string Normalize(string email)
  {
    return email.Trim().ToLowerInvariant();
  }
}
