// SPDX-FileCopyrightText: Dmitry Sikorsky <dmitry@sikorsky.pro>
// SPDX-License-Identifier: Apache-2.0

using System.Reflection;
using Magicalizer;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;
using Microsoft.Net.Http.Headers;
using Platformus.Core.Api.Authentication;
using Platformus.Core.Api.Authorization;
using Platformus.Core.Api.Caching;
using Platformus.Core.Api.Controllers;
using Platformus.Core.Api.Dto;
using Platformus.Core.Api.Dto.Validators;
using Platformus.Core.Api.Emails;
using Platformus.Core.Api.Extensions;
using Platformus.Core.Api.Files;
using Platformus.Core.Api.Localization;
using Platformus.Core.Api.Validation;
using Platformus.Core.Domain.Services;
using Platformus.Core.Domain.Services.Abstractions;
using Platformus.Core.Domain.Services.Abstractions.Events;
using Platformus.Core.Domain.Services.Authentication;
using Platformus.Core.Domain.Services.Extensions;
using Platformus.Core.Domain.Services.FileStorage;
using Platformus.Core.Domain.Services.Signing;
using Platformus.Core.Shared;
using HttpMethod = Magicalizer.Api.Dto.Abstractions.HttpMethod;

namespace Platformus.Core.Api;

/// <summary>
/// Core module: the domain services, the file storage, authentication by the Platformus scheme (access tokens and API
/// keys), and the authorization policies of the core DTOs. The files are delivered by Platformus.Files (see
/// <c>AddPlatformusFiles</c>). It's added by
/// <see cref="Extensions.ServiceCollectionExtensions.AddPlatformus"/> itself.
/// </summary>
internal sealed class CoreModule : PlatformusModule
{
  /// <inheritdoc/>
  public override IEnumerable<Assembly> Assemblies => [
    typeof(Data.Entities.User).Assembly,
    typeof(Domain.Models.User).Assembly,
    typeof(PlatformusModule).Assembly,
    typeof(User).Assembly
  ];

