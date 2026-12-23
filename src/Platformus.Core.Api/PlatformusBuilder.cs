// SPDX-FileCopyrightText: Dmitry Sikorsky <dmitry@sikorsky.pro>
// SPDX-License-Identifier: Apache-2.0

using Platformus.Core.Domain.Services;

namespace Platformus.Core.Api;

/// <summary>
/// Builder of Platformus: the modules it consists of (see
/// <see cref="Extensions.ServiceCollectionExtensions.AddPlatformus"/>).
/// </summary>
public class PlatformusBuilder
{
  private readonly List<PlatformusModule> modules = [];

  /// <summary>
  /// Modules in the order they are added.
  /// </summary>
  internal IReadOnlyList<PlatformusModule> Modules => this.modules;

  /// <summary>
  /// Adds the module. A module that is already added isn't added again.
  /// </summary>
  /// <typeparam name="TModule">Type of the module.</typeparam>
  public PlatformusBuilder AddModule<TModule>() where TModule : PlatformusModule, new()
  {
    if (!this.modules.Any(m => m is TModule))
      this.modules.Add(new TModule());

    return this;
  }
}
