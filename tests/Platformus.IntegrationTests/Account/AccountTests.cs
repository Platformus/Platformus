// SPDX-FileCopyrightText: Dmitry Sikorsky <dmitry@sikorsky.pro>
// SPDX-License-Identifier: Apache-2.0

using System.Net;
using System.Text.Json.Nodes;
using Magicalizer.Domain.Services.Abstractions;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using Platformus.Core.Domain.Models;
using Platformus.Core.Domain.Services.Authentication;
using Platformus.Core.Domain.Services.Signing;
using Platformus.Core.Filters;
using Platformus.IntegrationTests.Infrastructure;

namespace Platformus.IntegrationTests.Account;

/// <summary>
/// The password change and reset, the email change, and the profile.
/// </summary>
public class AccountTests : IntegrationTest
{
  /// <summary>
  /// Creates the tests.
  /// </summary>
  public AccountTests(PlatformusFactory factory) : base(factory)
  {
  }

  [Fact]
  public async Task ChangePassword_ValidCurrentPassword_ChangesItAndRevokesOtherSessions()
  {
    TestUser user = await this.CreateUserAsync();
    Tokens otherSession = await this.LoginAsync(user.Email, user.Password);
    HttpResponseMessage response = await user.Client.PutAsync("/api/v1/account/password", new { currentPassword = user.Password, newPassword = "New-Password-1", newPasswordConfirmation = "New-Password-1" });
    JsonNode tokens = await ApiClient.ReadJsonAsync(response, HttpStatusCode.OK);

    Assert.Equal(HttpStatusCode.BadRequest, (await this.PostLoginAsync(user.Email, user.Password)).StatusCode);
    Assert.Equal(HttpStatusCode.OK, (await this.PostLoginAsync(user.Email, "New-Password-1")).StatusCode);
    Assert.Equal(HttpStatusCode.BadRequest, (await this.Anonymous.PostAsync("/api/v1/access-tokens", new { refreshToken = otherSession.RefreshToken })).StatusCode);
    Assert.Equal(HttpStatusCode.OK, (await this.Anonymous.PostAsync("/api/v1/access-tokens", new { refreshToken = tokens["refreshToken"]!.GetValue<string>() })).StatusCode);
    Assert.Contains(this.Factory.Emails.To(user.Email), e => e.Body.Contains("reset-password", StringComparison.Ordinal));
  }

  [Fact]
  public async Task ChangePassword_WithCookies_SetsNewTokensToCookies()
  {
    TestUser user = await this.CreateUserAsync();
    ApiClient browser = this.Factory.CreateBrowserClient();
    Dictionary<string, string> requestedWith = new Dictionary<string, string> { ["X-Requested-With"] = "XMLHttpRequest" };

    await browser.PostAsync("/api/v1/access-tokens?usecookies=true", new { identifier = user.Email, secret = user.Password }, requestedWith);

    HttpResponseMessage response = await browser.PutAsync("/api/v1/account/password?usecookies=true", new { currentPassword = user.Password, newPassword = "New-Password-1", newPasswordConfirmation = "New-Password-1" }, requestedWith);

    Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
    Assert.Contains(response.Headers.GetValues("Set-Cookie"), c => c.StartsWith("platformus-refresh-token=", StringComparison.Ordinal));
    Assert.Equal(HttpStatusCode.NoContent, (await browser.PostAsync("/api/v1/access-tokens?usecookies=true", new { }, requestedWith)).StatusCode);
  }

  [Theory]
  [InlineData("Wrong-Password-1", "New-Password-1", "New-Password-1", "CurrentPassword")]
  [InlineData(null, "short", "short", "NewPassword")]
  [InlineData(null, "New-Password-1", "Other-Password-1", "NewPasswordConfirmation")]
  public async Task ChangePassword_InvalidValues_Returns400AndKeepsPassword(string? currentPassword, string newPassword, string confirmation, string errorKey)
  {
    TestUser user = await this.CreateUserAsync();
    HttpResponseMessage response = await user.Client.PutAsync("/api/v1/account/password", new { currentPassword = currentPassword ?? user.Password, newPassword, newPasswordConfirmation = confirmation });

    Assert.Contains(errorKey, await GetValidationErrorsAsync(response), StringComparer.OrdinalIgnoreCase);
    await this.LoginAsync(user.Email, user.Password);
  }

  [Fact]
  public async Task RequestPasswordReset_KnownAndUnknownEmail_RespondTheSame()
  {
    TestUser user = await this.CreateUserAsync();
    HttpResponseMessage knownResponse = await this.Anonymous.PostAsync("/api/v1/account/password-reset-requests", new { email = user.Email });
    HttpResponseMessage unknownResponse = await this.Anonymous.PostAsync("/api/v1/account/password-reset-requests", new { email = "alien@platformus.test" });

    Assert.Equal(HttpStatusCode.NoContent, knownResponse.StatusCode);
    Assert.Equal(HttpStatusCode.NoContent, unknownResponse.StatusCode);
    await this.Factory.Emails.WaitForAsync(user.Email, e => e.GetToken() != null);
    Assert.Single(this.Factory.Emails.To(user.Email), e => e.GetToken() != null);
    Assert.Empty(this.Factory.Emails.To("alien@platformus.test"));
  }

