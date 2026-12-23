// SPDX-FileCopyrightText: Dmitry Sikorsky <dmitry@sikorsky.pro>
// SPDX-License-Identifier: Apache-2.0

using System.Text.Json.Nodes;
using Platformus.Content.Domain.Services.FormSubmissions;
using Platformus.Content.Shared;
using Platformus.IntegrationTests.Infrastructure;

namespace Platformus.IntegrationTests.Website;

/// <summary>
/// Host of the site tests: creates the classes with the localizable titles and the URLs, and the "uk" culture, before the
/// tests of the class start. The pages ("Page", with the image) have the template by the class code, the landing pages
/// ("Landing", with the image) have another one set in the options (with the model type), and the banners ("Banner")
/// are excluded. The main menu ("Main", the pages show it) has the tours with the Mars ones nested ("/tours/mars") and
/// the contacts. The booking form ("Booking", the pages show it too, with the submit button titled "Book") sends the
/// bookings to <see cref="BookingEmail"/>, so does the callback form ("Callback"), it redirects to "/thank-you" then.
/// The pages have the RSS feed ("/tours/rss.xml").
/// </summary>
public class WebsiteFactory : PlatformusFactory, IAsyncLifetime
{
  /// <summary>
  /// Email the bookings are sent to.
  /// </summary>
  public const string BookingEmail = "booking@spacetravel.test";

  /// <summary>
  /// Class of the pages.
  /// </summary>
  public TestClass Page { get; private set; } = null!;

  /// <summary>
  /// Class of the landing pages.
  /// </summary>
  public TestClass Landing { get; private set; } = null!;

  /// <summary>
  /// Class of the banners.
  /// </summary>
  public TestClass Banner { get; private set; } = null!;

  /// <summary>
  /// Creates the factory with the default settings.
  /// </summary>
  public WebsiteFactory() : this(null)
  {
  }

  /// <summary>
  /// Creates the factory, the settings can be changed (see <see cref="PlatformusFactory"/>).
  /// </summary>
  protected WebsiteFactory(Action<Dictionary<string, string?>>? configureSettings) : base(settings => {
    settings["Website:Templates:Landing"] = "~/Views/Promo.cshtml";
    settings["Website:ExcludedClasses:0"] = "Banner";
    settings["Website:RssFeeds:0:Path"] = "/tours/rss.xml";
    settings["Website:RssFeeds:0:Title"] = "Space tours";
    settings["Website:RssFeeds:0:ClassCode"] = "Page";
    settings["Website:RssFeeds:0:DescriptionMemberCode"] = "Title";
    configureSettings?.Invoke(settings);
  })
  {
  }

  /// <inheritdoc/>
  public async ValueTask InitializeAsync()
  {
    ApiClient admin = await this.CreateAdminClientAsync();
    ContentBuilder content = new ContentBuilder(admin);

    await content.EnsureCultureAsync("uk", "Ukrainian");

    this.Page = await CreateClassAsync(admin, content, "Page");
    await content.AddMemberAsync(this.Page, "Image", "image");
    this.Landing = await CreateClassAsync(admin, content, "Landing");
    await content.AddMemberAsync(this.Landing, "Image", "image");
    this.Banner = await CreateClassAsync(admin, content, "Banner");

    int menuId = (await admin.PostJsonAsync("/api/v1/menus", new { code = "Main", name = "Main menu", maxDepth = 2 }))["id"]!.GetValue<int>();
    int toursId = await CreateMenuItemAsync(admin, menuId, null, "/tours", "Tours", "Тури");

    await CreateMenuItemAsync(admin, menuId, toursId, "/tours/mars", "Mars", "Марс");
    await CreateMenuItemAsync(admin, menuId, null, "/contacts", "Contacts", "Контакти");

    int formId = (await admin.PostJsonAsync("/api/v1/forms", new {
      code = "Booking",
      name = "Book a flight",
      localizedForms = new[] { new { culture = new { id = "en" }, submitButtonTitle = "Book" } }
    }))["id"]!.GetValue<int>();

    await CreateFieldAsync(admin, formId, "Passenger", FieldTypes.TextBox, isRequired: true);

    int destinationId = await CreateFieldAsync(admin, formId, "Destination", FieldTypes.DropDownList);

    foreach (string destination in new[] { "Mars", "Moon" })
      await admin.PostJsonAsync("/api/v1/field-options", new { field = new { id = destinationId }, localizedFieldOptions = new[] { new { culture = new { id = "en" }, value = destination } } });

    await CreateFieldAsync(admin, formId, "Wishes", FieldTypes.TextArea);
    await admin.PostJsonAsync("/api/v1/form-handlers", new {
      form = new { id = formId },
      cSharpClassName = typeof(EmailFormHandler).FullName,
      parameters = new { recipients = BookingEmail }
    });

    int callbackFormId = (await admin.PostJsonAsync("/api/v1/forms", new { code = "Callback", name = "Call me back", redirectUrl = "/thank-you" }))["id"]!.GetValue<int>();

    await CreateFieldAsync(admin, callbackFormId, "Phone", FieldTypes.TextBox, isRequired: true);
    await admin.PostJsonAsync("/api/v1/form-handlers", new {
      form = new { id = callbackFormId },
      cSharpClassName = typeof(EmailFormHandler).FullName,
      parameters = new { recipients = BookingEmail }
    });
  }

  private static async Task<int> CreateFieldAsync(ApiClient admin, int formId, string code, string fieldTypeId, bool isRequired = false)
  {
    JsonNode json = await admin.PostJsonAsync("/api/v1/fields", new {
      form = new { id = formId },
      code,
      fieldType = new { id = fieldTypeId },
      isRequired,
      localizedFields = new[] { new { culture = new { id = "en" }, name = code } }
    });

    return json["id"]!.GetValue<int>();
  }

  private static async Task<int> CreateMenuItemAsync(ApiClient admin, int menuId, int? parentId, string url, string enName, string ukName)
  {
    JsonNode json = await admin.PostJsonAsync("/api/v1/menu-items", new {
      menu = new { id = menuId },
      parent = parentId == null ? null : new { id = parentId.Value },
      url,
      localizedMenuItems = new[] { new { culture = new { id = "en" }, name = enName }, new { culture = new { id = "uk" }, name = ukName } }
    });

    return json["id"]!.GetValue<int>();
  }

  // Creates the class with the title and the URL. The code is the name of the template (or the key of the options), so
  // it isn't made unique as the codes of the other test classes.
  private static async Task<TestClass> CreateClassAsync(ApiClient admin, ContentBuilder content, string code)
  {
    string slug = $"{code.ToLowerInvariant()}s";
    JsonNode json = await admin.PostJsonAsync("/api/v1/classes", new { code, slug, name = code, pluralName = $"{code}s", isShownInMenu = true });
    TestClass @class = new TestClass(json["id"]!.GetValue<int>(), code, slug);

    await content.AddMemberAsync(@class, "Title", "singleLinePlainText", isLocalizable: true);
    await content.AddMemberAsync(@class, "Url", "url");
    return @class;
  }
}
