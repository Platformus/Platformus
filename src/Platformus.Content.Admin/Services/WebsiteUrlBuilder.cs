// SPDX-FileCopyrightText: Dmitry Sikorsky <dmitry@sikorsky.pro>
// SPDX-License-Identifier: Apache-2.0

using System.Text.Json;
using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.Options;
using Platformus.Content.Admin.ApiClients;
using Platformus.Content.Api.Dto;
using Platformus.Content.Shared;
using Platformus.Core.Shared.Extensions;

namespace Platformus.Content.Admin.Services;

/// <summary>
/// Builds the URLs of the pages of the objects on the website (see <see cref="WebsiteOptions"/>), e.g. for the link to
/// the page of an object. The page of an object is the one of its URL (see <see cref="MemberTypes.Url"/>). The URLs are
/// absolute, as the relative ones are the paths of the admin panel for its components (e.g. "/posts/hello" would lead
/// to "/admin/posts/hello").
/// </summary>
public class WebsiteUrlBuilder
{
  private readonly WebsiteOptions options;
  private readonly NavigationManager navigationManager;

  /// <summary>
  /// Creates the builder.
  /// </summary>
  /// <param name="options">Parameters of the website.</param>
  /// <param name="navigationManager">Navigation manager (for the URL of the application).</param>
  public WebsiteUrlBuilder(IOptions<WebsiteOptions> options, NavigationManager navigationManager)
  {
    this.options = options.Value;
    this.navigationManager = navigationManager;
  }

  /// <summary>
  /// Returns the URL of the page of the object (e.g. "https://www.app.com/uk/about"), with the culture if the URLs
  /// start with it. An absolute URL of the object (e.g. "https://...") is returned as it is.
  /// The URL of the preview has the token (e.g. "https://www.app.com/about?preview=..."), so the website shows the
  /// object even if it isn't published. An object whose URL leads outside the website has no preview.
  /// </summary>
  /// <param name="class">Class of the object, with the members.</param>
  /// <param name="object">Object.</param>
  /// <param name="cultureId">Culture of the page (e.g. the default one).</param>
  /// <param name="previewToken">
  /// Token of the preview (see <see cref="ObjectApiClient.GetPreviewTokenAsync"/>), or <c>null</c>.
  /// </param>
  /// <returns>
  /// URL, or <c>null</c> if the class has no URL member or the URL of the object is empty (or leads outside the website
  /// for a preview).
  /// </returns>
  public string? Build(Class @class, ObjectData @object, string? cultureId, string? previewToken = null)
  {
    Member? urlMember = @class.Members?.FirstOrDefault(m => m.MemberTypeId == MemberTypes.Url);

    if (urlMember == null || !@object.TryGetValue(urlMember.Code!.ToCamelCase(), out JsonElement value) || value.ValueKind != JsonValueKind.String)
      return null;

    string? url = value.GetString();

    if (string.IsNullOrWhiteSpace(url))
      return null;

    if (!url.StartsWith('/') || url.StartsWith("//", StringComparison.Ordinal))
      return previewToken == null ? url : null;

    if (this.options.UseCultureSegment && !string.IsNullOrEmpty(cultureId))
      url = url == "/" ? $"/{cultureId}" : $"/{cultureId}{url}";

    url = this.GetBaseUrl() + url;

    return previewToken == null ? url : $"{url}?preview={Uri.EscapeDataString(previewToken)}";
  }

  // Returns the URL of the website without the trailing slash: the configured one, or the one of the application (e.g.
  // "https://www.app.com") if the website is served by it.
  private string GetBaseUrl()
  {
    if (!string.IsNullOrEmpty(this.options.BaseUrl))
      return this.options.BaseUrl.TrimEnd('/');

    return new Uri(this.navigationManager.BaseUri).GetLeftPart(UriPartial.Authority);
  }
}