  [Fact]
  public async Task ResetPassword_TokenFromEmail_ChangesPasswordOnce()
  {
    TestUser user = await this.CreateUserAsync();

    await this.Anonymous.PostAsync("/api/v1/account/password-reset-requests", new { email = user.Email });

    string token = (await this.Factory.Emails.WaitForAsync(user.Email, e => e.GetToken() != null)).GetToken()!;
    HttpResponseMessage response = await this.ResetPasswordAsync(token, "Reset-Password-1");
    HttpResponseMessage secondResponse = await this.ResetPasswordAsync(token, "Reset-Password-2");

    Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
    Assert.Equal(HttpStatusCode.BadRequest, secondResponse.StatusCode);
    Assert.Equal(HttpStatusCode.OK, (await this.PostLoginAsync(user.Email, "Reset-Password-1")).StatusCode);
    Assert.Equal(HttpStatusCode.BadRequest, (await this.Anonymous.PostAsync("/api/v1/access-tokens", new { refreshToken = user.Tokens.RefreshToken })).StatusCode);
  }

  [Fact]
  public async Task ResetPassword_InvalidTokens_Return400()
  {
    TestUser user = await this.CreateUserAsync();
    TestUser otherUser = await this.CreateUserAsync();

    await this.Anonymous.PostAsync("/api/v1/account/password-reset-requests", new { email = user.Email });

    string token = (await this.Factory.Emails.WaitForAsync(user.Email, e => e.GetToken() != null)).GetToken()!;
    string[] parts = token.Split('.');
    string expiredToken = await this.CreateExpiredPasswordResetTokenAsync(user.CredentialId);

    await user.Client.PostAsync("/api/v1/account/email-change-requests", new { email = Unique("moonwalker") + "@platformus.test", password = user.Password });

    string emailChangeToken = this.Factory.Emails.All.Last(e => e.Body.Contains("email/confirm", StringComparison.Ordinal)).GetToken()!;
    string[] invalidTokens = [
      expiredToken,
      $"{parts[0]}.{parts[1]}.{parts[2][..^2]}AA",
      $"{otherUser.CredentialId}.{parts[1]}.{parts[2]}",
      $"{parts[0]}.{long.Parse(parts[1], System.Globalization.CultureInfo.InvariantCulture) + 3600}.{parts[2]}",
      emailChangeToken,
      $"{parts[0]}.{parts[1]}",
      "garbage"
    ];

    foreach (string invalidToken in invalidTokens)
      Assert.True((await this.ResetPasswordAsync(invalidToken, "Reset-Password-1")).StatusCode == HttpStatusCode.BadRequest, invalidToken);

    await this.LoginAsync(user.Email, user.Password);
    await this.LoginAsync(otherUser.Email, otherUser.Password);
  }

  [Fact]
  public async Task RequestEmailChange_SendsLinkToNewAddressOnly()
  {
    TestUser user = await this.CreateUserAsync();
    string newEmail = Unique("stargazer") + "@platformus.test";
    HttpResponseMessage response = await user.Client.PostAsync("/api/v1/account/email-change-requests", new { email = newEmail, password = user.Password });
    HttpResponseMessage wrongPasswordResponse = await user.Client.PostAsync("/api/v1/account/email-change-requests", new { email = newEmail, password = "Wrong-Password-1" });

    Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
    Assert.Equal(HttpStatusCode.BadRequest, wrongPasswordResponse.StatusCode);
    Assert.Single(this.Factory.Emails.To(newEmail), e => e.GetToken() != null);
    Assert.Equal(user.Email, (await user.Client.GetJsonAsync("/api/v1/profile"))["email"]!.GetValue<string>());
  }

  [Fact]
  public async Task ConfirmEmailChange_ChangesEmailOnce()
  {
    TestUser user = await this.CreateUserAsync();
    string newEmail = Unique("stargazer") + "@platformus.test";

    await user.Client.PostAsync("/api/v1/account/email-change-requests", new { email = newEmail, password = user.Password });

    string token = this.Factory.Emails.To(newEmail).Last().GetToken()!;
    HttpResponseMessage response = await this.Anonymous.PostAsync("/api/v1/account/email-changes", new { token });
    HttpResponseMessage secondResponse = await this.Anonymous.PostAsync("/api/v1/account/email-changes", new { token });

    Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
    Assert.Equal(HttpStatusCode.BadRequest, secondResponse.StatusCode);
    Assert.Equal(HttpStatusCode.OK, (await this.PostLoginAsync(newEmail, user.Password)).StatusCode);
    Assert.Equal(HttpStatusCode.BadRequest, (await this.PostLoginAsync(user.Email, user.Password)).StatusCode);
    Assert.NotEmpty(this.Factory.Emails.To(user.Email));
  }

