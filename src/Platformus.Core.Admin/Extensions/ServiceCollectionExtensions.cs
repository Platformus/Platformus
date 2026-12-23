// SPDX-FileCopyrightText: Dmitry Sikorsky <dmitry@sikorsky.pro>
// SPDX-License-Identifier: Apache-2.0

using System.Globalization;
using Microsoft.Extensions.DependencyInjection;

namespace Platformus.Core.Admin.Extensions;

/// <summary>
/// Registration of the admin panel.
/// </summary>
public static class ServiceCollectionExtensions
{
  // The cultures the admin panel is translated to, the first one is used for the other ones.
  private static readonly IEnumerable<CultureInfo> SupportedCultures = [new CultureInfo("en"), new CultureInfo("uk")];

  /// <summary>
  /// Registers the admin panel: the core module (it's always added) and the modules added by
  /// <paramref name="configure"/> (e.g. <c>p => p.AddModule&lt;ContentAdminModule&gt;()</c>). The language of the
  /// browser is used if the admin panel is translated to it, otherwise the first supported one.
  /// </summary>
  /// <param name="services">Services to add to.</param>
  /// <param name="configure">Adds the modules.</param>
  public static IServiceCollection AddPlatformusAdmin(this IServiceCollection services, Action<PlatformusAdminBuilder> configure)
  {
    PlatformusAdminBuilder builder = new PlatformusAdminBuilder();

    builder.AddModule<CoreAdminModule>();
    configure(builder);

    foreach (PlatformusAdminModule module in builder.Modules)
    {
      module.Register(services);
      module.ConfigureServices(services);

      // The router, the navigation menu, and the home page get the modules from the services.
      services.AddSingleton(module);
    }

    SetDefaultCulture();
    return services;
  }

  // The browsers report the language with or without the region (e.g. "uk-UA" or "uk"), so only the language is compared.
  private static void SetDefaultCulture()
  {
    string language = CultureInfo.CurrentCulture.TwoLetterISOLanguageName;
    CultureInfo culture = SupportedCultures.FirstOrDefault(c => c.TwoLetterISOLanguageName == language) ?? SupportedCultures.First();

    CultureInfo.DefaultThreadCurrentCulture = culture;
    CultureInfo.DefaultThreadCurrentUICulture = culture;
  }
}
