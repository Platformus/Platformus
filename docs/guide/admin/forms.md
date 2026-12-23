# Admin forms

A form creates and edits an item. `PageForm` checks it by the validators of the DTO, and shows the errors next to the
fields.

## A form page

One page usually serves both addresses:

[!code-cshtml[](../../samples/Bookings/MyWebsite.Admin/Pages/CreateOrEditBookingPage.razor)]

![The form of a booking](../../images/screenshots/admin-booking-form.png)

Each field has an `id`, a `DisplayName` (the label), and `@bind-Value`.

## Validation

The errors come from two places, and are shown the same way:

1. **In the browser**, before the request: the FluentValidation validator of the DTO. Register the validators in the
   [admin module](../extending/modules.md#an-admin-module) by `AddValidatorsFromAssemblyContaining`.
2. **On the server**: the same validator, and the `ValidationException` of your
   [services](../extending/services.md#errors). The errors with the names of the properties are next to their fields,
   the others are in a message.

## Localized values

The localized values of an entity are the rows by culture (e.g. `LocalizedProduct`). `CultureSelector` switches the
culture of the fields with a `Culture`:

```razor
<Heading Text="Edit product">
  <ContextActions>
    <CultureSelector @bind-Culture="Culture" />
  </ContextActions>
</Heading>
<PageForm Model="Product" OnValidSubmit="OnValidSubmit">
  <TextField id="name" DisplayName="Name" Culture="Culture" @bind-Value="Product.Localized(Culture.Id!).Name" />
  <TinyMCEField id="description" DisplayName="Description" Culture="Culture" @bind-Value="Product.Localized(Culture.Id!).Description" />
</PageForm>
```

`Localized` is a method of your DTO: it returns the row of the culture, and adds it if there is none yet. See the
[Ecommerce](../samples/ecommerce.md) sample.

## Files and images

```razor
<ImageField id="photo" DisplayName="Photo" Folder="products" @bind-Value="Product.PhotoId" @bind-File="Product.Photo" />
<FileField id="manual" DisplayName="Manual" AllowedExtensions="@(["pdf"])" Folder="manuals" @bind-Value="Product.ManualId" @bind-File="Product.Manual" />
```

The user chooses a file from the file manager or uploads a new one into `Folder`. `Value` is the ID of the file, and
`File` is the file itself for the preview, so load it with the item (`include=photo`). `FileListField` is for several
files.

## Relations

A short list of the related items is a `SelectField`:

```razor
<SelectField TValue="int?" id="category" DisplayName="Category" @bind-Value="CategoryId">
  @foreach (Category category in Categories)
  {
    <SelectOption Value="category.Id" Text="@category.Name" />
  }
</SelectField>
```

## Dates

The API works in UTC, and the form shows the local time of the browser. Convert the value in a property of the page, as
`Date` of the example above, and choose the editor by `Type`: `InputDateType.Date` or `InputDateType.DateTimeLocal`.

## The rich text editor

`TinyMCEField` is configured for the whole admin panel, in its `Program.cs`:

```csharp
builder.Services.Configure<TinyMCEOptions>(options => {
  options.ScriptSrc = "/tinymce/tinymce.min.js";
  options.Configuration["height"] = 500;
});
```

> [!NOTE]
> The HTML of the objects is sanitized by Platformus when it’s saved. The HTML of your own entities isn’t: sanitize it
> in the service by `HtmlValueSanitizer`.

## See also

- [Components](components.md), all the fields
- [Services](../extending/services.md#errors), the errors of the server
- [Managing files](../http-api/files.md)
