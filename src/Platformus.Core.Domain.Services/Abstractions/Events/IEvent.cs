// SPDX-FileCopyrightText: Dmitry Sikorsky <dmitry@sikorsky.pro>
// SPDX-License-Identifier: Apache-2.0

namespace Platformus.Core.Domain.Services.Abstractions.Events;

/// <summary>
/// Event the modules publish (e.g. a created object). It's handled by all the event handlers (see
/// <see cref="IEventHandler"/>).
/// Each module decides itself which events it publishes and what they contain.
/// </summary>
public interface IEvent
{
  /// <summary>
  /// Event name (e.g. "Object.Created"), it identifies the event outside the server (e.g. in the webhooks).
  /// </summary>
  string Name { get; }

  /// <summary>
  /// Whether the event changes the content (e.g. an edited object), so the caches of the content are cleared (e.g. the
  /// pages of the sites). The ones that don't change it (e.g. a submitted form) keep the caches. <c>true</c> by
  /// default.
  /// </summary>
  bool AffectsContent => true;
}
