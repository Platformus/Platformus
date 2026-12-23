// SPDX-FileCopyrightText: Dmitry Sikorsky <dmitry@sikorsky.pro>
// SPDX-License-Identifier: Apache-2.0

namespace Platformus.Core.Domain.Services.Abstractions.FileStorage;

/// <summary>
/// Thrown when a file doesn't exist.
/// </summary>
public class FileNotFoundException : FileStorageException
{
  /// <summary>
  /// Creates an exception.
  /// </summary>
  public FileNotFoundException() : base() { }

  /// <summary>
  /// Creates an exception with a message.
  /// </summary>
  public FileNotFoundException(string message) : base(message) { }

  /// <summary>
  /// Creates an exception with a message and the exception that caused it.
  /// </summary>
  public FileNotFoundException(string message, Exception? innerException) : base(message, innerException) { }
}
