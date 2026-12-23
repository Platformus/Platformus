// SPDX-FileCopyrightText: Dmitry Sikorsky <dmitry@sikorsky.pro>
// SPDX-License-Identifier: Apache-2.0

using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Platformus.Content.Domain.Services.Abstractions.FormSubmissions;
using Platformus.Content.Domain.Services.FormSubmissions;

namespace Platformus.Content.Domain.Services.Extensions;

/// <summary>
/// Registration of the content domain services.
/// </summary>
public static class ServiceCollectionExtensions
{
  /// <summary>
  /// Registers the content domain services that Magicalizer doesn't register automatically: the objects with the
  /// sanitizer of their HTML values (see <see cref="HtmlValueSanitizer"/>), the tokens of their previews (see
  /// <see cref="PreviewTokenService"/>), the form submissions with the standard handlers (see
  /// <see cref="IFormHandler"/>), their options, and the captcha validators (see <see cref="FormOptions"/>). The app can
  /// add its own handlers and validators of the field types.
  /// </summary>
  /// <param name="services">Services to add to.</param>
  public static void AddPlatformusContentDomainServices(this IServiceCollection services)
  {
    services.AddMemoryCache();
    services.AddScoped<ObjectService>();
    services.AddSingleton<HtmlValueSanitizer>();
    services.AddOptions<HtmlValueOptions>().BindConfiguration(HtmlValueOptions.SectionName);
    services.AddScoped<ClassCache>();
    services.AddSingleton<PreviewTokenService>();
    services.AddScoped<FormSubmissionService>();
    services.TryAddEnumerable(ServiceDescriptor.Scoped<IFormHandler, EmailFormHandler>());
    services.TryAddEnumerable(ServiceDescriptor.Scoped<IFormHandler, ObjectFormHandler>());
    services.TryAddEnumerable(ServiceDescriptor.Scoped<IFieldValidator, GoogleReCaptchaFieldValidator>());
    services.TryAddEnumerable(ServiceDescriptor.Scoped<IFieldValidator, CloudflareTurnstileFieldValidator>());
    services.AddOptions<FormOptions>().BindConfiguration(FormOptions.SectionName);
    services.AddHttpClient(CaptchaFieldValidator.HttpClientName, httpClient => httpClient.Timeout = TimeSpan.FromSeconds(10));
  }
}
