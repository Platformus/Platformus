// SPDX-FileCopyrightText: Dmitry Sikorsky <dmitry@sikorsky.pro>
// SPDX-License-Identifier: Apache-2.0

using Microsoft.Extensions.Options;
using Platformus.Content.Domain.Services.Abstractions.FormSubmissions;

namespace Platformus.Content.Domain.Services.FormSubmissions;

/// <summary>
/// Checks the captcha fields: the value is the token of the frontend, it's verified by the captcha service with the
/// secret key. Google reCAPTCHA and Cloudflare Turnstile have the same verification API. A token is accepted only if
/// it's issued on one of the sites of <see cref="FormOptions.CaptchaHostnames"/>.
/// </summary>
public abstract class CaptchaFieldValidator : IFieldValidator
{
  /// <summary>
  /// Name of the HTTP client of the requests to the captcha services.
  /// </summary>
  public const string HttpClientName = "Captcha";

  private readonly IHttpClientFactory httpClientFactory;
  private readonly IOptions<FormOptions> options;

  /// <summary>
  /// Address of the verification API (e.g. "https://www.google.com/recaptcha/api/siteverify").
  /// </summary>
  protected abstract string VerificationUrl { get; }

  /// <summary>
  /// Secret key of the site, or <c>null</c> if it isn't set.
  /// </summary>
  protected abstract string? SecretKey { get; }

  /// <summary>
  /// Name of the configuration value of the secret key, for the error message (e.g. "Forms:GoogleReCaptchaSecretKey").
  /// </summary>
  protected abstract string SecretKeyConfigurationName { get; }

  /// <summary>
  /// Creates the validator.
  /// </summary>
  protected CaptchaFieldValidator(IHttpClientFactory httpClientFactory, IOptions<FormOptions> options)
  {
    this.httpClientFactory = httpClientFactory;
    this.options = options;
  }

  /// <inheritdoc/>
  /// <exception cref="InvalidOperationException">The secret key or the hostnames aren't set.</exception>
  public async Task<bool> IsValidAsync(string? value, CancellationToken cancellationToken = default)
  {
    if (string.IsNullOrWhiteSpace(this.SecretKey))
      throw new InvalidOperationException($"{this.SecretKeyConfigurationName} must be set to check the captcha fields.");

    List<string> hostnames = this.options.Value.CaptchaHostnames;

    if (hostnames.Count == 0)
      throw new InvalidOperationException($"{FormOptions.SectionName}:{nameof(FormOptions.CaptchaHostnames)} must be set to check the captcha fields.");

    if (string.IsNullOrEmpty(value))
      return false;

    using FormUrlEncodedContent content = new FormUrlEncodedContent(new Dictionary<string, string> {
      ["secret"] = this.SecretKey,
      ["response"] = value
    });

    using HttpResponseMessage response = await this.httpClientFactory.CreateClient(HttpClientName).PostAsync(this.VerificationUrl, content, cancellationToken);

    if (!response.IsSuccessStatusCode)
      return false;

    VerificationResult? result = await response.Content.ReadFromJsonAsync<VerificationResult>(cancellationToken);

    // The hostname of the page the token is issued on is checked too, so a token of another site isn't accepted.
    return result?.Success == true && result.Hostname != null && hostnames.Contains(result.Hostname, StringComparer.OrdinalIgnoreCase);
  }

  // Response of the verification API, only the result and the hostname of the page are used.
  private sealed record VerificationResult(bool Success, string? Hostname);
}
