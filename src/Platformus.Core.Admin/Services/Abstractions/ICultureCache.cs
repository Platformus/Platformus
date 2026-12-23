// SPDX-FileCopyrightText: Dmitry Sikorsky <dmitry@sikorsky.pro>
// SPDX-License-Identifier: Apache-2.0

using Platformus.Core.Api.Dto;

namespace Platformus.Core.Admin.Services.Abstractions;

/// <summary>
/// Caches the cultures, as many pages need them and they rarely change.
/// </summary>
public interface ICultureCache
{
  /// <summary>
  /// Gets all the cultures, loading them on the first call.
  /// </summary>
  /// <returns>Cultures, or <c>null</c> if they can't be loaded.</returns>
  Task<IEnumerable<Culture>> GetCulturesAsync();

  /// <summary>
  /// Forgets the cultures, so they are loaded again on the next call (e.g. after a culture is created, edited or
  /// deleted).
  /// </summary>
  void Clear();
}
