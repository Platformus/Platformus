// SPDX-FileCopyrightText: Dmitry Sikorsky <dmitry@sikorsky.pro>
// SPDX-License-Identifier: Apache-2.0

using System.Globalization;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Localization;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

namespace Platformus.Core.Api.Localization;

/// <summary>
/// Fills the standard request localization options (used by <c>app.UseRequestLocalization()</c>) with the cultures of
/// the database: the supported cultures and the default one. It's done when the app starts and when the cultures are
/// changed, so they are managed in the admin panel without restarting the app.
/// </summary>
/// <remarks>
/// The request localization middleware reads the options on every request, so the new lists replace the old ones
/// (rather than being changed) and the requests in progress keep the ones they started with.
/// </remarks>
public class CultureLocalization
{
  private readonly RequestLocalizationOptions options;

  /// <summary>
  /// Creates the service.
  /// </summary>
  public CultureLocalization(IOptions<RequestLocalizationOptions> options)
  {
    this.options = options.Value;
  }

  /// <summary>
  /// Loads the cultures and puts them into the options. The default culture is the first one (e.g. in a culture
  /// switcher), the other ones are sorted by the codes. If there are no cultures yet (e.g. the app isn't installed),
  /// the options are kept.
  /// </summary>
  /// <param name="dbContext">Database context.</param>
  /// <param name="cancellationToken">Token to cancel the operation.</param>
  public async Task UpdateAsync(DbContext dbContext, CancellationToken cancellationToken = default)
  {
    List<Data.Entities.Culture> cultures = await dbContext.Set<Data.Entities.Culture>().AsNoTracking()
      .OrderByDescending(c => c.IsDefault)
      .ThenBy(c => c.Id)
      .ToListAsync(cancellationToken);

    if (cultures.Count == 0)
      return;

    List<CultureInfo> cultureInfos = cultures.Select(c => CultureInfo.GetCultureInfo(c.Id)).ToList();

    this.options.SupportedCultures = cultureInfos;
    this.options.SupportedUICultures = cultureInfos;
    this.options.DefaultRequestCulture = new RequestCulture(cultureInfos[0]);
  }
}
