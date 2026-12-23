// SPDX-FileCopyrightText: Dmitry Sikorsky <dmitry@sikorsky.pro>
// SPDX-License-Identifier: Apache-2.0

using System.Net;
using System.Text.Json;
using System.Text.Json.Nodes;
using Microsoft.Extensions.DependencyInjection;
using Platformus.Content.Domain.Services.Abstractions.FormSubmissions;
using Platformus.Content.Domain.Services.FormSubmissions;
using Platformus.Content.Shared;
using Platformus.IntegrationTests.Infrastructure;

namespace Platformus.IntegrationTests.Forms;

/// <summary>
/// The anonymous submissions of the forms: the checks of the values, the handlers, and the event.
/// </summary>
public class FormSubmissionTests : IntegrationTest
{
  private static readonly string EmailHandler = typeof(EmailFormHandler).FullName!;
  private static readonly string ObjectHandler = typeof(ObjectFormHandler).FullName!;

  /// <summary>
  /// Creates the tests.
  /// </summary>
  public FormSubmissionTests(PlatformusFactory factory) : base(factory)
  {
  }

  [Fact]
  public async Task Submit_WithEmailHandler_SendsValuesAndFiles()
  {
    ApiClient admin = await this.AdminAsync();
    string recipient = $"{Unique("booking")}@spacetravel.test";
    string copyRecipient = $"{Unique("houston")}@spacetravel.test";
    (int formId, string formCode) = await CreateBookingFormAsync(admin);

    await AddHandlerAsync(admin, formId, EmailHandler, new { Recipients = $"{recipient}, {copyRecipient}" });

    HttpResponseMessage response = await this.SubmitAsync(formCode, new() {
      ["Passenger"] = "Neil",
      ["Destination"] = "Moon",
      ["Window"] = "on",
      ["Wishes"] = "A window seat,\nno <b>space</b> food"
    }, ("Passport", "passport.pdf", "%PDF-1.7 Neil"u8.ToArray()));

    SentEmail email = Assert.Single(this.Factory.Emails.To(recipient));
    SentEmailAttachment attachment = Assert.Single(email.Attachments);

    Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
    Assert.Equal("Book a flight", email.Subject);
    Assert.Contains("<b>Passenger</b><br />Neil", email.Body);
    Assert.Contains("<b>Destination</b><br />Moon", email.Body);
    Assert.Contains("<b>Window</b><br />true", email.Body);

    // The values are encoded, the line breaks are kept.
    Assert.Contains("A window seat,<br />no &lt;b&gt;space&lt;/b&gt; food", email.Body);
    Assert.Equal("passport.pdf", attachment.Filename);
    Assert.Equal("application/pdf", attachment.ContentType);
    Assert.Equal("%PDF-1.7 Neil"u8.ToArray(), attachment.Content);

    // Each email reads the file from the start, as it gets its own stream.
    Assert.Equal("%PDF-1.7 Neil"u8.ToArray(), Assert.Single(Assert.Single(this.Factory.Emails.To(copyRecipient)).Attachments).Content);
  }

  [Fact]
  public async Task Submit_InvalidValues_Returns400ByFieldCodesAndHandlesNothing()
  {
    ApiClient admin = await this.AdminAsync();
    string recipient = $"{Unique("booking")}@spacetravel.test";
    (int formId, string formCode) = await CreateBookingFormAsync(admin);

    await AddHandlerAsync(admin, formId, EmailHandler, new { Recipients = recipient });

    JsonNode problem = await ApiClient.ReadJsonAsync(await this.SubmitAsync(formCode, new() { ["Passenger"] = "  ", ["Destination"] = "Pluto" }), HttpStatusCode.BadRequest);
    JsonObject errors = problem["errors"]!.AsObject();

    // Pluto isn't a planet anymore, so there are no flights there.
    Assert.Equal(["Destination", "Passenger"], errors.Select(e => e.Key).Order(StringComparer.Ordinal));
    Assert.Empty(this.Factory.Emails.To(recipient));
  }

