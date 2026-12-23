# Members

A member is a field of the objects of a class: a title, a price, a photo, a category. It has a type (see
[Member types](member-types.md)), which tells how its values are edited, stored, checked, filtered, and sorted, and the
parameters of the type (e.g. whether a value is required).

![The members of a class](../../images/screenshots/admin-class.png)

## The fields

| Field | Example | What it’s for |
|---|---|---|
| Name | Publication date | The label of the field in the form of an object and of the column in the list |
| Code | `PublicationDate` | The unique name of the member in the class, used in the code: the property of the view model, the key of the API in camel case (`publicationDate`), the sort and the filters |
| Type | Date | The kind of the values and the editor of the admin panel. It can’t be changed later |
| Localize | On | Whether the value differs per culture (see [Localization](localization.md)) |
| Use as object title | On | Whether the values name the objects (see below) |
| Show in table | On | Whether the list of the objects has a column of it |
| Use as filter | On | Whether the list of the objects can be filtered by it |
| Parameters | Required, max length 128 | The parameters of the type (see [Member types](member-types.md)) |

![The form of a member](../../images/screenshots/admin-member-form.png)

The members are in the order of their positions in the form of an object and in the list: drag them on the page of the
class to change it.

> [!NOTE]
> The codes `Id`, `ClassCode`, `IsPublished`, `Created`, and `Modified` are taken by the fields of the objects, so the
> members can’t have them.

## The title

The title of the objects is the member whose values name them: in the breadcrumbs of the admin panel, in the selectors
of the related objects, and in the lists of the relations. A class has one title at most, so marking another member as
the title unmarks the previous one.

Plain text and URL members can be the title, HTML, choices, numbers, dates, files, and relations can’t.

## The list of the objects

The list shows the columns of the members that are in the table, the filters of the filterable ones, and the search.
The lists are sorted by the columns of the members that can be sorted (the text, numbers, dates, choices, and URLs, but
not the members with several values).

![The list of the objects with a filter](../../images/screenshots/admin-objects-filter.png)

## Changing members

- **A new member** gets no values in the existing objects. A required one is required the next time an object is saved.
- **A new culture** makes the required localizable members required in it too, the next time an object is saved.
- **The type** can’t be changed, as the values are stored by it. Create another member and move the values instead.
- **The code** can be changed, but the views, the frontends, and the filters use it: change them together.
- **A deleted member** is deleted with its values in all the objects.

## See also

- [Member types](member-types.md)
- [Localization](localization.md)
- [Your own member types](../extending/member-types.md)
