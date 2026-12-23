// SPDX-FileCopyrightText: Dmitry Sikorsky <dmitry@sikorsky.pro>
// SPDX-License-Identifier: Apache-2.0

using System.Reflection;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Platformus.Content.Api.Authorization;
using Platformus.Content.Api.Controllers;
using Platformus.Content.Api.Dto;
using Platformus.Content.Api.Dto.Validators;
using Platformus.Content.Api.Events;
using Platformus.Content.Api.Files;
using Platformus.Content.Api.Services;
using Platformus.Content.Domain.Services.Extensions;
using Platformus.Content.Shared;
using Platformus.Core.Api.Authorization;
using Platformus.Core.Api.Caching;
using Platformus.Core.Api.Events;
using Platformus.Core.Api.Extensions;
using Platformus.Core.Domain.Services;
using Platformus.Core.Domain.Services.FileStorage;
using HttpMethod = Magicalizer.Api.Dto.Abstractions.HttpMethod;

namespace Platformus.Content.Api;

/// <summary>
/// Content module: the objects of the classes, the menus, the forms, and the data model, with the authorization
/// policies of their DTOs and objects.
/// </summary>
public class ContentModule : PlatformusModule
{
  /// <inheritdoc/>
  public override IEnumerable<Assembly> Assemblies => [
    typeof(Data.Entities.Object).Assembly,
    typeof(Domain.Models.Object).Assembly,
    typeof(Domain.Services.ObjectService).Assembly,
    typeof(Dto.Class).Assembly
  ];

  /// <inheritdoc/>
  public override void ConfigureServices(IServiceCollection services)
  {
    services.AddPlatformusContentDomainServices();
    services.AddHttpContextAccessor();
    services.TryAddEnumerable(ServiceDescriptor.Transient<IAuthorizationHandler, ClassApiMethodAuthorizationHandler>());
    services.TryAddEnumerable(ServiceDescriptor.Transient<IAuthorizationHandler, ClassPermissionAuthorizationHandler>());
    services.TryAddEnumerable(ServiceDescriptor.Transient<IAuthorizationHandler, ContentPermissionAuthorizationHandler>());
    services.AddScoped<IEventDataProvider, ObjectEventDataProvider>();
    services.AddScoped<IPolicyNameChecker, PolicyNameChecker>();
    services.AddScoped<IFormHandlerChecker, FormHandlerChecker>();
    services.AddScoped<DataModelService>();

    // The private files of the objects get their tokens in the responses for the users who can view the files.
    services.AddOptions<JsonOptions>().Configure<IHttpContextAccessor, FileUrlBuilder>((options, httpContextAccessor, fileUrlBuilder) => options.JsonSerializerOptions.Converters.Add(new ObjectFileValuesJsonConverter(httpContextAccessor, fileUrlBuilder)));

    // The content the sites read (e.g. on every page) is cached, see ContentCacheFilter.
    services.Configure<ContentCacheOptions>(options => options.CachedPaths.AddRange([
      "/api/v1/objects", "/api/v1/menus", "/api/v1/menu-items", "/api/v1/forms", "/api/v1/fields", "/api/v1/field-options",
      "/api/v1/classes", "/api/v1/members"
    ]));

    services.AddAuthorization(options => {
      // The objects: the users with the content permissions or the ones of the class (e.g. "Content.NewsArticle.Manage",
      // the drafts are visible to the ones who can manage the objects), or the users that satisfy the policy of the
      // method if it's enabled for the class (anyone if it has no policy).
      options.AddPolicy(ObjectsController.GetPolicyName, p => RequireContent(p).AddRequirements(new ClassPermissionRequirement(isManage: false)));
      options.AddPolicy(ObjectsController.PostPolicyName, p => RequireContent(p).AddRequirements(new ClassPermissionRequirement(isManage: true)));
      options.AddPolicy(ObjectsController.PutPolicyName, p => RequireContent(p).AddRequirements(new ClassPermissionRequirement(isManage: true)));
      options.AddPolicy(ObjectsController.DeletePolicyName, p => RequireContent(p).AddRequirements(new ClassPermissionRequirement(isManage: true)));
      options.ExtendPolicy(ObjectsController.GetPolicyName, p => p.AddRequirements(new ClassApiMethodRequirement(ApiMethods.Get)));
      options.ExtendPolicy(ObjectsController.PostPolicyName, p => p.AddRequirements(new ClassApiMethodRequirement(ApiMethods.Post)));
      options.ExtendPolicy(ObjectsController.PutPolicyName, p => p.AddRequirements(new ClassApiMethodRequirement(ApiMethods.Put)));
      options.ExtendPolicy(ObjectsController.DeletePolicyName, p => p.AddRequirements(new ClassApiMethodRequirement(ApiMethods.Delete)));

      // The objects are got by the URLs by anyone, the user is just authenticated (if possible) to check the access to
      // the class of the found object then, and to see the drafts.
      options.AddPolicy(ObjectsController.GetByUrlPolicyName, p => p.AddAuthenticationSchemes(Core.Shared.AuthenticationSchemes.Platformus).RequireAssertion(_ => true));

      options.AddCrudPolicies<Menu>(Permissions.ContentView, Permissions.ContentManage);
      options.AddCrudPolicies<MenuItem>(Permissions.ContentView, Permissions.ContentManage);

      options.AddCrudPolicies<Form>(Permissions.ContentView, Permissions.ContentManage);
      options.AddCrudPolicies<Field>(Permissions.ContentView, Permissions.ContentManage);
      options.AddCrudPolicies<FieldOption>(Permissions.ContentView, Permissions.ContentManage);
      options.AddCrudPolicies<FormHandler>(Permissions.ContentView, Permissions.ContentManage);
      options.AddRPolicies<FieldType>(Permissions.ContentView, Permissions.ContentManage);

      options.AddCrudPolicies<Class>(Permissions.DataModelView, Permissions.DataModelManage, Permissions.ContentView, Permissions.ContentManage);
      options.AddPermissionPolicy(DataModelController.ExportPolicyName, Permissions.DataModelView, Permissions.DataModelManage);
      options.AddPermissionPolicy(DataModelController.ImportPolicyName, Permissions.DataModelManage);
      options.AddCrudPolicies<Member>(Permissions.DataModelView, Permissions.DataModelManage, Permissions.ContentView, Permissions.ContentManage);
      options.AddCrudPolicies<ClassApiMethod>(Permissions.DataModelView, Permissions.DataModelManage);

      // The users with the content permissions (including the ones of the classes) also get the data model and the
      // cultures the object forms need.
      options.ExtendPolicies(
        [PlatformusPolicies.Of<Class>(HttpMethod.Get), PlatformusPolicies.Of<Member>(HttpMethod.Get), PlatformusPolicies.Of<Core.Api.Dto.Culture>(HttpMethod.Get)],
        p => RequireContent(p).AddRequirements(new ContentPermissionRequirement())
      );

    });
  }

  // The policies of the content permissions authenticate the admin panel users (and the API keys) the Platformus way.
  private static AuthorizationPolicyBuilder RequireContent(AuthorizationPolicyBuilder policy)
  {
    return policy.AddAuthenticationSchemes(Core.Shared.AuthenticationSchemes.Platformus).RequireAuthenticatedUser();
  }
}
