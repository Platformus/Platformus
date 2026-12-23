// SPDX-FileCopyrightText: Dmitry Sikorsky <dmitry@sikorsky.pro>
// SPDX-License-Identifier: Apache-2.0

using AngleSharp.Dom;
using Ganss.Xss;
using Microsoft.Extensions.Options;

namespace Platformus.Content.Domain.Services;

/// <summary>
/// Removes the unsafe parts of the HTML values of the objects when they are saved: the scripts (the script tags, the
/// event attributes like "onerror", the "javascript:" links), the forms (e.g. a fake login form), and the iframes of
/// the hosts that aren't allowed (see <see cref="HtmlValueOptions.IframeHosts"/>). The values can come from anyone
/// (e.g. a form of the site that creates the objects or the API open to the anonymous users), while the admin panel,
/// the website, and the other frontends show them as they are. The formatting of the editor (TinyMCE) is kept: the text
/// styles, the CSS classes, the links, the images, the tables, the anchors, the audio and video files, and the embedded
/// videos.
/// </summary>
public class HtmlValueSanitizer
{
  // The tags of the forms (the controls too, as they are useless without a form).
  private static readonly string[] FormTags = ["form", "input", "button", "select", "option", "optgroup", "textarea", "label", "fieldset", "legend", "datalist", "keygen", "output"];

  // The tags and the attributes of the editor that the sanitizer doesn't allow by default: the embedded videos, the
  // audio and video files, the anchors (the ID of an element), and the CSS classes (e.g. the ones of Bootstrap). The
  // classes only change the look, as the inline styles that are allowed by default.
  private static readonly string[] MediaTags = ["iframe", "video", "audio", "source", "track"];
  private static readonly string[] EditorAttributes = ["id", "class", "allow", "allowfullscreen", "frameborder", "loading", "referrerpolicy", "controls", "poster", "preload", "loop", "muted", "playsinline", "kind", "srclang"];

  private readonly HtmlSanitizer htmlSanitizer = new HtmlSanitizer();
  private readonly HashSet<string> iframeHosts;

  /// <summary>
  /// Creates the sanitizer.
  /// </summary>
  public HtmlValueSanitizer(IOptions<HtmlValueOptions> options)
  {
    List<string> iframeHosts = options.Value.IframeHosts;

    this.iframeHosts = new HashSet<string>(iframeHosts.Count == 0 ? HtmlValueOptions.DefaultIframeHosts : iframeHosts, StringComparer.OrdinalIgnoreCase);
    this.htmlSanitizer.AllowedTags.ExceptWith(FormTags);
    this.htmlSanitizer.AllowedTags.UnionWith(MediaTags);
    this.htmlSanitizer.AllowedAttributes.UnionWith(EditorAttributes);
    this.htmlSanitizer.UriAttributes.Add("poster");
    this.htmlSanitizer.AllowedSchemes.UnionWith(["mailto", "tel"]);
    this.htmlSanitizer.PostProcessNode += (_, e) => {
      if (e.Node is IElement { LocalName: "iframe" } iframe && !this.IsIframeAllowed(iframe.GetAttribute("src")))
        iframe.Remove();
    };
  }

  /// <summary>
  /// Removes the unsafe parts of the HTML.
  /// </summary>
  /// <param name="html">HTML to sanitize.</param>
  /// <returns>Safe HTML (e.g. an empty string if there was only a script).</returns>
  public string Sanitize(string html)
  {
    return this.htmlSanitizer.Sanitize(html);
  }

  // Checks whether the iframe shows a page of an allowed host over HTTPS. The editor writes the addresses of the
  // embedded videos without the scheme (e.g. "//www.youtube.com/embed/..."), they are opened over HTTPS then.
  private bool IsIframeAllowed(string? src)
  {
    if (src?.StartsWith("//", StringComparison.Ordinal) == true)
      src = "https:" + src;

    return Uri.TryCreate(src, UriKind.Absolute, out Uri? uri) && uri.Scheme == Uri.UriSchemeHttps && this.iframeHosts.Contains(uri.Host);
  }
}
