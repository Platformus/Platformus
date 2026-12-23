// SPDX-FileCopyrightText: Dmitry Sikorsky <dmitry@sikorsky.pro>
// SPDX-License-Identifier: Apache-2.0

namespace Platformus.Content.Domain.Services;

/// <summary>
/// Parameters of the HTML values of the objects (see <see cref="HtmlValueSanitizer"/>), the "HtmlValues" configuration
/// section.
/// </summary>
public class HtmlValueOptions
{
  /// <summary>
  /// Configuration section name.
  /// </summary>
  public const string SectionName = "HtmlValues";

  /// <summary>
  /// Hosts of the embedded videos if <see cref="IframeHosts"/> are empty: YouTube and Vimeo.
  /// </summary>
  public static readonly IReadOnlyList<string> DefaultIframeHosts = ["www.youtube.com", "www.youtube-nocookie.com", "player.vimeo.com"];

  /// <summary>
  /// Hosts the iframes of the HTML values can show over HTTPS (e.g. "www.youtube.com", the embedded videos), the other
  /// iframes are removed. If it's empty, <see cref="DefaultIframeHosts"/> are used (the list is empty by default, as
  /// the configuration adds its values to the ones of the list instead of replacing them).
  /// </summary>
  public List<string> IframeHosts { get; set; } = [];
}