  [Fact]
  public async Task Submit_WithObjectHandler_CreatesObjectWithFile()
  {
    ApiClient admin = await this.AdminAsync();
    ContentBuilder content = new ContentBuilder(admin);
    TestClass @class = await content.CreateClassAsync("Booking");
    (int formId, string formCode) = await CreateBookingFormAsync(admin);

    // The members are matched by the codes ignoring case, the fields without a member are skipped.
    await content.AddMemberAsync(@class, "passenger", MemberTypes.SingleLinePlainText);
    await content.AddMemberAsync(@class, "window", MemberTypes.BooleanFlag);
    string folder = Unique("bookings");

    await content.AddMemberAsync(@class, "passport", MemberTypes.File, new { Subfolder = $"{folder}/{{objectId}}" });
    await AddHandlerAsync(admin, formId, ObjectHandler, new { Class = @class.Id });

    HttpResponseMessage response = await this.SubmitAsync(formCode, new() { ["Passenger"] = "Buzz", ["Destination"] = "Mars" }, ("Passport", "Passport Scan.PNG", ContentBuilder.Png));
    JsonNode booking = Assert.Single((await admin.GetJsonAsync($"{@class.Url}?isPublished.equals=false")).AsArray())!;

    Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
    Assert.Equal("Buzz", booking["passenger"]!.GetValue<string>());
    Assert.False(booking["window"]!.GetValue<bool>());
    Assert.False(booking["isPublished"]!.GetValue<bool>());
    Assert.Equal("passport-scan.png", booking["passport"]!["name"]!.GetValue<string>());
    Assert.Equal($"{PlatformusFactory.FilesBaseUrl}/{booking["passport"]!["id"]}/passport-scan.png", booking["passport"]!["url"]!.GetValue<string>());
  }

  [Fact]
  public async Task Submit_SeveralHandlers_RunsThemInOrderAndPublishesEvent()
  {
    ApiClient admin = await this.AdminAsync();
    ContentBuilder content = new ContentBuilder(admin);
    TestClass @class = await content.CreateClassAsync("Booking");
    string recipient = $"{Unique("booking")}@spacetravel.test";
    (int formId, string formCode) = await CreateBookingFormAsync(admin);

    await content.AddMemberAsync(@class, "Passenger", MemberTypes.SingleLinePlainText);

    JsonNode objectHandler = await AddHandlerAsync(admin, formId, ObjectHandler, new { Class = @class.Id, IsPublished = true });
    JsonNode emailHandler = await AddHandlerAsync(admin, formId, EmailHandler, new { Recipients = $"{recipient}, {recipient.ToUpperInvariant()}" });

    this.Factory.Events.Clear();

    HttpResponseMessage response = await this.SubmitAsync(formCode, new() { ["Passenger"] = "Yuri", ["Destination"] = "Moon" });
    FormSubmittedEvent submittedEvent = Assert.Single(this.Factory.Events.All.OfType<FormSubmittedEvent>());

    Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
    Assert.Equal([1, 2], [objectHandler["position"]!.GetValue<int>(), emailHandler["position"]!.GetValue<int>()]);
    Assert.True(Assert.Single((await admin.GetJsonAsync(@class.Url)).AsArray())!["isPublished"]!.GetValue<bool>());
    Assert.Equal(2, this.Factory.Emails.To(recipient).Count);
    Assert.Equal("FormSubmission.Created", submittedEvent.Name);
    Assert.Equal(formCode, submittedEvent.FormCode);
    Assert.Equal("Yuri", submittedEvent.Values["Passenger"]);

    // The webhooks get the values without the content of the files.
    Assert.Null(JsonNode.Parse(JsonSerializer.Serialize<object>(submittedEvent, ApiClient.JsonOptions))!["submission"]);
  }

  [Fact]
  public async Task Submit_HoneypotFilled_IsAcceptedButNotHandled()
  {
    ApiClient admin = await this.AdminAsync();
    string recipient = $"{Unique("booking")}@spacetravel.test";
    (int formId, string formCode) = await CreateBookingFormAsync(admin);

    await AddHandlerAsync(admin, formId, EmailHandler, new { Recipients = recipient });

    HttpResponseMessage response = await this.SubmitAsync(formCode, new() { ["Passenger"] = "Spam-o-tron 3000", ["Destination"] = "Moon", ["_honeypot"] = "Buy cheap moon rocks" });

    Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
    Assert.Empty(this.Factory.Emails.To(recipient));
  }

