// SPDX-FileCopyrightText: Dmitry Sikorsky <dmitry@sikorsky.pro>
// SPDX-License-Identifier: Apache-2.0

namespace Platformus.Core.Admin;

/// <summary>
/// Builder of the admin panel: the modules it consists of (see
/// <see cref="Extensions.ServiceCollectionExtensions.AddPlatformusAdmin"/>).
/// </summary>
public class PlatformusAdminBuilder
{
  private readonly List<PlatformusAdminModule> modules = [];

  /// <summary>
  /// Modules in the order they are added.
  /// </summary>
  internal IReadOnlyList<PlatformusAdminModule> Modules => this.modules;

  /// <summary>
  /// Adds the module. A module that is already added isn't added again.
  /// </summary>
  /// <typeparam name="TModule">Type of the module.</typeparam>
  public PlatformusAdminBuilder AddModule<TModule>() where TModule : PlatformusAdminModule, new()
  {
    if (!this.modules.Any(m => m is TModule))
      this.modules.Add(new TModule());

    return this;
  }
}
