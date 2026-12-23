// SPDX-FileCopyrightText: Dmitry Sikorsky <dmitry@sikorsky.pro>
// SPDX-License-Identifier: Apache-2.0

namespace Platformus.Core.Domain.Services.Events;

/// <summary>
/// What happened to a model (see <see cref="ModelEvent{TModel}"/>).
/// </summary>
public enum ModelEventAction
{
  /// <summary>
  /// The model is created.
  /// </summary>
  Created,

  /// <summary>
  /// The model is edited.
  /// </summary>
  Edited,

  /// <summary>
  /// The model is deleted.
  /// </summary>
  Deleted
}
