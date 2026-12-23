// SPDX-FileCopyrightText: Dmitry Sikorsky <dmitry@sikorsky.pro>
// SPDX-License-Identifier: Apache-2.0

using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Platformus.Core.Domain.Services.Abstractions.Events;

namespace Platformus.Core.Domain.Services.Events;

/// <summary>
/// Adds the event handlers (e.g.
/// <c>events.AddHandler&lt;SearchIndexHandler&gt;().AddWebhook("https://example.com/hooks")</c>).
/// The handlers get the events in the order they are added.
/// </summary>
public class EventsBuilder
{
  /// <summary>
  /// Services the handlers are added to (e.g. by the extension methods of other modules).
  /// </summary>
  public IServiceCollection Services { get; }

  /// <summary>
  /// Creates a builder.
  /// </summary>
  /// <param name="services">Services the handlers are added to.</param>
  public EventsBuilder(IServiceCollection services)
  {
    this.Services = services;
  }

  /// <summary>
  /// Adds an event handler. It's created per request, so it can use the scoped services (e.g. the database context).
  /// A handler is added once, so adding it again (e.g. by another module) doesn't make it handle the events twice.
  /// </summary>
  /// <typeparam name="THandler">Handler type.</typeparam>
  /// <returns>Builder.</returns>
  public EventsBuilder AddHandler<THandler>() where THandler : class, IEventHandler
  {
    this.Services.TryAddEnumerable(ServiceDescriptor.Scoped<IEventHandler, THandler>());
    return this;
  }
}
