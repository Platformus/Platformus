// SPDX-FileCopyrightText: Dmitry Sikorsky <dmitry@sikorsky.pro>
// SPDX-License-Identifier: Apache-2.0

namespace Platformus.Core.Domain.Services.Abstractions.FileStorage;

/// <summary>
/// Thrown when a directory doesn't exist.
/// </summary>
public class DirectoryNotFoundException : FileStorageException
{
  /// <summary>
  /// Creates an exception.
  /// </summary>
  public DirectoryNotFoundException() : base() { }

  /// <summary>
  /// Creates an exception with a message.
  /// </summary>
  public DirectoryNotFoundException(string message) : base(message) { }

  /// <summary>
  /// Creates an exception with a message and the exception that caused it.
  /// </summary>
  public DirectoryNotFoundException(string message, Exception? innerException) : base(message, innerException) { }
}
