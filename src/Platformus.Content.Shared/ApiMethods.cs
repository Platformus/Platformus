// SPDX-FileCopyrightText: Dmitry Sikorsky <dmitry@sikorsky.pro>
// SPDX-License-Identifier: Apache-2.0

namespace Platformus.Content.Shared;

/// <summary>
/// HTTP methods of the content API that can be enabled for a class.
/// </summary>
public class ApiMethods
{
  /// <summary>
  /// Gets the objects.
  /// </summary>
  public const string Get = "GET";

  /// <summary>
  /// Creates an object.
  /// </summary>
  public const string Post = "POST";

  /// <summary>
  /// Updates an object.
  /// </summary>
  public const string Put = "PUT";

  /// <summary>
  /// Deletes an object.
  /// </summary>
  public const string Delete = "DELETE";

  /// <summary>
  /// All the methods in the display order.
  /// </summary>
  public static readonly string[] All = { Get, Post, Put, Delete };
}
