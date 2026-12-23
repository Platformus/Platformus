// SPDX-FileCopyrightText: Dmitry Sikorsky <dmitry@sikorsky.pro>
// SPDX-License-Identifier: Apache-2.0

using Microsoft.Extensions.Options;

namespace Platformus.Content.Domain.Services.FormSubmissions;

/// <summary>
/// Checks the Google reCAPTCHA fields with <see cref="FormOptions.GoogleReCaptchaSecretKey"/>.
/// </summary>
public class GoogleReCaptchaFieldValidator : CaptchaFieldValidator
{
  private readonly IOptions<FormOptions> options;

  /// <inheritdoc/>
  protected override string VerificationUrl => "https://www.google.com/recaptcha/api/siteverify";

  /// <inheritdoc/>
  protected override string? SecretKey => this.options.Value.GoogleReCaptchaSecretKey;

  /// <inheritdoc/>
  protected override string SecretKeyConfigurationName => $"{FormOptions.SectionName}:{nameof(FormOptions.GoogleReCaptchaSecretKey)}";

  /// <summary>
  /// Creates the validator.
  /// </summary>
  public GoogleReCaptchaFieldValidator(IHttpClientFactory httpClientFactory, IOptions<FormOptions> options) : base(httpClientFactory, options)
  {
    this.options = options;
  }
}
