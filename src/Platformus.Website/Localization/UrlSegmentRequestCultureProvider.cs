// SPDX-FileCopyrightText: Dmitry Sikorsky <dmitry@sikorsky.pro>
// SPDX-License-Identifier: Apache-2.0

using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Localization;

namespace Platformus.Website.Localization;

/// <summary>
/// Request culture provider that takes the culture from the first segment of the URL (e.g. "uk" of "/uk/cart") if
/// it's a supported culture. It's put before the standard providers, so a URL without the culture (e.g. the root) gets
/// the culture of the browser or the default one.
/// </summary>
public class UrlSegmentRequestCultureProvider : RequestCultureProvider
{
  /// <inheritdoc/>
  public override Task<ProviderCultureResult?> DetermineProviderCultureResult(HttpContext httpContext)
  {
    string? cultureId = this.Options == null ? null : CultureRouteConstraint.GetCultureId(this.Options, httpContext.Request.Path.Value);

    return Task.FromResult(cultureId == null ? null : new ProviderCultureResult(cultureId));
  }
}
