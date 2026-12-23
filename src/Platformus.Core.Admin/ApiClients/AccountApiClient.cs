// SPDX-FileCopyrightText: Dmitry Sikorsky <dmitry@sikorsky.pro>
// SPDX-License-Identifier: Apache-2.0

using Platformus.Core.Api.Dto;

namespace Platformus.Core.Admin.ApiClients;

/// <summary>
/// Client of the account API: the credentials the user logs in with (the password and the email).
/// The password reset and the email change confirmation don't need the user to be logged in.
/// The personal data is changed by <see cref="ProfileApiClient"/>.
/// </summary>
public class AccountApiClient
{
  private readonly HttpClient httpClient;

  /// <summary>
  /// Creates the API client.
  /// </summary>
  public AccountApiClient(HttpClient httpClient)
  {
    this.httpClient = httpClient;
  }

  /// <summary>
  /// Changes the password of the logged-in user. The other sessions are logged out, and this one gets the new tokens in
  /// the cookies.
  /// </summary>
  /// <param name="passwordChange">Current and new password.</param>
  /// <param name="cancellationToken">Token to cancel the operation.</param>
  /// <returns><c>true</c> if the password is changed, <c>false</c> if the request failed (e.g. it's wrong).</returns>
  public async Task<bool> PutPasswordAsync(PasswordChange passwordChange, CancellationToken cancellationToken = default)
  {
    return (await this.httpClient.PutAsJsonAsync("/api/v1/account/password?usecookies=true", passwordChange, cancellationToken)).IsSuccessStatusCode;
  }

  /// <summary>
  /// Asks to send the password reset link to the email.
  /// </summary>
  /// <param name="passwordResetRequest">Request with the email.</param>
  /// <param name="cancellationToken">Token to cancel the operation.</param>
  /// <returns><c>true</c> if the request succeeded (it doesn't mean the email is registered).</returns>
  public async Task<bool> PostPasswordResetRequestAsync(PasswordResetRequest passwordResetRequest, CancellationToken cancellationToken = default)
  {
    return (await this.httpClient.PostAsJsonAsync("/api/v1/account/password-reset-requests", passwordResetRequest, cancellationToken)).IsSuccessStatusCode;
  }

  /// <summary>
  /// Sets the new password by the token from the password reset link.
  /// </summary>
  /// <param name="passwordReset">Token and new password.</param>
  /// <param name="cancellationToken">Token to cancel the operation.</param>
  /// <returns><c>true</c> if the password is changed.</returns>
  public async Task<bool> PostPasswordResetAsync(PasswordReset passwordReset, CancellationToken cancellationToken = default)
  {
    return (await this.httpClient.PostAsJsonAsync("/api/v1/account/password-resets", passwordReset, cancellationToken)).IsSuccessStatusCode;
  }

  /// <summary>
  /// Asks to send the link to confirm the new email of the logged-in user (see <see cref="PostEmailChangeAsync"/>).
  /// </summary>
  /// <param name="emailChangeRequest">New email and current password.</param>
  /// <param name="cancellationToken">Token to cancel the operation.</param>
  /// <returns><c>true</c> if the link is sent.</returns>
  public async Task<bool> PostEmailChangeRequestAsync(EmailChangeRequest emailChangeRequest, CancellationToken cancellationToken = default)
  {
    return (await this.httpClient.PostAsJsonAsync("/api/v1/account/email-change-requests", emailChangeRequest, cancellationToken)).IsSuccessStatusCode;
  }

  /// <summary>
  /// Changes the email by the token from the confirmation link.
  /// </summary>
  /// <param name="emailChange">Token.</param>
  /// <param name="cancellationToken">Token to cancel the operation.</param>
  /// <returns><c>true</c> if the email is changed.</returns>
  public async Task<bool> PostEmailChangeAsync(EmailChange emailChange, CancellationToken cancellationToken = default)
  {
    return (await this.httpClient.PostAsJsonAsync("/api/v1/account/email-changes", emailChange, cancellationToken)).IsSuccessStatusCode;
  }
}
