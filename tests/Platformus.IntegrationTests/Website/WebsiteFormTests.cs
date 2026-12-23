// SPDX-FileCopyrightText: Dmitry Sikorsky <dmitry@sikorsky.pro>
// SPDX-License-Identifier: Apache-2.0

using System.Net;
using System.Text.RegularExpressions;
using Platformus.IntegrationTests.Infrastructure;

namespace Platformus.IntegrationTests.Website;

/// <summary>
/// The forms of the site: they are submitted without JavaScript, then the visitor returns to the page and sees the
/// result (the message or the errors next to the fields with the entered values).
/// </summary>
public class WebsiteFormTests : IntegrationTest<WebsiteFactory>
{
  /// <summary>
  /// Creates the tests.
  /// </summary>
  public WebsiteFormTests(WebsiteFactory factory) : base(factory)
  {
  }

  [Fact]
  public async Task Get_PageWithForm_RendersFieldsByTheirTypes()
  {
    string url = await this.CreatePageAsync();
    string html = await this.GetHtmlAsync(url);

    Assert.Contains("<form class=\"form\" action=\"/form-submissions\" method=\"post\" enctype=\"multipart/form-data\">", html);
    Assert.Contains($"<input name=\"_origin\" type=\"hidden\" value=\"{url}\" />", html);
    Assert.Contains("name=\"_honeypot\"", html);
    Assert.Contains("<label class=\"field__label label\" for=\"fieldPassenger\">Passenger</label><input class=\"field__text-box text-box\" id=\"fieldPassenger\" name=\"Passenger\" type=\"text\" required=\"required\" />", html);
    Assert.Contains("<option value=\"Mars\">Mars</option>", html);
    Assert.Contains("<textarea class=\"field__text-area text-area\" id=\"fieldWishes\" name=\"Wishes\"></textarea>", html);
    Assert.Contains("<button class=\"buttons__button button\" type=\"submit\">Book</button>", html);
  }

  [Fact]
  public async Task Submit_ValidValues_IsHandledAndReturnsToPage()
  {
    string url = await this.CreatePageAsync();
    string passenger = Unique("Yuri");
    HttpResponseMessage response = await this.SubmitAsync(url, new() { ["Passenger"] = passenger, ["Destination"] = "Moon" });

    // The form has no URL to redirect to, so the visitor returns to the page, and it shows the empty form.
    Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);
    Assert.Equal(url, response.Headers.Location?.OriginalString);
    Assert.Contains(this.Factory.Emails.To(WebsiteFactory.BookingEmail), e => e.Body.Contains(passenger, StringComparison.Ordinal));
    Assert.DoesNotContain("field--invalid", await this.GetHtmlAsync(url));
  }

  [Fact]
  public async Task Submit_FormWithRedirectUrl_RedirectsToItAfterSuccess()
  {
    string phone = Unique("+380");
    HttpResponseMessage response = await this.SubmitAsync("/tours/mars", new() { ["Phone"] = phone }, "Callback");

    Assert.Equal("/thank-you", response.Headers.Location?.OriginalString);
    Assert.Contains(this.Factory.Emails.To(WebsiteFactory.BookingEmail), e => e.Body.Contains(phone, StringComparison.Ordinal));

    // With the errors the visitor returns to the page.
    Assert.Equal("/tours/mars", (await this.SubmitAsync("/tours/mars", new() { ["Phone"] = " " }, "Callback")).Headers.Location?.OriginalString);
  }

  [Fact]
  public async Task Submit_InvalidValues_PageShowsErrorsAndKeepsValues()
  {
    string url = await this.CreatePageAsync();
    string wishes = Unique("A window seat");

    await this.SubmitAsync(url, new() { ["Passenger"] = " ", ["Destination"] = "Pluto", ["Wishes"] = wishes });

    string html = await this.GetHtmlAsync(url);

    // Pluto isn't a planet anymore, so there are no flights there.
    Assert.Contains("<div class=\"form__field field field--invalid\"><label class=\"field__label label\" for=\"fieldPassenger\">", html);
    Assert.Contains("<div class=\"field__error\">", html);
    Assert.Contains($">{wishes}</textarea>", html);
    Assert.DoesNotContain(this.Factory.Emails.To(WebsiteFactory.BookingEmail), e => e.Body.Contains(wishes, StringComparison.Ordinal));
  }

  [Fact]
  public async Task Submit_HoneypotFilled_IsRedirectedAsSubmittedButNotHandled()
  {
    string phone = Unique("+380");
    HttpResponseMessage response = await this.SubmitAsync("/tours/mars", new() { ["Phone"] = phone, ["_honeypot"] = "Buy cheap moon rocks" }, "Callback");

    // The bot thinks it succeeded.
    Assert.Equal("/thank-you", response.Headers.Location?.OriginalString);
    Assert.DoesNotContain(this.Factory.Emails.To(WebsiteFactory.BookingEmail), e => e.Body.Contains(phone, StringComparison.Ordinal));
  }

  [Fact]
  public async Task Submit_HoneypotFilledWithoutRedirectUrl_ReturnsToPageButIsNotHandled()
  {
    string url = await this.CreatePageAsync();
    string passenger = Unique("Spam-o-tron");

    await this.SubmitAsync(url, new() { ["Passenger"] = passenger, ["_honeypot"] = "Buy cheap moon rocks" });

    Assert.DoesNotContain(this.Factory.Emails.To(WebsiteFactory.BookingEmail), e => e.Body.Contains(passenger, StringComparison.Ordinal));
  }

  [Fact]
  public async Task Submit_ExternalOrigin_RedirectsToRoot()
  {
    HttpResponseMessage response = await this.SubmitAsync("https://evil.test/phishing", new() { ["Passenger"] = Unique("Neil") });

    Assert.Equal("/", response.Headers.Location?.OriginalString);
  }

  // Creates a published page (they show the booking form) and returns its URL.
  private async Task<string> CreatePageAsync()
  {
    string url = $"/tours/booking-{Guid.NewGuid():N}";

    await new ContentBuilder(await this.AdminAsync()).CreateObjectAsync(this.Factory.Page, new { title = new { en = "Book a tour" }, url, isPublished = true }, culture: "*");
    return url;
  }

  // Submits the form (the booking one by default) from the page, as a browser does.
  private Task<HttpResponseMessage> SubmitAsync(string origin, Dictionary<string, string> values, string formCode = "Booking")
  {
    MultipartFormDataContent form = new MultipartFormDataContent { { new StringContent(formCode), "_form" }, { new StringContent(origin), "_origin" } };

    foreach (KeyValuePair<string, string> value in values)
      form.Add(new StringContent(value.Value), value.Key);

    return this.Anonymous.SendAsync(HttpMethod.Post, "/form-submissions", form);
  }

  // Returns the HTML of the page without the whitespace between the tags, so it doesn't depend on the line endings of
  // the views.
  private async Task<string> GetHtmlAsync(string url)
  {
    string html = await (await this.Anonymous.GetAsync(url)).Content.ReadAsStringAsync(TestContext.Current.CancellationToken);

    return Regex.Replace(html, @">\s+<", "><");
  }
}
