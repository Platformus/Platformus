// SPDX-FileCopyrightText: Dmitry Sikorsky <dmitry@sikorsky.pro>
// SPDX-License-Identifier: Apache-2.0

namespace Platformus.IntegrationTests.Infrastructure;

/// <summary>
/// Class created by a test: its ID, code, and slug (the objects are at "/api/v1/objects/{Slug}").
/// </summary>
public record TestClass(int Id, string Code, string Slug)
{
  /// <summary>
  /// URL of the objects of the class.
  /// </summary>
  public string Url => $"/api/v1/objects/{this.Slug}";
}
