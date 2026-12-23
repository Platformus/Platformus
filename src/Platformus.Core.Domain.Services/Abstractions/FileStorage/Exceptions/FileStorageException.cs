// SPDX-FileCopyrightText: Dmitry Sikorsky <dmitry@sikorsky.pro>
// SPDX-License-Identifier: Apache-2.0

namespace Platformus.Core.Domain.Services.Abstractions.FileStorage;

/// <summary>
/// Base exception of the file storage. The message is the full path of the file or directory.
/// </summary>
public class FileStorageException : Exception
{
  /// <summary>
  /// Creates an exception.
  /// </summary>
  public FileStorageException() : base() { }

  /// <summary>
  /// Creates an exception with a message.
  /// </summary>
  public FileStorageException(string message) : base(message) { }

  /// <summary>
  /// Creates an exception with a message and the exception that caused it.
  /// </summary>
  public FileStorageException(string message, Exception? innerException) : base(message, innerException) { }
}
