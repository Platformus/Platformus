// SPDX-FileCopyrightText: Dmitry Sikorsky <dmitry@sikorsky.pro>
// SPDX-License-Identifier: Apache-2.0

namespace Platformus.Core.Admin.ApiClients;

/// <summary>
/// Result of a request that creates or updates an item.
/// If it fails, the errors are shown by the API error handler, so a page only needs to stay where it is.
/// </summary>
/// <typeparam name="T">Value type.</typeparam>
public class ApiResult<T>
{
  /// <summary>
  /// Whether the request succeeded.
  /// </summary>
  public bool IsSucceeded { get; }

  /// <summary>
  /// Value returned by the API, if any.
  /// </summary>
  public T? Value { get; }

  private ApiResult(bool isSucceeded, T? value)
  {
    this.IsSucceeded = isSucceeded;
    this.Value = value;
  }

  /// <summary>
  /// Creates a successful result.
  /// </summary>
  /// <param name="value">Value returned by the API.</param>
  /// <returns>Result.</returns>
  public static ApiResult<T> Succeeded(T? value) => new(true, value);

  /// <summary>
  /// Creates a failed result.
  /// </summary>
  /// <returns>Result.</returns>
  public static ApiResult<T> Failed() => new(false, default);
}
