// SPDX-FileCopyrightText: Dmitry Sikorsky <dmitry@sikorsky.pro>
// SPDX-License-Identifier: Apache-2.0

using Magicalizer.Api;
using Magicalizer.Domain;
using Magicalizer.Domain.Services.Abstractions;
using Magicalizer.Filters.Abstractions;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Platformus.Core.Api.Authentication;
using Platformus.Core.Api.Dto;
using Platformus.Core.Api.Emails;
using Platformus.Core.Api.Extensions;
using Platformus.Core.Data.Extensions;
using Platformus.Core.Domain.Services.Abstractions;
using Platformus.Core.Domain.Services.Authentication;
using Platformus.Core.Filters;
using Platformus.Core.Shared;

namespace Platformus.Core.Api.Controllers;

/// <summary>
/// Account of the user: the credentials it logs in with (the password and the email).
/// The changes of the logged-in user need the current password, no permissions are needed.
/// The password reset and the email change confirmation are anonymous (marked with
/// <see cref="AllowAnonymousAttribute"/>):
/// the user proves the access to the email by the token from the link sent to it.
/// The personal data is changed by <see cref="ProfileController"/>.
/// </summary>
[Route("api/v1/account")]
[ApiExplorerSettings]
[Authorize(AuthenticationSchemes = AuthenticationSchemes.Platformus)]
[FluentValidationFilter]
public class AccountController : ControllerBase
{
  private readonly DbContext dbContext;
  private readonly IService<int, Domain.Models.User, UserFilter> userService;
  private readonly IService<int, Domain.Models.Credential, CredentialFilter> credentialService;
  private readonly IPasswordHasher passwordHasher;
  private readonly IRefreshTokenService refreshTokenService;
  private readonly IAccessTokenGenerator accessTokenGenerator;
  private readonly IAccountTokenService accountTokenService;
  private readonly AccountEmailSender accountEmailSender;

  /// <summary>
  /// Creates the controller.
  /// </summary>
  public AccountController(
    DbContext dbContext,
    IService<int, Domain.Models.User, UserFilter> userService,
    IService<int, Domain.Models.Credential, CredentialFilter> credentialService,
    IPasswordHasher passwordHasher,
    IRefreshTokenService refreshTokenService,
    IAccessTokenGenerator accessTokenGenerator,
    IAccountTokenService accountTokenService,
    AccountEmailSender accountEmailSender
  )
  {
    this.dbContext = dbContext;
    this.userService = userService;
    this.credentialService = credentialService;
    this.passwordHasher = passwordHasher;
    this.refreshTokenService = refreshTokenService;
    this.accessTokenGenerator = accessTokenGenerator;
    this.accountTokenService = accountTokenService;
    this.accountEmailSender = accountEmailSender;
  }
  /// <summary>
  /// Changes the password. The user is logged out everywhere and notified by email.
  /// </summary>
  /// <param name="passwordChange">Current and new password.</param>
  /// <param name="useCookies">
  /// Whether the new tokens are set to the cookies instead of the response (see <see cref="AccessTokensController"/>).
  /// </param>
  /// <param name="cancellationToken">Token to cancel the request.</param>
  /// <returns>
  /// 200 with the new tokens to stay logged in (204 if they are set to the cookies), or 400 if the request or the
  /// current password is invalid.
  /// </returns>
  [HttpPut("password")]
  public async Task<ActionResult<Dto.AccessToken.Get.AccessToken>> PutPasswordAsync([FromBody] PasswordChange? passwordChange, [FromQuery(Name = "usecookies")] bool useCookies = false, CancellationToken cancellationToken = default)
  {
    if (passwordChange == null)
      return this.Invalid("The password change is required.");

    if (useCookies && !AccessTokenCookies.CanBeUsed(this.Request))
      return this.Invalid("The X-Requested-With header is required to use the cookies.");

    if (!this.ModelState.IsValid)
      return this.ValidationProblem(this.ModelState);

    Domain.Models.Credential? credential = await this.GetCredentialAsync(cancellationToken);

    if (credential == null)
      return this.Invalid("The user doesn't log in with a password.");

    if (!this.passwordHasher.Verify(passwordChange.CurrentPassword!, credential.Secret ?? string.Empty))
    {
      this.ModelState.AddModelError(nameof(PasswordChange.CurrentPassword), "The current password is invalid.");
      return this.ValidationProblem(this.ModelState);
    }

    credential.Secret = this.passwordHasher.Hash(passwordChange.NewPassword!);
    credential.Extra = null;
    await this.SavePasswordAsync(credential, cancellationToken);

    // The password is changed already, so the user is notified even if the request is aborted.
    await this.accountEmailSender.SendPasswordChangedAsync(credential, CancellationToken.None);

    Domain.Models.User user = (await this.userService.GetByIdAsync(
      credential.User!.Id,
      [UserClaims.UserInclusion],
      cancellationToken
    ))!;

    AccessTokenResponse tokens = new AccessTokenResponse {
      AccessToken = this.accessTokenGenerator.Generate(user),
      RefreshToken = await this.refreshTokenService.CreateAsync(user.Id, cancellationToken)
    };

    if (useCookies)
    {
      AccessTokenCookies.Set(this.HttpContext, tokens);
      return this.NoContent();
    }

    return this.Ok(new Dto.AccessToken.Get.AccessToken { Id = tokens.AccessToken, RefreshToken = tokens.RefreshToken });
  }

