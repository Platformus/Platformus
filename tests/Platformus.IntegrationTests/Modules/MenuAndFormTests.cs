// SPDX-FileCopyrightText: Dmitry Sikorsky <dmitry@sikorsky.pro>
// SPDX-License-Identifier: Apache-2.0

using System.Net;
using System.Text.Json.Nodes;
using Microsoft.EntityFrameworkCore;
using Platformus.IntegrationTests.Infrastructure;

namespace Platformus.IntegrationTests.Modules;

/// <summary>
/// The menus and the forms.
/// </summary>
public class MenuAndFormTests : IntegrationTest
{
  /// <summary>
  /// Creates the tests.
  /// </summary>
  public MenuAndFormTests(PlatformusFactory factory) : base(factory)
  {
  }

  [Fact]
  public async Task NestedItems_GetPathsAndPositions()
  {
    ApiClient admin = await this.AdminAsync();
    int menuId = await this.CreateMenuAsync(admin, 3);
    int destinations = await this.CreateItemAsync(admin, menuId, null, "Destinations");
    int contacts = await this.CreateItemAsync(admin, menuId, null, "Contacts");
    int mars = await this.CreateItemAsync(admin, menuId, destinations, "Mars");
    int olympusMons = await this.CreateItemAsync(admin, menuId, mars, "Olympus Mons");
    Dictionary<int, (string Path, int Position)> items = await this.Factory.WithDbAsync(db => db.Set<Content.Data.Entities.MenuItem>()
      .Where(mi => mi.MenuId == menuId)
      .ToDictionaryAsync(mi => mi.Id, mi => (mi.Path, mi.Position), TestContext.Current.CancellationToken));

    Assert.Equal("/", items[destinations].Path);
    Assert.Equal($"/{destinations}/", items[mars].Path);
    Assert.Equal($"/{destinations}/{mars}/", items[olympusMons].Path);
    Assert.True(items[destinations].Position < items[contacts].Position);
  }

  [Fact]
  public async Task ParentFromOtherMenuOrTooDeep_Returns400()
  {
    ApiClient admin = await this.AdminAsync();
    int menuId = await this.CreateMenuAsync(admin, 2);
    int otherMenuId = await this.CreateMenuAsync(admin, 2);
    int destinations = await this.CreateItemAsync(admin, menuId, null, "Destinations");
    int mars = await this.CreateItemAsync(admin, menuId, destinations, "Mars");

    Assert.Equal(HttpStatusCode.BadRequest, (await admin.PostAsync("/api/v1/menu-items", Item(otherMenuId, destinations, "Venus"))).StatusCode);
    Assert.Equal(HttpStatusCode.BadRequest, (await admin.PostAsync("/api/v1/menu-items", Item(menuId, mars, "Olympus Mons"))).StatusCode);
  }

  [Fact]
  public async Task DeleteItemOrMenu_DeletesSubtree()
  {
    ApiClient admin = await this.AdminAsync();
    int menuId = await this.CreateMenuAsync(admin, 3);
    int destinations = await this.CreateItemAsync(admin, menuId, null, "Destinations");
    int mars = await this.CreateItemAsync(admin, menuId, destinations, "Mars");

    await this.CreateItemAsync(admin, menuId, mars, "Olympus Mons");

    int contacts = await this.CreateItemAsync(admin, menuId, null, "Contacts");

    Assert.Equal(HttpStatusCode.NoContent, (await admin.DeleteAsync($"/api/v1/menu-items/{destinations}")).StatusCode);
    Assert.Equal([contacts], await this.Factory.WithDbAsync(db => db.Set<Content.Data.Entities.MenuItem>().Where(mi => mi.MenuId == menuId).Select(mi => mi.Id).ToListAsync(TestContext.Current.CancellationToken)));
    Assert.Equal(HttpStatusCode.NoContent, (await admin.DeleteAsync($"/api/v1/menus/{menuId}")).StatusCode);
    Assert.False(await this.Factory.WithDbAsync(db => db.Set<Content.Data.Entities.MenuItem>().AnyAsync(mi => mi.MenuId == menuId, TestContext.Current.CancellationToken)));
  }

  [Fact]
  public async Task Localizations_KeptWithoutThemAndReplacedWithThem()
  {
    ApiClient admin = await this.AdminAsync();

    await new ContentBuilder(admin).EnsureCultureAsync("uk", "Ukrainian");

    int menuId = await this.CreateMenuAsync(admin, 1);
    int id = await this.CreateItemAsync(admin, menuId, null, "Home");

    await admin.PutAsync("/api/v1/menu-items", new { id, menu = new { id = menuId }, url = "/changed" });
    Assert.Equal(["Home"], await this.GetNamesAsync(id));

    await admin.PutAsync("/api/v1/menu-items", new { id, menu = new { id = menuId }, url = "/changed", localizedMenuItems = new[] { new { culture = new { id = "uk" }, name = "Головна" } } });
    Assert.Equal(["Головна"], await this.GetNamesAsync(id));
  }

