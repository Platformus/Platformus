// SPDX-FileCopyrightText: Dmitry Sikorsky <dmitry@sikorsky.pro>
// SPDX-License-Identifier: Apache-2.0

namespace Platformus.Core.Domain.Services.Abstractions.FileStorage;

/// <summary>
/// Thrown when access to a file or directory is denied.
/// </summary>
public class AccessDeniedException : FileStorageException
{
  /// <summary>
  /// Creates an exception.
  /// </summary>
  public AccessDeniedException() : base() { }

  /// <summary>
  /// Creates an exception with a message.
  /// </summary>
  public AccessDeniedException(string message) : base(message) { }

  /// <summary>
  /// Creates an exception with a message and the exception that caused it.
  /// </summary>
  public AccessDeniedException(string message, Exception? innerException) : base(message, innerException) { }
}