  [Fact]
  public async Task Submit_UnknownFormOrNoHandlers_Returns404()
  {
    ApiClient admin = await this.AdminAsync();
    (_, string formCode) = await CreateBookingFormAsync(admin);

    Assert.Equal(HttpStatusCode.NotFound, (await this.SubmitAsync(Unique("Atlantis"), new() { ["Passenger"] = "Neil" })).StatusCode);
    Assert.Equal(HttpStatusCode.NotFound, (await this.SubmitAsync(formCode, new() { ["Passenger"] = "Neil", ["Destination"] = "Moon" })).StatusCode);
  }

  [Fact]
  public async Task Handler_InvalidParameters_Returns400()
  {
    ApiClient admin = await this.AdminAsync();
    (int formId, _) = await CreateBookingFormAsync(admin);

    Assert.Equal(HttpStatusCode.BadRequest, (await admin.PostAsync("/api/v1/form-handlers", Handler(formId, EmailHandler, new { Recipients = "ground control" }))).StatusCode);
    Assert.Equal(HttpStatusCode.BadRequest, (await admin.PostAsync("/api/v1/form-handlers", Handler(formId, ObjectHandler, new { }))).StatusCode);
    Assert.Equal(HttpStatusCode.BadRequest, (await admin.PostAsync("/api/v1/form-handlers", Handler(formId, "Platformus.TelepathyFormHandler", new { }))).StatusCode);
  }

  [Fact]
  public async Task HandlerTypes_AreTheRegisteredHandlersWithParameters()
  {
    ApiClient admin = await this.AdminAsync();
    JsonArray formHandlerTypes = (await admin.GetJsonAsync("/api/v1/form-handler-types")).AsArray();

    Assert.Equal([EmailHandler, ObjectHandler], formHandlerTypes.Select(fht => fht!["cSharpClassName"]!.GetValue<string>()));
    Assert.Equal(["class", "isPublished"], formHandlerTypes[1]!["parameters"]!.AsArray().Select(p => p!["code"]!.GetValue<string>()));
    Assert.Equal(HttpStatusCode.Unauthorized, (await this.Anonymous.GetAsync("/api/v1/form-handler-types")).StatusCode);
  }

  [Fact]
  public async Task FieldTypes_ValidatorsAreRegistered()
  {
    ApiClient admin = await this.AdminAsync();
    List<string> validatorNames = [.. (await admin.GetJsonAsync("/api/v1/field-types")).AsArray()
      .Select(ft => ft!["validatorCSharpClassName"]?.GetValue<string>())
      .OfType<string>()];

    using IServiceScope scope = this.Factory.Services.CreateScope();

    // The seed names the validators as strings, so a renamed class would break the captchas.
    Assert.Equal(2, validatorNames.Count);
    Assert.All(validatorNames, n => Assert.Contains(n, scope.ServiceProvider.GetServices<IFieldValidator>().Select(fv => fv.GetType().FullName)));
  }

  [Fact]
  public async Task Submit_CaptchaWithoutToken_Returns400()
  {
    await using PlatformusFactory factory = PlatformusFactory.Create(settings => {
      settings["Forms:CloudflareTurnstileSecretKey"] = "1x0000000000000000000000000000000AA";
      settings["Forms:CaptchaHostnames:0"] = "www.spacetravel.test";
    });

    ApiClient admin = await factory.CreateAdminClientAsync();
    (int formId, string formCode) = await CreateBookingFormAsync(admin);

    await AddFieldAsync(admin, formId, "Robot", FieldTypes.CloudflareTurnstile);
    await AddHandlerAsync(admin, formId, EmailHandler, new { Recipients = "houston@spacetravel.test" });

    MultipartFormDataContent form = new MultipartFormDataContent {
      { new StringContent(formCode), "_form" },
      { new StringContent("HAL 9000"), "Passenger" },
      { new StringContent("Moon"), "Destination" }
    };

    JsonNode problem = await ApiClient.ReadJsonAsync(await factory.CreateApiClient().SendAsync(HttpMethod.Post, "/api/v1/form-submissions", form), HttpStatusCode.BadRequest);

    // The token is checked before asking Cloudflare, so the test doesn't need the network.
    Assert.Equal(["Robot"], problem["errors"]!.AsObject().Select(e => e.Key));
    Assert.Empty(factory.Emails.To("houston@spacetravel.test"));
  }

