// SPDX-FileCopyrightText: Dmitry Sikorsky <dmitry@sikorsky.pro>
// SPDX-License-Identifier: Apache-2.0

using System.Text.RegularExpressions;
using Platformus.Core.Domain.Services.Abstractions;
using Platformus.Core.Domain.Services.Authentication;

namespace Platformus.UnitTests.Authentication;

/// <summary>
/// The API keys.
/// </summary>
public class ApiKeyServiceTests
{
  // The credential service isn't needed to generate and parse the keys: if a test reaches it, it fails.
  private readonly ApiKeyService apiKeyService = new ApiKeyService(null!);

  [Fact]
  public void Generate_ReturnsKeyOfExpectedFormatWithSeparateHash()
  {
    GeneratedApiKey apiKey1 = this.apiKeyService.Generate();
    GeneratedApiKey apiKey2 = this.apiKeyService.Generate();
    Match match = Regex.Match(apiKey1.Key, "^pfk_([0-9a-f]{16})_([0-9a-f]{64})$");

    Assert.True(match.Success, apiKey1.Key);
    Assert.Equal(apiKey1.Identifier, match.Groups[1].Value);
    Assert.DoesNotContain(match.Groups[2].Value, apiKey1.SecretHash);
    Assert.True(this.apiKeyService.IsApiKey(apiKey1.Key));
    Assert.NotEqual(apiKey1.Key, apiKey2.Key);
    Assert.NotEqual(apiKey1.Identifier, apiKey2.Identifier);
  }

  [Theory]
  [InlineData("0123456789abcdef_0123456789abcdef0123456789abcdef0123456789abcdef0123456789abcdef")]
  [InlineData("pfk_0123456789abcdef")]
  [InlineData("pfk_0123456789abcde_0123456789abcdef0123456789abcdef0123456789abcdef0123456789abcdef")]
  [InlineData("pfk_0123456789abcdef_0123456789abcdef0123456789abcdef0123456789abcdef0123456789abcde")]
  [InlineData("pfk_0123456789abcdef_0123456789abcdef_0123456789abcdef0123456789abcdef0123456789abcdef")]
  [InlineData("pfk_")]
  public async Task GetUser_MalformedKey_ReturnsNullWithoutDatabase(string key)
  {
    Assert.Null(await this.apiKeyService.GetUserAsync(key, TestContext.Current.CancellationToken));
  }

  [Theory]
  [InlineData(null, false)]
  [InlineData("", false)]
  [InlineData("eyJhbGciOiJIUzI1NiJ9.e30.x", false)]
  [InlineData("PFK_abc", false)]
  [InlineData("pfk_abc", true)]
  public void IsApiKey_ChecksPrefix(string? value, bool expected)
  {
    Assert.Equal(expected, this.apiKeyService.IsApiKey(value));
  }
}
