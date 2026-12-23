// SPDX-FileCopyrightText: Dmitry Sikorsky <dmitry@sikorsky.pro>
// SPDX-License-Identifier: Apache-2.0

using Microsoft.Extensions.Options;

namespace Platformus.Content.Domain.Services.FormSubmissions;

/// <summary>
/// Checks the Cloudflare Turnstile fields with <see cref="FormOptions.CloudflareTurnstileSecretKey"/>.
/// </summary>
public class CloudflareTurnstileFieldValidator : CaptchaFieldValidator
{
  private readonly IOptions<FormOptions> options;

  /// <inheritdoc/>
  protected override string VerificationUrl => "https://challenges.cloudflare.com/turnstile/v0/siteverify";

  /// <inheritdoc/>
  protected override string? SecretKey => this.options.Value.CloudflareTurnstileSecretKey;

  /// <inheritdoc/>
  protected override string SecretKeyConfigurationName => $"{FormOptions.SectionName}:{nameof(FormOptions.CloudflareTurnstileSecretKey)}";

  /// <summary>
  /// Creates the validator.
  /// </summary>
  public CloudflareTurnstileFieldValidator(IHttpClientFactory httpClientFactory, IOptions<FormOptions> options) : base(httpClientFactory, options)
  {
    this.options = options;
  }
}
