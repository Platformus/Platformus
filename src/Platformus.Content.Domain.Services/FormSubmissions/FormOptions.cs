// SPDX-FileCopyrightText: Dmitry Sikorsky <dmitry@sikorsky.pro>
// SPDX-License-Identifier: Apache-2.0

using Platformus.Content.Shared;

namespace Platformus.Content.Domain.Services.FormSubmissions;

/// <summary>
/// Parameters of the forms of the site, the "Forms" configuration section: the uploaded files and the captchas. A
/// secret key is required by the forms with the captcha fields of its type, a site key by the sites that show them.
/// Keep the secret keys out of the source code (e.g. in user secrets or environment variables).
/// </summary>
public class FormOptions
{
  /// <summary>
  /// Configuration section name.
  /// </summary>
  public const string SectionName = "Forms";

  /// <summary>
  /// Extensions of the uploaded files if <see cref="FileExtensions"/> are empty: the documents and the images.
  /// </summary>
  public static readonly IReadOnlyList<string> DefaultFileExtensions = ["pdf", "doc", "docx", "xls", "xlsx", "odt", "ods", "rtf", "txt", "jpg", "jpeg", "png", "webp"];

  /// <summary>
  /// Extensions of the files the file upload fields accept if a field doesn't set its own ones (e.g. "pdf"), as the
  /// files are sent to the staff (e.g. attached to the emails). If it's empty, <see cref="DefaultFileExtensions"/> are
  /// used (the list is empty by default, as the configuration adds its values to the ones of the list instead of
  /// replacing them).
  /// </summary>
  public List<string> FileExtensions { get; set; } = [];

  /// <summary>
  /// Maximum size of an uploaded file in bytes, 10 MB by default (the mail servers often don't accept the larger
  /// attachments). It can't be larger than the one of the file storage (<c>Files:MaxFileSize</c>).
  /// </summary>
  public long MaxFileSize { get; set; } = 10 * 1024 * 1024;

  /// <summary>
  /// Secret key of Google reCAPTCHA, the pair of the site key the frontend shows it with.
  /// </summary>
  public string? GoogleReCaptchaSecretKey { get; set; }

  /// <summary>
  /// Secret key of Cloudflare Turnstile, the pair of the site key the frontend shows it with.
  /// </summary>
  public string? CloudflareTurnstileSecretKey { get; set; }

  /// <summary>
  /// Hostnames of the sites the captchas are solved on (e.g. "www.example.com"), required by the forms with the
  /// captcha fields. The verification service returns the hostname of the page a token is issued on, and a token of
  /// another one isn't accepted (e.g. solved on a page of another site with the same site key, if the service doesn't
  /// restrict its domains). They are the hostnames of the frontend, not of the API, if the frontend is a separate app,
  /// and the ones the test keys return during the development (e.g. "example.com" of Cloudflare Turnstile).
  /// </summary>
  public List<string> CaptchaHostnames { get; set; } = [];

  /// <summary>
  /// Site key of Google reCAPTCHA, the sites show the captcha with it (it's public).
  /// </summary>
  public string? GoogleReCaptchaSiteKey { get; set; }

  /// <summary>
  /// Site key of Cloudflare Turnstile, the sites show the captcha with it (it's public).
  /// </summary>
  public string? CloudflareTurnstileSiteKey { get; set; }

  /// <summary>
  /// Returns the extensions of the files a field accepts: its own ones, or the ones of the configuration.
  /// </summary>
  /// <param name="fieldFileExtensions">Extensions of the field separated by commas (e.g. "pdf, docx").</param>
  /// <returns>Extensions without the dots.</returns>
  public IReadOnlyList<string> GetFileExtensions(string? fieldFileExtensions)
  {
    string[] extensions = MemberTypeParameters.ParseExtensions(fieldFileExtensions);

    if (extensions.Length != 0)
      return extensions;

    return this.FileExtensions.Count == 0 ? DefaultFileExtensions : this.FileExtensions;
  }
}