  /// <inheritdoc/>
  public override void ConfigureServices(IServiceCollection services)
  {
    services.AddPlatformusCoreDomainServices();
    services.AddScoped<AccountEmailSender>();
    services.AddScoped<IUniquenessChecker, UniquenessChecker>();

    // A list without the limit doesn't return the whole table (e.g. all the files). The application can change it.
    services.Configure<MagicalizerOptions>(options => options.MaxLimit = 1000);

    // The responses of the content API are cached and have the ETags. The modules add their paths.
    services.AddOptions<ContentCacheOptions>().Configure(options => options.CachedPaths.Add("/api/v1/cultures"));
    services.AddOptions<MvcOptions>().Configure<IOptions<FileStorageOptions>>((options, fileStorageOptions) => options.Conventions.Add(new FileSizeLimitConvention(fileStorageOptions.Value.MaxFileSize)));
    services.AddSingleton<ContentCache>();
    services.TryAddEnumerable(ServiceDescriptor.Scoped<IEventHandler, ContentCacheEventHandler>());
    services.Configure<MvcOptions>(options => options.Filters.Add<ContentCacheFilter>());

    // The files get their URLs in the responses, the private ones with the tokens for the users who can view the files.
    services.AddScoped<FileTokenIssuer>();
    services.Configure<MvcOptions>(options => options.Filters.Add<FileTokenFilter>());
    services.AddOptions<JsonOptions>().Configure<IHttpContextAccessor, FileUrlBuilder>((options, httpContextAccessor, fileUrlBuilder) => options.JsonSerializerOptions.Converters.Add(new FileJsonConverter(httpContextAccessor, fileUrlBuilder)));
    services.Configure<MvcOptions>(options => options.SuppressImplicitRequiredAttributeForNonNullableReferenceTypes = true);

    // The request localization (app.UseRequestLocalization()) gets the cultures of the database and the default one,
    // and they are updated when the cultures are changed. The culture segment of the site URLs is added by the site
    // module.
    services.AddSingleton<CultureLocalization>();
    services.AddHostedService<CultureLocalizationInitializer>();
    services.TryAddEnumerable(ServiceDescriptor.Scoped<IEventHandler, CultureLocalizationEventHandler>());

    // The Platformus scheme is not the default one, so the application can have its own default scheme
    // (e.g. the cookies of a website), and the Platformus policies specify the scheme explicitly.
    // The Platformus scheme only forwards to the access token or API key one by the bearer token prefix, so the
    // policies specify one scheme, and an API key isn't validated as a JWT (and vice versa).
    services.AddAuthentication()
      .AddPolicyScheme(AuthenticationSchemes.Platformus, AuthenticationSchemes.Platformus, options => {
        options.ForwardDefaultSelector = context =>
          context.RequestServices.GetRequiredService<IApiKeyService>().IsApiKey(ApiKeyAuthenticationHandler.GetBearerToken(context.Request))
            ? AuthenticationSchemes.PlatformusApiKey
            : AuthenticationSchemes.PlatformusAccessToken;
      })
      .AddJwtBearer(AuthenticationSchemes.PlatformusAccessToken)
      .AddScheme<AuthenticationSchemeOptions, ApiKeyAuthenticationHandler>(AuthenticationSchemes.PlatformusApiKey, null);

    // The access tokens are validated with the same parameters they are generated with.
    services.AddOptions<JwtBearerOptions>(AuthenticationSchemes.PlatformusAccessToken).Configure<IOptions<AccessTokenGeneratorOptions>, Signer>((options, accessTokenGeneratorOptions, signer) => {
      // The claims keep their names from the token (e.g. "sub" isn't renamed to the name identifier URI), so the server
      // reads them by the same names the token is generated with.
      options.MapInboundClaims = false;
      options.TokenValidationParameters = new TokenValidationParameters {
        ValidIssuer = accessTokenGeneratorOptions.Value.Issuer,
        ValidAudience = accessTokenGeneratorOptions.Value.Audience,
        IssuerSigningKey = AccessTokenGenerator.CreateSecurityKey(signer),
        ClockSkew = TimeSpan.FromSeconds(accessTokenGeneratorOptions.Value.ClockSkew)
      };

      // The apps in the browsers (e.g. the admin panel) send the access token in the cookie (see AccessTokenCookies),
      // the other clients in the header.
      options.Events = new JwtBearerEvents {
        OnMessageReceived = context => {
          if (!context.Request.Headers.ContainsKey(HeaderNames.Authorization))
            context.Token = AccessTokenCookies.GetAccessToken(context.Request);

          return Task.CompletedTask;
        }
      };
    });

    // Evaluates the extended policies (see AuthorizationOptionsExtensions.ExtendPolicy).
    services.AddHttpContextAccessor();
    services.TryAddEnumerable(ServiceDescriptor.Transient<IAuthorizationHandler, AnyOfPoliciesAuthorizationHandler>());
    services.AddAuthorization(options => {
      options.AddRPolicies<Dto.File>(Permissions.FilesView, Permissions.FilesManage);
      options.AddPermissionPolicy(PlatformusPolicies.Of<Dto.File>(HttpMethod.Put), Permissions.FilesManage);
      options.AddPermissionPolicy(PlatformusPolicies.Of<Dto.File>(HttpMethod.Delete), Permissions.FilesManage);
      options.AddPermissionPolicy(FilesController.PostPolicyName, Permissions.FilesManage);

      options.AddCrudPolicies<User>(Permissions.AccessView, Permissions.AccessManage);
      options.AddRPolicies<Credential>(Permissions.AccessView, Permissions.AccessManage);
      options.AddPermissionPolicy(PlatformusPolicies.Of<Credential>(HttpMethod.Post), Permissions.AccessManage);
      options.AddPermissionPolicy(PlatformusPolicies.Of<Credential>(HttpMethod.Put), Permissions.AccessManage);
      options.AddPermissionPolicy(PlatformusPolicies.Of<Credential>(HttpMethod.Delete), Permissions.AccessManage);
      options.AddRPolicies<CredentialType>(Permissions.AccessView, Permissions.AccessManage);
      options.AddCrudPolicies<Role>(Permissions.AccessView, Permissions.AccessManage);
      options.AddCrudPolicies<UserRole>(Permissions.AccessView, Permissions.AccessManage);
      options.AddRPolicies<Permission>(Permissions.AccessView, Permissions.AccessManage);
      options.AddCrudPolicies<RolePermission>(Permissions.AccessView, Permissions.AccessManage);

      options.AddCrudPolicies<Culture>(Permissions.ConfigurationView, Permissions.ConfigurationManage);
      options.AddCrudPolicies<Configuration>(Permissions.ConfigurationView, Permissions.ConfigurationManage);
      options.AddCrudPolicies<Variable>(Permissions.ConfigurationView, Permissions.ConfigurationManage);
    });
  }
}
