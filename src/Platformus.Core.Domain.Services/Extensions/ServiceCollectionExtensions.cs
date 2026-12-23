// SPDX-FileCopyrightText: Dmitry Sikorsky <dmitry@sikorsky.pro>
// SPDX-License-Identifier: Apache-2.0

using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Platformus.Core.Domain.Services.Abstractions;
using Platformus.Core.Domain.Services.Abstractions.Events;
using Platformus.Core.Domain.Services.Abstractions.FileStorage;
using Platformus.Core.Domain.Services.Abstractions.Webhooks;
using Platformus.Core.Domain.Services.Authentication;
using Platformus.Core.Domain.Services.Email;
using Platformus.Core.Domain.Services.Events;
using Platformus.Core.Domain.Services.FileStorage;
using Platformus.Core.Domain.Services.Signing;
using Platformus.Core.Domain.Services.Webhooks;

namespace Platformus.Core.Domain.Services.Extensions;

/// <summary>
/// Registration of the core domain services.
/// </summary>
public static class ServiceCollectionExtensions
{
  /// <summary>
  /// Registers the core domain services (authentication, email, webhooks, etc.) and their options. The files are stored
  /// in the file system (see <see cref="FileStorage.FileSystem.FileStorage"/>) unless another storage is registered
  /// (e.g. <c>AddPlatformusS3FileStorage</c> replaces it).
  /// </summary>
  /// <param name="services">Services to add to.</param>
  public static void AddPlatformusCoreDomainServices(this IServiceCollection services)
  {
    // The services take the current time from it, so the app or the tests can replace it.
    services.TryAddSingleton(TimeProvider.System);
    // The SMTP options are validated when an email is sent (see SmtpEmailSender), not when the configuration is
    // reloaded, as they are needed only then (and they are incomplete while they are set up in the admin panel).
    services.AddOptions<SmtpOptions>().BindConfiguration(SmtpOptions.SectionName);
    services.AddPlatformusFileStorage();

    // The app doesn't start with a short server key (e.g. the placeholder of the sample configuration), as the tokens
    // can't be signed with it securely.
    services.AddOptions<AccessTokenGeneratorOptions>().BindConfiguration(AccessTokenGeneratorOptions.SectionName)
      .Validate(options => options.IsServerKeyValid(), $"{AccessTokenGeneratorOptions.SectionName}:ServerKey must be at least {AccessTokenGeneratorOptions.ServerKeyMinimumLength} bytes long and secret (e.g. generate it with \"openssl rand -base64 48\" and keep it in the user secrets or an environment variable).")
      .ValidateOnStart();

    services.AddOptions<RefreshTokenOptions>().BindConfiguration(RefreshTokenOptions.SectionName);
    services.AddOptions<AccountOptions>().BindConfiguration(AccountOptions.SectionName)
      .Validate(options => Uri.IsWellFormedUriString(options.Url, UriKind.Absolute), $"{AccountOptions.SectionName}:Url must be the absolute URL of the admin panel (e.g. \"https://example.com/admin\"), as the links in the emails lead to it.")
      .ValidateOnStart();
    services.AddScoped<IEmailSender, SmtpEmailSender>();
    services.AddScoped<IAccessTokenService, EmailAndPasswordAccessTokenService>();
    services.AddScoped<IAccessTokenService, RefreshTokenAccessTokenService>();
    services.AddScoped<IAccessTokenGenerator, AccessTokenGenerator>();
    services.AddScoped<IRefreshTokenGenerator, RefreshTokenGenerator>();
    services.AddScoped<IRefreshTokenService, RefreshTokenService>();
    services.AddScoped<IPasswordHasher, PasswordHasher>();
    services.AddScoped<IApiKeyService, ApiKeyService>();
    services.AddScoped<IAccountTokenService, AccountTokenService>();

    // The modules publish the events even if there are no handlers (see AddPlatformusEvents).
    services.AddScoped<IEventPublisher, EventPublisher>();
    services.AddSingleton<WebhookQueue>();
    services.AddSingleton<IWebhookSender, WebhookSender>();
    services.AddOptions<WebhookOptions>().BindConfiguration(WebhookOptions.SectionName);
    services.AddHostedService<WebhookDeliveryService>();
    services.AddHttpClient(WebhookDeliveryService.HttpClientName, httpClient => httpClient.Timeout = TimeSpan.FromSeconds(10));

    // The cleanup is a singleton too, so it can be run on demand (e.g. by the tests).
    services.AddSingleton<FileCleanupService>();
    services.AddHostedService(serviceProvider => serviceProvider.GetRequiredService<FileCleanupService>());
  }

  /// <summary>
  /// Registers the file storage: its options (validated on start), the storage in the file system (if another one isn't
  /// registered, e.g. <c>AddPlatformusS3FileStorage</c> replaces it), the signer of the data with the server key (see
  /// <see cref="Signer"/>), the service of the tokens of the private files (see <see cref="FileTokenService"/>), and
  /// the signer of the URLs of the processed images (see <see cref="ImageUrlSigner"/>). Both the core services and the
  /// file delivery (that can be a separate application) call it.
  /// </summary>
  /// <param name="services">Services to add to.</param>
  public static IServiceCollection AddPlatformusFileStorage(this IServiceCollection services)
  {
    services.AddOptions<FileStorageOptions>().BindConfiguration(FileStorageOptions.SectionName)
      .Validate(options => options.IsBaseUrlValid(), $"{FileStorageOptions.SectionName}:BaseUrl must be the absolute URL the files are delivered at (e.g. \"https://example.com/files\"), as the API returns the absolute URLs of the files.")
      .Validate(options => options.IsTokenLifetimeValid(), $"{FileStorageOptions.SectionName}:TokenLifetime must be positive and not longer than {FileStorageOptions.MaximumTokenLifetime.TotalDays} days.")
      .Validate(options => options.TemporaryFileLifetime > TimeSpan.Zero, $"{FileStorageOptions.SectionName}:TemporaryFileLifetime must be positive.")
      .ValidateOnStart();
    // The signer takes the current time from it (the file delivery can be a separate application).
    services.TryAddSingleton(TimeProvider.System);
    services.TryAddScoped<IFileStorage, FileStorage.FileSystem.FileStorage>();
    services.TryAddSingleton<Signer>();
    services.TryAddSingleton<FileTokenService>();
    services.TryAddSingleton<ImageUrlSigner>();
    services.TryAddSingleton<FileUrlBuilder>();
    return services;
  }

  /// <summary>
  /// Adds the event handlers (e.g. <c>services.AddPlatformusEvents(events => events.AddHandler&lt;SearchIndexHandler&gt;().AddWebhook("https://example.com/hooks"))</c>).
  /// It can be called several times, the handlers are added to the ones added before.
  /// </summary>
  /// <param name="services">Services to add to.</param>
  /// <param name="configure">Adds the handlers.</param>
  public static IServiceCollection AddPlatformusEvents(this IServiceCollection services, Action<EventsBuilder> configure)
  {
    configure(new EventsBuilder(services));
    return services;
  }
}
