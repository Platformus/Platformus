// SPDX-FileCopyrightText: Dmitry Sikorsky <dmitry@sikorsky.pro>
// SPDX-License-Identifier: Apache-2.0

namespace Platformus.Website;

/// <summary>
/// Options of the site, the "Website" configuration section.
/// </summary>
public class WebsiteOptions
{
  /// <summary>
  /// Name of the configuration section.
  /// </summary>
  public const string SectionName = "Website";

  /// <summary>
  /// Widths of the resized images if <see cref="ImageWidths"/> are empty.
  /// </summary>
  public static readonly IReadOnlyList<int> DefaultImageWidths = [480, 960, 1440, 1920];

  /// <summary>
  /// Whether the URLs of the pages start with the culture (e.g. "/uk/about" for the object with the URL "/about"),
  /// so each page has a URL per culture. Otherwise the URLs are the ones of the objects, and the culture is the current
  /// one (e.g. set by the request localization from the browser language).
  /// </summary>
  public bool UseCultureSegment { get; set; }

  /// <summary>
  /// Path of the template (view) of a class, "{0}" is the class code. "~/Views/{0}.cshtml" by default (e.g.
  /// "~/Views/Post.cshtml" for the posts).
  /// </summary>
  public string TemplatePath { get; set; } = "~/Views/{0}.cshtml";

  /// <summary>
  /// Paths of the templates of the classes by their codes, instead of <see cref="TemplatePath"/> (e.g. "Post":
  /// "~/Views/Blog/Article.cshtml").
  /// </summary>
  public Dictionary<string, string> Templates { get; set; } = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);

  /// <summary>
  /// Codes of the classes whose objects aren't shown as the pages (404), even if they have the URLs.
  /// </summary>
  public List<string> ExcludedClasses { get; set; } = [];

  /// <summary>
  /// Path the forms of the site are submitted to (see <see cref="Forms.FormViewComponent"/>), "/form-submissions" by
  /// default.
  /// </summary>
  public string FormSubmissionsPath { get; set; } = "/form-submissions";

  /// <summary>
  /// Widths (in pixels) of the resized images the browser chooses from for an image without the fixed size (see
  /// <see cref="Images.ImageTagHelper"/>). If it's empty, <see cref="DefaultImageWidths"/> are used (the list is empty
  /// by default, as the configuration adds its values to the ones of the list instead of replacing them).
  /// </summary>
  public List<int> ImageWidths { get; set; } = [];

  /// <summary>
  /// RSS feeds of the site (e.g. of the posts of a blog at "/blog/rss.xml").
  /// </summary>
  public List<Rss.RssFeed> RssFeeds { get; set; } = [];

  /// <summary>
  /// Time a page (or the sitemap, or a feed) is cached for at most if the app uses the output caching
  /// (<c>app.UseOutputCache()</c>). The cache is evicted by the events of the changes anyway, so it's a safety net
  /// (e.g. for the changes made directly in the database or by a service without the events). 10 minutes by default.
  /// </summary>
  public TimeSpan CacheExpiration { get; set; } = TimeSpan.FromMinutes(10);

  /// <summary>
  /// Time zone of the site (an IANA ID, e.g. "Europe/Kyiv"): the moments are in UTC (e.g. the creation of an object
  /// or the values of the date and time members), and the pages show them in it (see <see cref="ToSiteTime"/>). "UTC"
  /// by default.
  /// </summary>
  public string TimeZone { get; set; } = "UTC";

  /// <summary>
  /// Returns a moment (in UTC) in the time zone of the site (see <see cref="TimeZone"/>), e.g. to show it on a page.
  /// </summary>
  /// <param name="moment">Moment in UTC (a stored one has no time zone, it's UTC anyway).</param>
  /// <returns>Time of the site.</returns>
  public DateTime ToSiteTime(DateTime moment)
  {
    return TimeZoneInfo.ConvertTimeFromUtc(DateTime.SpecifyKind(moment, DateTimeKind.Utc), TimeZoneInfo.FindSystemTimeZoneById(this.TimeZone));
  }
}
