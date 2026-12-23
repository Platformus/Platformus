// SPDX-FileCopyrightText: Dmitry Sikorsky <dmitry@sikorsky.pro>
// SPDX-License-Identifier: Apache-2.0

using System.Reflection;
using Microsoft.Extensions.DependencyInjection;
using Platformus.Core.Admin.HomePageWidgets;

namespace Platformus.Core.Admin;

/// <summary>
/// Module of the admin panel of Platformus (e.g. the content one) or of an application (e.g. the shop of a site): its
/// pages, its items of the navigation menu, its widgets of the home page, and its services. The modules are added by
/// <c>services.AddPlatformusAdmin(p => p.AddModule&lt;ContentAdminModule&gt;())</c>, a module is created by Platformus
/// and has no state.
/// </summary>
public abstract class PlatformusAdminModule
{
  /// <summary>
  /// Assemblies with the pages of the module, they are found by the router. The assembly of the module by default.
  /// </summary>
  public virtual IEnumerable<Assembly> Assemblies => [this.GetType().Assembly];

  /// <summary>
  /// Widgets of the home page (e.g. the latest orders).
  /// </summary>
  public virtual IEnumerable<HomePageWidget> HomePageWidgets => [];

  /// <summary>
  /// Registers the services of the module.
  /// </summary>
  /// <param name="services">Services to add to.</param>
  public virtual void ConfigureServices(IServiceCollection services)
  {
  }

  /// <summary>
  /// Returns the elements of the navigation menu of the module (the items and the separators).
  /// It's called again when <see cref="Services.NavNotifier"/> reports a change.
  /// </summary>
  /// <param name="services">Services of the admin panel (e.g. the API clients and the localizers).</param>
  /// <returns>Elements. The menu shows only the items the user has the permissions for.</returns>
  public virtual Task<IEnumerable<NavElement>> GetNavAsync(IServiceProvider services)
  {
    return Task.FromResult<IEnumerable<NavElement>>([]);
  }

  /// <summary>
  /// Registers what the base class of a kind of modules adds (e.g. the member types of the content modules). It's
  /// called before <see cref="ConfigureServices"/>, so a derived module doesn't have to call the base one.
  /// </summary>
  /// <param name="services">Services to add to.</param>
  protected internal virtual void Register(IServiceCollection services)
  {
  }
}