  /// <summary>
  /// Sends the password reset link to the email, if a user logs in with it.
  /// Anyone can use it, the response doesn't reveal whether the email is registered (the email is sent in the
  /// background, so the response time doesn't reveal it either).
  /// </summary>
  /// <param name="passwordResetRequest">Request with the email.</param>
  /// <param name="cancellationToken">Token to cancel the request.</param>
  /// <returns>204 whether the email is registered or not, or 400 if the request is invalid.</returns>
  [AllowAnonymous]
  [HttpPost("password-reset-requests")]
  public async Task<IActionResult> PostPasswordResetRequestAsync([FromBody] PasswordResetRequest? passwordResetRequest, CancellationToken cancellationToken = default)
  {
    if (passwordResetRequest == null)
      return this.Invalid("The password reset request is required.");

    if (!this.ModelState.IsValid)
      return this.ValidationProblem(this.ModelState);

    Domain.Models.Credential? credential = (await this.credentialService.GetAllAsync(
      new CredentialFilter(
        credentialType: new CredentialTypeFilter(id: new StringFilter(equals: CredentialTypes.EmailAndPassword)),
        identifier: new StringFilter(equals: EmailNormalizer.Normalize(passwordResetRequest.Email!))
      ),
      inclusions: [new InclusionBuilder<Domain.Models.Credential>().Add(c => c.User).Build()],
      cancellationToken: cancellationToken
    )).FirstOrDefault();

    if (credential != null)
      this.accountEmailSender.SendPasswordReset(credential, this.accountTokenService.GeneratePasswordResetToken(credential));

    return this.NoContent();
  }

  /// <summary>
  /// Sets the new password by the token from the link. The user is logged out everywhere and notified by email.
  /// </summary>
  /// <param name="passwordReset">Token and new password.</param>
  /// <param name="cancellationToken">Token to cancel the request.</param>
  /// <returns>204, or 400 if the request is invalid or the token is invalid, expired, or already used.</returns>
  [AllowAnonymous]
  [HttpPost("password-resets")]
  public async Task<IActionResult> PostPasswordResetAsync([FromBody] PasswordReset? passwordReset, CancellationToken cancellationToken = default)
  {
    if (passwordReset == null)
      return this.Invalid("The password reset is required.");

    if (!this.ModelState.IsValid)
      return this.ValidationProblem(this.ModelState);

    Domain.Models.Credential? credential = await this.accountTokenService.ValidatePasswordResetTokenAsync(passwordReset.Token!, cancellationToken);

    if (credential == null)
      return this.Invalid("The link is invalid or expired.");

    credential.Secret = this.passwordHasher.Hash(passwordReset.Password!);
    credential.Extra = null;
    await this.SavePasswordAsync(credential, cancellationToken);

    // The password is changed already, so the user is notified even if the request is aborted.
    await this.accountEmailSender.SendPasswordChangedAsync(credential, CancellationToken.None);
    return this.NoContent();
  }

