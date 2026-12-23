// SPDX-FileCopyrightText: Dmitry Sikorsky <dmitry@sikorsky.pro>
// SPDX-License-Identifier: Apache-2.0

namespace Platformus.IntegrationTests.Infrastructure;

/// <summary>
/// Access and refresh tokens of a login.
/// </summary>
public record Tokens(string AccessToken, string RefreshToken);
