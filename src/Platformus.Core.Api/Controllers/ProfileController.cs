// SPDX-FileCopyrightText: Dmitry Sikorsky <dmitry@sikorsky.pro>
// SPDX-License-Identifier: Apache-2.0

using Magicalizer.Api;
using Magicalizer.Domain;
using Magicalizer.Domain.Services.Abstractions;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Platformus.Core.Api.Dto;
using Platformus.Core.Api.Extensions;
using Platformus.Core.Filters;
using Platformus.Core.Shared;

namespace Platformus.Core.Api.Controllers;

/// <summary>
/// Profile of the logged-in user: the personal data, the roles, and the permissions (the ones of the access token).
/// Any logged-in user can use it, no permissions are needed.
/// The credentials (the password and the email) are changed by <see cref="AccountController"/>.
/// </summary>
[Route("api/v1/profile")]
[ApiExplorerSettings]
[Authorize(AuthenticationSchemes = AuthenticationSchemes.Platformus)]
[FluentValidationFilter]
public class ProfileController : ControllerBase
{
  private readonly IService<int, Domain.Models.User, UserFilter> userService;

  /// <summary>
  /// Creates the controller.
  /// </summary>
  public ProfileController(IService<int, Domain.Models.User, UserFilter> userService)
  {
    this.userService = userService;
  }

  /// <summary>
  /// Gets the profile.
  /// </summary>
  /// <returns>200 with the profile, or 404 if the user is deleted.</returns>
  [HttpGet]
  public async Task<ActionResult<Profile>> GetAsync(CancellationToken cancellationToken = default)
  {
    Domain.Models.User? user = await this.userService.GetByIdAsync(this.User.GetUserId(), [new InclusionBuilder<Domain.Models.User>().Add(u => u.Credentials).Build()], cancellationToken);

    if (user == null)
      return this.NotFound();

    return new Profile {
      Name = user.Name,
      Email = user.Credentials?.FirstOrDefault(c => c.CredentialType?.Id == CredentialTypes.EmailAndPassword)?.Identifier,
      Created = user.Created,
      Roles = this.User.FindAll(ClaimTypes.Role).Select(c => c.Value).ToList(),
      Permissions = this.User.FindAll(ClaimTypes.Permission).Select(c => c.Value).ToList()
    };
  }

  /// <summary>
  /// Updates the personal data (the name only, the other values are ignored).
  /// The name in the access token is updated when the token is refreshed.
  /// </summary>
  /// <param name="profile">Profile.</param>
  /// <param name="cancellationToken">Token to cancel the request.</param>
  /// <returns>204, 400 if it's invalid, or 404 if the user is deleted.</returns>
  [HttpPut]
  public async Task<IActionResult> PutAsync([FromBody] Profile? profile, CancellationToken cancellationToken = default)
  {
    if (profile == null)
      return this.Invalid("The profile is required.");

    if (!this.ModelState.IsValid)
      return this.ValidationProblem(this.ModelState);

    Domain.Models.User? user = await this.userService.GetByIdAsync(this.User.GetUserId(), cancellationToken: cancellationToken);

    if (user == null)
      return this.NotFound();

    user.Name = profile.Name;
    await this.userService.EditAsync(user, cancellationToken);
    return this.NoContent();
  }

  // The validation error that isn't about a specific value of the request.
  private ActionResult Invalid(string message)
  {
    this.ModelState.AddModelError(string.Empty, message);
    return this.ValidationProblem(this.ModelState);
  }
}
