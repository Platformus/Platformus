// SPDX-FileCopyrightText: Dmitry Sikorsky <dmitry@sikorsky.pro>
// SPDX-License-Identifier: Apache-2.0

using Platformus.Core.Domain.Services.Abstractions.Events;

namespace Platformus.Core.Api.Events;

/// <summary>
/// Provides the data of the events sent outside the server (e.g. to the webhooks) instead of the default one (e.g. an
/// object as the content API returns it, rather than its DTO). By default, a model event is sent with the DTO of the
/// model, and another event as it is.
/// </summary>
public interface IEventDataProvider
{
  /// <summary>
  /// Returns the data of the event.
  /// </summary>
  /// <param name="event">Event.</param>
  /// <param name="cancellationToken">Token to cancel the operation.</param>
  /// <returns>Data, or <c>null</c> if the provider doesn't handle the event.</returns>
  Task<object?> GetDataAsync(IEvent @event, CancellationToken cancellationToken = default);
}