  // A token is accepted only if it's issued on a page of the site (the verification service returns its hostname), so
  // a token solved on another site with the same site key isn't.
  [Fact]
  public async Task Submit_CaptchaOfAnotherSite_Returns400()
  {
    await using PlatformusFactory factory = PlatformusFactory.Create(settings => {
      settings["Forms:CloudflareTurnstileSecretKey"] = "1x0000000000000000000000000000000AA";
      settings["Forms:CaptchaHostnames:0"] = "www.spacetravel.test";
      settings["Forms:CaptchaHostnames:1"] = "spacetravel.test";
    });

    ApiClient admin = await factory.CreateAdminClientAsync();
    (int formId, string formCode) = await CreateBookingFormAsync(admin);

    await AddFieldAsync(admin, formId, "Robot", FieldTypes.CloudflareTurnstile);
    await AddHandlerAsync(admin, formId, EmailHandler, new { Recipients = "houston@spacetravel.test" });

    MultipartFormDataContent CreateForm() => new MultipartFormDataContent {
      { new StringContent(formCode), "_form" },
      { new StringContent("Laika"), "Passenger" },
      { new StringContent("Moon"), "Destination" },
      { new StringContent("captcha-token"), "Robot" }
    };

    factory.CaptchaHostname = "evil.test";

    JsonNode problem = await ApiClient.ReadJsonAsync(await factory.CreateApiClient().SendAsync(HttpMethod.Post, "/api/v1/form-submissions", CreateForm()), HttpStatusCode.BadRequest);

    Assert.Equal(["Robot"], problem["errors"]!.AsObject().Select(e => e.Key));
    Assert.Empty(factory.Emails.To("houston@spacetravel.test"));

    factory.CaptchaHostname = "SpaceTravel.test";

    Assert.Equal(HttpStatusCode.NoContent, (await factory.CreateApiClient().SendAsync(HttpMethod.Post, "/api/v1/form-submissions", CreateForm())).StatusCode);
    Assert.Single(factory.Emails.To("houston@spacetravel.test"));
  }

  // The files are sent to the staff, so they are accepted only by the extensions of their fields (the ones of the
  // configuration if a field has none).
  [Fact]
  public async Task Submit_FilesOfOtherTypes_Return400()
  {
    ApiClient admin = await this.AdminAsync();
    string recipient = $"{Unique("booking")}@spacetravel.test";
    (int formId, string formCode) = await CreateBookingFormAsync(admin);

    await AddFieldAsync(admin, formId, "Ticket", FieldTypes.FileUpload, fileExtensions: "txt");
    await AddHandlerAsync(admin, formId, EmailHandler, new { Recipients = recipient });

    Dictionary<string, string> values = new Dictionary<string, string> { ["Passenger"] = "Valentina", ["Destination"] = "Moon" };
    JsonNode executableProblem = await ApiClient.ReadJsonAsync(await this.SubmitAsync(formCode, values, ("Passport", "passport.exe", "MZ"u8.ToArray())), HttpStatusCode.BadRequest);
    JsonNode documentProblem = await ApiClient.ReadJsonAsync(await this.SubmitAsync(formCode, values, ("Ticket", "ticket.pdf", "%PDF-1.7"u8.ToArray())), HttpStatusCode.BadRequest);
    HttpResponseMessage response = await this.SubmitAsync(formCode, values, ("Passport", "passport.pdf", "%PDF-1.7"u8.ToArray()), ("Ticket", "ticket.TXT", "Moon, seat 1A"u8.ToArray()));

    Assert.Equal(["Passport"], executableProblem["errors"]!.AsObject().Select(e => e.Key));
    Assert.Equal(["Ticket"], documentProblem["errors"]!.AsObject().Select(e => e.Key));
    Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
    Assert.Equal(2, Assert.Single(this.Factory.Emails.To(recipient)).Attachments.Count);
  }

