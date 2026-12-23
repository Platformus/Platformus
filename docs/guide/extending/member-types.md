# Your own member types

The built-in member types cover the usual values (see [Member types](../content/member-types.md)). A module adds its
own: a rating, a color, a phone number, a set of coordinates. The editors then choose it for the members of the
classes, as any other type.

![The rating of a review](../../images/screenshots/admin-review-rating.png)

## The type

A type is a class derived from `MemberType` (or from a built-in type, to reuse how its values are stored, filtered, and
sorted) and its instance with the ID, the name, the controls of the admin panel, and the parameters:

```csharp
// A rating from 1 to 5 stars, stored as an integer, so the objects are filtered and sorted by it.
public class RatingMemberType : IntegerMemberType
{
  public const int MaxRating = 5;

  public override PropertyValueError? Validate(object? value, string? parameters)
  {
    PropertyValueError? error = base.Validate(value, parameters);

    if (error != null || value is not decimal rating)
      return error;

    if (rating < 1)
      return new PropertyValueError(PropertyValueError.MinValue, 1);

    return rating > MaxRating ? new PropertyValueError(PropertyValueError.MaxValue, MaxRating) : null;
  }
}
```

```csharp
public static class EcommerceMemberTypes
{
  public const string Rating = "rating";

  public static IReadOnlyList<MemberType> All { get; } = [
    new RatingMemberType {
      Id = Rating,
      Name = "Rating",
      Position = 100,
      EditorId = Rating,
      ViewerId = Rating,
      PreviewerId = Rating,
      Parameters = [MemberTypeParameters.IsRequiredParameter]
    }
  ];
}
```

The types live in the code, and the members refer to them by their IDs. They are in a shared project (e.g.
`Ecommerce.Shared`), as both the server and the admin panel need them: the server checks, reads, and writes the values,
the admin panel shows them. So both modules add them:

```csharp
public class EcommerceModule : PlatformusContentModule
{
  public override IEnumerable<MemberType> MemberTypes => EcommerceMemberTypes.All;
}

public class EcommerceAdminModule : PlatformusContentAdminModule
{
  public override IEnumerable<MemberType> MemberTypes => EcommerceMemberTypes.All;
}
```

## What a type decides

| Member | What it decides |
|---|---|
| `ValueKind` | Where the values are stored: a flag, an integer, a decimal, a text, a date, a file, or a related object |
| `CanBeLocalizable`, `CanBeMultiple`, `CanBeTitle` | What the members of the type can be |
| `IsFilterable`, `IsSortable` | Whether the objects are filtered and sorted by the values |
| `Parameters` | The parameters of the members (e.g. required, max length) |
| `TryRead`, `Write` | How the values are read from and written to the JSON of the API |
| `TryParse` | How the values of the form fields are parsed (e.g. by the object form handler) |
| `Validate` | How the values are checked by the parameters |

## The controls

A type has three controls in the admin panel, Blazor components of the admin module marked by the ID:

| Control | Where it’s shown | Base class and attribute |
|---|---|---|
| Editor | The form of an object | `MemberValueEditorBase`, `[MemberValueEditor("rating")]` |
| Viewer | The page of an object | `MemberValueViewerBase`, `[MemberValueViewer("rating")]` |
| Previewer | The column of the list of the objects | `MemberValuePreviewerBase`, `[MemberValuePreviewer("rating")]` |

```razor
@inherits MemberValueEditorBase
@attribute [MemberValueEditor(EcommerceMemberTypes.Rating)]

<div class="mb-3">
  <label class="form-label" for="@FieldId">@Member.Name</label>
  <div class="d-flex gap-1 fs-4" id="@FieldId">
    @for (int star = 1; star <= RatingMemberType.MaxRating; star++)
    {
      int rating = star;
      <button class="btn btn-link p-0 lh-1 text-warning" type="button" @onclick="() => Value.DecimalValue = rating">
        <i class="bi @(rating <= Value.DecimalValue ? "bi-star-fill" : "bi-star")"></i>
      </button>
    }
  </div>
  <ValidationMessage class="invalid-feedback d-block" For="() => Value.DecimalValue" />
</div>
```

The editor changes the value, and the form checks and saves it. A type can also use the built-in controls (e.g.
`MemberValueEditors.TextBox`), if only its checks differ.

## See also

- [Member types](../content/member-types.md), the built-in ones
- [Modules](modules.md)
- [Ecommerce](../samples/ecommerce.md), the sample with the rating
