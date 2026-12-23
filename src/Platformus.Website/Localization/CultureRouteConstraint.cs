// SPDX-FileCopyrightText: Dmitry Sikorsky <dmitry@sikorsky.pro>
// SPDX-License-Identifier: Apache-2.0

using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.Options;

namespace Platformus.Website.Localization;

/// <summary>
/// Route constraint that matches the codes of the supported cultures (the ones of the database, see
/// <c>CultureLocalization</c> of Platformus.Core.Api), e.g.
/// <c>[HttpGet(CultureRouteConstraint.RouteSegment + "/cart")]</c> matches "/en/cart" and "/uk/cart".
/// </summary>
public class CultureRouteConstraint : IRouteConstraint
{
  /// <summary>
  /// Name of the constraint in the routes.
  /// </summary>
  public const string Name = "culture";

  /// <summary>
  /// The culture segment of the routes (the route value is "culture").
  /// </summary>
  public const string RouteSegment = "{culture:" + Name + "}";

  private readonly IOptions<RequestLocalizationOptions> options;

  /// <summary>
  /// Creates the constraint.
  /// </summary>
  public CultureRouteConstraint(IOptions<RequestLocalizationOptions> options)
  {
    this.options = options;
  }

  /// <inheritdoc/>
  public bool Match(HttpContext? httpContext, IRouter? route, string routeKey, RouteValueDictionary values, RouteDirection routeDirection)
  {
    return values.TryGetValue(routeKey, out object? value) && value is string code && IsSupported(this.options.Value, code);
  }

  /// <summary>
  /// Checks whether the culture is supported.
  /// </summary>
  /// <param name="options">Request localization options.</param>
  /// <param name="code">Culture code (e.g. "uk").</param>
  public static bool IsSupported(RequestLocalizationOptions options, string code)
  {
    return options.SupportedUICultures?.Any(c => string.Equals(c.TwoLetterISOLanguageName, code, StringComparison.OrdinalIgnoreCase)) == true;
  }

  /// <summary>
  /// Returns the culture from the first segment of the URL (e.g. "uk" of "/uk/cart?page=2"), as it's written there, or
  /// <c>null</c> if the URL has no first segment or it isn't a supported culture.
  /// </summary>
  /// <param name="options">Request localization options.</param>
  /// <param name="url">Path of the site, with or without the query string and the fragment (e.g. "/uk/cart").</param>
  public static string? GetCultureId(RequestLocalizationOptions options, string? url)
  {
    if (string.IsNullOrEmpty(url) || url[0] != '/')
      return null;

    int end = url.IndexOfAny(['/', '?', '#'], 1);
    string segment = end == -1 ? url[1..] : url[1..end];

    return segment.Length != 0 && IsSupported(options, segment) ? segment : null;
  }
}