  [Fact]
  public async Task ConfirmEmailChange_EmailTakenMeanwhile_Returns400()
  {
    TestUser user = await this.CreateUserAsync();
    string newEmail = Unique("spacewalker") + "@platformus.test";

    await user.Client.PostAsync("/api/v1/account/email-change-requests", new { email = newEmail, password = user.Password });

    string token = this.Factory.Emails.To(newEmail).Last().GetToken()!;
    TestUser otherUser = await this.CreateUserAsync();

    await (await this.AdminAsync()).PutAsync("/api/v1/credentials", new { id = otherUser.CredentialId, user = new { id = otherUser.Id }, credentialType = new { id = "emailAndPassword" }, identifier = newEmail });

    Assert.Equal(HttpStatusCode.BadRequest, (await this.Anonymous.PostAsync("/api/v1/account/email-changes", new { token })).StatusCode);
    Assert.Equal(user.Email, (await user.Client.GetJsonAsync("/api/v1/profile"))["email"]!.GetValue<string>());
  }

  [Fact]
  public async Task ConfirmEmailChange_EmailTakenWithOtherCase_Returns400()
  {
    TestUser user = await this.CreateUserAsync();
    TestUser otherUser = await this.CreateUserAsync();

    await user.Client.PostAsync("/api/v1/account/email-change-requests", new { email = otherUser.Email.ToUpperInvariant(), password = user.Password });

    string token = this.Factory.Emails.To(otherUser.Email).Last(e => e.Body.Contains("email/confirm", StringComparison.Ordinal)).GetToken()!;

    Assert.Equal(HttpStatusCode.BadRequest, (await this.Anonymous.PostAsync("/api/v1/account/email-changes", new { token })).StatusCode);
  }

  [Fact]
  public async Task AccountActions_UserWithoutPassword_Return400()
  {
    ApiClient admin = await this.AdminAsync();
    int userId = (await admin.PostJsonAsync("/api/v1/users", new { name = Unique("rover") }))["id"]!.GetValue<int>();
    string key = (await admin.PostJsonAsync("/api/v1/credentials", new { user = new { id = userId }, credentialType = new { id = "apiKey" } }))["secret"]!.GetValue<string>();
    ApiClient client = this.Anonymous.WithToken(key);
    HttpResponseMessage passwordResponse = await client.PutAsync("/api/v1/account/password", new { currentPassword = "Any-Password-1", newPassword = "New-Password-1", newPasswordConfirmation = "New-Password-1" });
    HttpResponseMessage emailResponse = await client.PostAsync("/api/v1/account/email-change-requests", new { email = "rover@platformus.test", password = "Any-Password-1" });

    Assert.Equal(HttpStatusCode.BadRequest, passwordResponse.StatusCode);
    Assert.Equal(HttpStatusCode.BadRequest, emailResponse.StatusCode);
  }

  [Fact]
  public async Task Profile_ChangesOnlyOwnName()
  {
    TestUser user = await this.CreateUserAsync();
    TestUser otherUser = await this.CreateUserAsync();
    HttpResponseMessage response = await user.Client.PutAsync("/api/v1/profile", new { name = "Captain Nova", email = otherUser.Email });
    JsonNode profile = await user.Client.GetJsonAsync("/api/v1/profile");
    JsonNode otherProfile = await otherUser.Client.GetJsonAsync("/api/v1/profile");

    Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
    Assert.Equal("Captain Nova", profile["name"]!.GetValue<string>());
    Assert.Equal(user.Email, profile["email"]!.GetValue<string>());
    Assert.NotEqual("Captain Nova", otherProfile["name"]!.GetValue<string>());
  }

  private Task<HttpResponseMessage> PostLoginAsync(string email, string password)
  {
    return this.Anonymous.PostAsync("/api/v1/access-tokens", new { identifier = email, secret = password });
  }

  private Task<HttpResponseMessage> ResetPasswordAsync(string token, string password)
  {
    return this.Anonymous.PostAsync("/api/v1/account/password-resets", new { token, password, passwordConfirmation = password });
  }

  // Creates a password reset token that expired a minute ago (the service is created with a negative lifetime).
  private async Task<string> CreateExpiredPasswordResetTokenAsync(int credentialId)
  {
    using IServiceScope scope = this.Factory.Services.CreateScope();
    IService<int, Credential, CredentialFilter> credentialService = scope.ServiceProvider.GetRequiredService<IService<int, Credential, CredentialFilter>>();
    AccountTokenService accountTokenService = new AccountTokenService(
      credentialService,
      scope.ServiceProvider.GetRequiredService<Signer>(),
      Options.Create(new AccountOptions { PasswordResetExpires = -1 })
    );

    Credential credential = (await credentialService.GetByIdAsync(credentialId, cancellationToken: TestContext.Current.CancellationToken))!;

    return accountTokenService.GeneratePasswordResetToken(credential);
  }
}
