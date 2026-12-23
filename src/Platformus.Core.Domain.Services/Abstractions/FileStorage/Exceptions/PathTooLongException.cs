// SPDX-FileCopyrightText: Dmitry Sikorsky <dmitry@sikorsky.pro>
// SPDX-License-Identifier: Apache-2.0

namespace Platformus.Core.Domain.Services.Abstractions.FileStorage;

/// <summary>
/// Thrown when a path exceeds the system limit.
/// </summary>
public class PathTooLongException : FileStorageException
{
  /// <summary>
  /// Creates an exception.
  /// </summary>
  public PathTooLongException() : base() { }

  /// <summary>
  /// Creates an exception with a message.
  /// </summary>
  public PathTooLongException(string message) : base(message) { }

  /// <summary>
  /// Creates an exception with a message and the exception that caused it.
  /// </summary>
  public PathTooLongException(string message, Exception? innerException) : base(message, innerException) { }
}
