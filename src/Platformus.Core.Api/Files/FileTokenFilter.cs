// SPDX-FileCopyrightText: Dmitry Sikorsky <dmitry@sikorsky.pro>
// SPDX-License-Identifier: Apache-2.0

using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc.Filters;
using Platformus.Core.Api.Authorization;
using HttpMethod = Magicalizer.Api.Dto.Abstractions.HttpMethod;

namespace Platformus.Core.Api.Files;

// Lets the issuer give the tokens of the private files (see FileTokenIssuer) to the users who can view the files: the
// policy of getting the files is checked for the user of the request (the one the policy of the action authenticated).
internal sealed class FileTokenFilter : IAsyncActionFilter
{
  private readonly IAuthorizationService authorizationService;
  private readonly FileTokenIssuer fileTokenIssuer;

  public FileTokenFilter(IAuthorizationService authorizationService, FileTokenIssuer fileTokenIssuer)
  {
    this.authorizationService = authorizationService;
    this.fileTokenIssuer = fileTokenIssuer;
  }

  public async Task OnActionExecutionAsync(ActionExecutingContext context, ActionExecutionDelegate next)
  {
    ClaimsPrincipal user = context.HttpContext.User;

    if (user.Identity?.IsAuthenticated == true)
      this.fileTokenIssuer.CanIssue = (await this.authorizationService.AuthorizeAsync(user, PlatformusPolicies.Of<Dto.File>(HttpMethod.Get))).Succeeded;

    await next();
  }
}