  [Fact]
  public async Task Form_LocalizationsAndRedirectUrl_AreKeptWithoutThemAndReplacedWithThem()
  {
    ApiClient admin = await this.AdminAsync();

    await new ContentBuilder(admin).EnsureCultureAsync("uk", "Ukrainian");

    string code = Unique("Form");
    int id = (await admin.PostJsonAsync("/api/v1/forms", new {
      code,
      name = "Book a flight",
      redirectUrl = "/see-you-in-orbit",
      localizedForms = new[] { new { culture = new { id = "en" }, submitButtonTitle = "Book a seat" } }
    }))["id"]!.GetValue<int>();

    // The localizations are kept if they aren't sent.
    await admin.PutAsync("/api/v1/forms", new { id, code, name = "Book a flight to Mars", redirectUrl = "/see-you-on-mars" });

    JsonNode form = await admin.GetJsonAsync($"/api/v1/forms/{id}?include=localizedForms");

    Assert.Equal("/see-you-on-mars", form["redirectUrl"]!.GetValue<string>());
    Assert.Equal("Book a seat", form["localizedForms"]![0]!["submitButtonTitle"]!.GetValue<string>());

    // They are replaced if they are sent.
    await admin.PutAsync("/api/v1/forms", new { id, code, name = "Book a flight to Mars", localizedForms = new[] { new { culture = new { id = "uk" }, submitButtonTitle = "Забронювати місце" } } });

    JsonArray localizedForms = (await admin.GetJsonAsync($"/api/v1/forms/{id}?include=localizedForms"))["localizedForms"]!.AsArray();

    Assert.Equal(["uk"], localizedForms.Select(lf => lf!["culture"]!["id"]!.GetValue<string>()));
  }

  [Fact]
  public async Task Form_WithFieldsAndOptions_IsReadWhole()
  {
    ApiClient admin = await this.AdminAsync();
    JsonArray fieldTypes = (await admin.GetJsonAsync("/api/v1/field-types")).AsArray();
    int formId = (await admin.PostJsonAsync("/api/v1/forms", new { code = Unique("Form"), name = "Book a flight" }))["id"]!.GetValue<int>();

    foreach (JsonNode? fieldType in fieldTypes)
    {
      string typeId = fieldType!["id"]!.GetValue<string>();
      int fieldId = (await admin.PostJsonAsync("/api/v1/fields", new {
        form = new { id = formId },
        code = Unique("field"),
        fieldType = new { id = typeId },
        isRequired = true,
        localizedFields = new[] { new { culture = new { id = "en" }, name = typeId } }
      }))["id"]!.GetValue<int>();

      await admin.PostJsonAsync("/api/v1/field-options", new { field = new { id = fieldId }, localizedFieldOptions = new[] { new { culture = new { id = "en" }, value = "Window seat" } } });
    }

    JsonNode form = await admin.GetJsonAsync($"/api/v1/forms/{formId}?include=fields.localizedFields,fields.fieldOptions.localizedFieldOptions,fields.fieldType");
    JsonArray fields = form["fields"]!.AsArray();

    Assert.NotEmpty(fieldTypes);
    Assert.Equal(fieldTypes.Count, fields.Count);
    Assert.All(fields, f => Assert.Equal("Window seat", f!["fieldOptions"]![0]!["localizedFieldOptions"]![0]!["value"]!.GetValue<string>()));
  }

  [Fact]
  public async Task FieldCodes_AreUniqueInFormAndDeletedWithIt()
  {
    ApiClient admin = await this.AdminAsync();
    string fieldTypeId = (await admin.GetJsonAsync("/api/v1/field-types"))[0]!["id"]!.GetValue<string>();
    int formId = (await admin.PostJsonAsync("/api/v1/forms", new { code = Unique("Form"), name = "Book a flight" }))["id"]!.GetValue<int>();
    int otherFormId = (await admin.PostJsonAsync("/api/v1/forms", new { code = Unique("Form"), name = "Book a hotel on the Moon" }))["id"]!.GetValue<int>();
    int fieldId = (await admin.PostJsonAsync("/api/v1/fields", Field(formId, fieldTypeId, "email")))["id"]!.GetValue<int>();

    await admin.PostJsonAsync("/api/v1/field-options", new { field = new { id = fieldId } });
    Assert.Equal(HttpStatusCode.BadRequest, (await admin.PostAsync("/api/v1/fields", Field(formId, fieldTypeId, "email"))).StatusCode);
    Assert.Equal(HttpStatusCode.Created, (await admin.PostAsync("/api/v1/fields", Field(otherFormId, fieldTypeId, "email"))).StatusCode);
    Assert.Equal(HttpStatusCode.NoContent, (await admin.DeleteAsync($"/api/v1/forms/{formId}")).StatusCode);
    Assert.False(await this.Factory.WithDbAsync(db => db.Set<Content.Data.Entities.FieldOption>().AnyAsync(fo => fo.FieldId == fieldId, TestContext.Current.CancellationToken)));
  }

  private async Task<int> CreateMenuAsync(ApiClient admin, int maxDepth)
  {
    return (await admin.PostJsonAsync("/api/v1/menus", new { code = Unique("Menu"), name = "Main menu", maxDepth }))["id"]!.GetValue<int>();
  }

  private async Task<int> CreateItemAsync(ApiClient admin, int menuId, int? parentId, string name)
  {
    return (await admin.PostJsonAsync("/api/v1/menu-items", Item(menuId, parentId, name)))["id"]!.GetValue<int>();
  }

  private Task<List<string>> GetNamesAsync(int menuItemId)
  {
    return this.Factory.WithDbAsync(db => db.Set<Content.Data.Entities.LocalizedMenuItem>().Where(lmi => lmi.MenuItemId == menuItemId).Select(lmi => lmi.Name).ToListAsync(TestContext.Current.CancellationToken));
  }

  private static object Item(int menuId, int? parentId, string name)
  {
    return new {
      menu = new { id = menuId },
      parent = parentId == null ? null : new { id = parentId.Value },
      url = "/" + name.ToLowerInvariant().Replace(' ', '-'),
      localizedMenuItems = new[] { new { culture = new { id = "en" }, name } }
    };
  }

  private static object Field(int formId, string fieldTypeId, string code)
  {
    return new { form = new { id = formId }, code, fieldType = new { id = fieldTypeId } };
  }
}
