// SPDX-FileCopyrightText: Dmitry Sikorsky <dmitry@sikorsky.pro>
// SPDX-License-Identifier: Apache-2.0

using System.Net;
using System.Text;

namespace Platformus.IntegrationTests.Infrastructure;

/// <summary>
/// HTTP handler of the captcha client that answers the verification requests instead of the captcha services.
/// </summary>
public class CaptchaHttpMessageHandler : HttpMessageHandler
{
  private readonly Func<string> getResponse;

  /// <summary>
  /// Creates the handler.
  /// </summary>
  /// <param name="getResponse">Returns the JSON of the response of the verification API.</param>
  public CaptchaHttpMessageHandler(Func<string> getResponse)
  {
    this.getResponse = getResponse;
  }

  /// <inheritdoc/>
  protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
  {
    return Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK) { Content = new StringContent(this.getResponse(), Encoding.UTF8, "application/json") });
  }
}
