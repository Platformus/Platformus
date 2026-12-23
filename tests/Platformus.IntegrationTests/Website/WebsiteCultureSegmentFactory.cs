// SPDX-FileCopyrightText: Dmitry Sikorsky <dmitry@sikorsky.pro>
// SPDX-License-Identifier: Apache-2.0

namespace Platformus.IntegrationTests.Website;

/// <summary>
/// Host of the site tests with the cultures in the URLs (e.g. "/uk/about").
/// </summary>
public class WebsiteCultureSegmentFactory : WebsiteFactory
{
  /// <summary>
  /// Creates the factory.
  /// </summary>
  public WebsiteCultureSegmentFactory() : base(settings => settings["Website:UseCultureSegment"] = "true")
  {
  }
}
