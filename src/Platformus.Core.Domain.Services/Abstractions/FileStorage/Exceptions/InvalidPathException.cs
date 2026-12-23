// SPDX-FileCopyrightText: Dmitry Sikorsky <dmitry@sikorsky.pro>
// SPDX-License-Identifier: Apache-2.0

namespace Platformus.Core.Domain.Services.Abstractions.FileStorage;

/// <summary>
/// Thrown when a path or filename is invalid, e.g. it points outside the storage (contains ".." or is absolute) or the
/// filename contains directory separators.
/// </summary>
public class InvalidPathException : FileStorageException
{
  /// <summary>
  /// Creates an exception.
  /// </summary>
  public InvalidPathException() : base() { }

  /// <summary>
  /// Creates an exception with a message.
  /// </summary>
  public InvalidPathException(string message) : base(message) { }

  /// <summary>
  /// Creates an exception with a message and the exception that caused it.
  /// </summary>
  public InvalidPathException(string message, Exception? innerException) : base(message, innerException) { }
}