  [Fact]
  public async Task Submit_FileLargerThanLimit_Returns400()
  {
    await using PlatformusFactory factory = PlatformusFactory.Create(settings => settings["Forms:MaxFileSize"] = "8");
    ApiClient admin = await factory.CreateAdminClientAsync();
    (int formId, string formCode) = await CreateBookingFormAsync(admin);

    await AddHandlerAsync(admin, formId, EmailHandler, new { Recipients = "houston@spacetravel.test" });

    MultipartFormDataContent form = new MultipartFormDataContent {
      { new StringContent(formCode), "_form" },
      { new StringContent("Laika"), "Passenger" },
      { new StringContent("Moon"), "Destination" },
      { new ByteArrayContent("%PDF-1.7 Laika"u8.ToArray()), "Passport", "passport.pdf" }
    };

    JsonNode problem = await ApiClient.ReadJsonAsync(await factory.CreateApiClient().SendAsync(HttpMethod.Post, "/api/v1/form-submissions", form), HttpStatusCode.BadRequest);

    Assert.Equal(["Passport"], problem["errors"]!.AsObject().Select(e => e.Key));
    Assert.Empty(factory.Emails.To("houston@spacetravel.test"));
  }

  [Fact]
  public async Task Handlers_AreDeletedWithForm()
  {
    ApiClient admin = await this.AdminAsync();
    (int formId, _) = await CreateBookingFormAsync(admin);
    int handlerId = (await AddHandlerAsync(admin, formId, EmailHandler, new { Recipients = "houston@spacetravel.test" }))["id"]!.GetValue<int>();

    Assert.Equal(HttpStatusCode.NoContent, (await admin.DeleteAsync($"/api/v1/forms/{formId}")).StatusCode);
    Assert.Equal(HttpStatusCode.NotFound, (await admin.GetAsync($"/api/v1/form-handlers/{handlerId}")).StatusCode);
  }

  // Submits the form anonymously, as a visitor of a site or a user of an app does.
  private Task<HttpResponseMessage> SubmitAsync(string formCode, Dictionary<string, string> values, params (string Code, string Filename, byte[] Content)[] files)
  {
    MultipartFormDataContent form = new MultipartFormDataContent { { new StringContent(formCode), "_form" } };

    foreach (KeyValuePair<string, string> value in values)
      form.Add(new StringContent(value.Value), value.Key);

    foreach ((string code, string filename, byte[] content) in files)
      form.Add(new ByteArrayContent(content), code, filename);

    return this.Anonymous.SendAsync(HttpMethod.Post, "/api/v1/form-submissions", form);
  }

  // The form of a flight booking: the passenger (required), the destination (Mars or Moon), the window seat, the
  // wishes, and the passport scan.
  private static async Task<(int Id, string Code)> CreateBookingFormAsync(ApiClient admin)
  {
    string code = Unique("Booking");
    int formId = (await admin.PostJsonAsync("/api/v1/forms", new { code, name = "Book a flight" }))["id"]!.GetValue<int>();

    await AddFieldAsync(admin, formId, "Passenger", FieldTypes.TextBox, isRequired: true);

    int destinationId = await AddFieldAsync(admin, formId, "Destination", FieldTypes.DropDownList, isRequired: true);

    foreach (string destination in new[] { "Mars", "Moon" })
      await admin.PostJsonAsync("/api/v1/field-options", new { field = new { id = destinationId }, localizedFieldOptions = new[] { new { culture = new { id = "en" }, value = destination } } });

    await AddFieldAsync(admin, formId, "Window", FieldTypes.Checkbox);
    await AddFieldAsync(admin, formId, "Wishes", FieldTypes.TextArea);
    await AddFieldAsync(admin, formId, "Passport", FieldTypes.FileUpload);
    return (formId, code);
  }

  private static async Task<int> AddFieldAsync(ApiClient admin, int formId, string code, string fieldTypeId, bool isRequired = false, string? fileExtensions = null)
  {
    JsonNode field = await admin.PostJsonAsync("/api/v1/fields", new {
      form = new { id = formId },
      code,
      fieldType = new { id = fieldTypeId },
      isRequired,
      fileExtensions,
      localizedFields = new[] { new { culture = new { id = "en" }, name = code } }
    });

    return field["id"]!.GetValue<int>();
  }

  private static Task<JsonNode> AddHandlerAsync(ApiClient admin, int formId, string cSharpClassName, object parameters)
  {
    return admin.PostJsonAsync("/api/v1/form-handlers", Handler(formId, cSharpClassName, parameters));
  }

  private static object Handler(int formId, string cSharpClassName, object parameters)
  {
    return new { form = new { id = formId }, cSharpClassName, parameters };
  }
}
