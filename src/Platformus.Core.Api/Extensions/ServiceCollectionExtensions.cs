// SPDX-FileCopyrightText: Dmitry Sikorsky <dmitry@sikorsky.pro>
// SPDX-License-Identifier: Apache-2.0

using Magicalizer.Extensions;
using Microsoft.Extensions.DependencyInjection;
using Platformus.Core.Domain.Services;

namespace Platformus.Core.Api.Extensions;

/// <summary>
/// Registration of Platformus.
/// </summary>
public static class ServiceCollectionExtensions
{
  /// <summary>
  /// Registers Platformus with its modules, the core one is always added:
  /// <c>services.AddPlatformus(p => p.AddModule&lt;ContentModule&gt;())</c>. The assemblies of the modules are
  /// loaded and their services are registered, then Magicalizer builds the services and the API from the types of the
  /// loaded assemblies, so it's registered after all the modules. The authorization policies of the application are
  /// added after it (by <c>services.AddAuthorization</c>), so they can replace the ones of the modules (a policy with
  /// the same name replaces the existing one).
  /// </summary>
  /// <param name="services">Services to add to.</param>
  /// <param name="configure">Adds the modules.</param>
  public static IServiceCollection AddPlatformus(this IServiceCollection services, Action<PlatformusBuilder> configure)
  {
    PlatformusBuilder builder = new PlatformusBuilder();

    builder.AddModule<CoreModule>();
    configure(builder);

    foreach (PlatformusModule module in builder.Modules)
    {
      // Getting the assemblies by their types loads them.
      _ = module.Assemblies.ToList();
      module.Register(services);
      module.ConfigureServices(services);
    }

    services.AddMagicalizer();
    return services;
  }
}