  /// <summary>
  /// Sends the link to confirm the new email to it. The email is changed once the link is followed (see
  /// <see cref="PostEmailChangeAsync"/>).
  /// Whether the new email is used by another user is checked then, so this request doesn't reveal it.
  /// </summary>
  /// <param name="emailChangeRequest">New email and current password.</param>
  /// <param name="cancellationToken">Token to cancel the request.</param>
  /// <returns>204, or 400 if the request or the password is invalid.</returns>
  [HttpPost("email-change-requests")]
  public async Task<IActionResult> PostEmailChangeRequestAsync([FromBody] EmailChangeRequest? emailChangeRequest, CancellationToken cancellationToken = default)
  {
    if (emailChangeRequest == null)
      return this.Invalid("The email change request is required.");

    if (!this.ModelState.IsValid)
      return this.ValidationProblem(this.ModelState);

    Domain.Models.Credential? credential = await this.GetCredentialAsync(cancellationToken);

    if (credential == null)
      return this.Invalid("The user doesn't log in with a password.");

    if (!this.passwordHasher.Verify(emailChangeRequest.Password!, credential.Secret ?? string.Empty))
    {
      this.ModelState.AddModelError(nameof(EmailChangeRequest.Password), "The password is invalid.");
      return this.ValidationProblem(this.ModelState);
    }

    string email = EmailNormalizer.Normalize(emailChangeRequest.Email!);

    if (email == EmailNormalizer.Normalize(credential.Identifier!))
    {
      this.ModelState.AddModelError(nameof(EmailChangeRequest.Email), "It's the current email.");
      return this.ValidationProblem(this.ModelState);
    }

    await this.accountEmailSender.SendEmailChangeAsync(credential, email, this.accountTokenService.GenerateEmailChangeToken(credential, email), cancellationToken);
    return this.NoContent();
  }

  /// <summary>
  /// Changes the email by the token from the link sent to the new one. The old email is notified.
  /// The user doesn't have to be logged in, as the link may be opened on another device: the token proves that the
  /// change was requested with the password and that the new email belongs to the user.
  /// </summary>
  /// <param name="emailChange">Token.</param>
  /// <param name="cancellationToken">Token to cancel the request.</param>
  /// <returns>
  /// 204, or 400 if the token is invalid, expired, or already used, or the email is already used by another user.
  /// </returns>
  [AllowAnonymous]
  [HttpPost("email-changes")]
  public async Task<IActionResult> PostEmailChangeAsync([FromBody] EmailChange? emailChange, CancellationToken cancellationToken = default)
  {
    if (emailChange == null)
      return this.Invalid("The email change is required.");

    if (!this.ModelState.IsValid)
      return this.ValidationProblem(this.ModelState);

    (Domain.Models.Credential Credential, string Email)? result = await this.accountTokenService.ValidateEmailChangeTokenAsync(emailChange.Token!, cancellationToken);

    if (result == null)
      return this.Invalid("The link is invalid or expired.");

    (Domain.Models.Credential credential, string email) = result.Value;

    // It's checked only now, so the change request doesn't reveal whether an email is registered.
    int count = await this.credentialService.CountAsync(
      new CredentialFilter(
        credentialType: new CredentialTypeFilter(id: new StringFilter(equals: CredentialTypes.EmailAndPassword)),
        identifier: new StringFilter(equals: EmailNormalizer.Normalize(email))
      ),
      cancellationToken
    );

    if (count != 0)
      return this.Invalid("This email is already used by another user.");

    string oldEmail = credential.Identifier!;

    credential.Identifier = email;
    await this.credentialService.EditAsync(credential, cancellationToken);

    // The email is changed already, so the old one is notified even if the request is aborted.
    await this.accountEmailSender.SendEmailChangedAsync(credential, oldEmail, email, CancellationToken.None);
    return this.NoContent();
  }

  // Gets the email and password credential of the logged-in user (with the user), or null if the user doesn't log in
  // with a password.
  private async Task<Domain.Models.Credential?> GetCredentialAsync(CancellationToken cancellationToken)
  {
    return (await this.credentialService.GetAllAsync(
      new CredentialFilter(
        user: new UserFilter(id: new IntegerFilter(equals: this.User.GetUserId())),
        credentialType: new CredentialTypeFilter(id: new StringFilter(equals: CredentialTypes.EmailAndPassword))
      ),
      inclusions: [new InclusionBuilder<Domain.Models.Credential>().Add(c => c.User).Build()],
      cancellationToken: cancellationToken
    )).FirstOrDefault();
  }

  // Saves the new password and logs the user out everywhere (e.g. someone who knew the old password) in one
  // transaction, so the password isn't changed without it.
  private async Task SavePasswordAsync(Domain.Models.Credential credential, CancellationToken cancellationToken)
  {
    await this.dbContext.InTransactionAsync(async () => {
      await this.credentialService.EditAsync(credential, cancellationToken);
      await this.refreshTokenService.RevokeAllAsync(credential.User!.Id, cancellationToken);
    }, cancellationToken);
  }

  // The validation error that isn't about a specific value of the request.
  private ActionResult Invalid(string message)
  {
    this.ModelState.AddModelError(string.Empty, message);
    return this.ValidationProblem(this.ModelState);
  }
}
