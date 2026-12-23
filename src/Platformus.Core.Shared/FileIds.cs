// SPDX-FileCopyrightText: Dmitry Sikorsky <dmitry@sikorsky.pro>
// SPDX-License-Identifier: Apache-2.0

using System.Security.Cryptography;

namespace Platformus.Core.Shared;

/// <summary>
/// IDs of the files and folders: random codes of lowercase letters and digits (e.g. "k3f9x2qa"). They are the first
/// segment of the URLs of the files (e.g. "/files/k3f9x2qa/red-sneakers.jpg"), and they are random, so the files can't
/// be found by trying the IDs one by one (there are about 2.8 trillion of them).
/// </summary>
public static class FileIds
{
  /// <summary>
  /// Length of an ID.
  /// </summary>
  public const int Length = 8;

  private const string Characters = "abcdefghijklmnopqrstuvwxyz0123456789";

  /// <summary>
  /// Creates a random ID.
  /// </summary>
  /// <returns>ID (e.g. "k3f9x2qa").</returns>
  public static string Create()
  {
    return RandomNumberGenerator.GetString(Characters, Length);
  }

  /// <summary>
  /// Checks whether the text can be an ID (e.g. a segment of a URL), so the database isn't asked for the other ones.
  /// </summary>
  /// <param name="text">Text.</param>
  /// <returns><c>true</c> if it has the length and the characters of an ID.</returns>
  public static bool IsValid(string? text)
  {
    return text?.Length == Length && text.All(c => c is >= 'a' and <= 'z' or >= '0' and <= '9');
  }
}
