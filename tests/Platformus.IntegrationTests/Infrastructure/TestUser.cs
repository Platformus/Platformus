// SPDX-FileCopyrightText: Dmitry Sikorsky <dmitry@sikorsky.pro>
// SPDX-License-Identifier: Apache-2.0

namespace Platformus.IntegrationTests.Infrastructure;

/// <summary>
/// User created by a test, with a client logged in as the user.
/// </summary>
public record TestUser(int Id, int CredentialId, string Email, string Password, Tokens Tokens, ApiClient Client);
