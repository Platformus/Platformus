# Components

The components of `Platformus.Core.Admin.Components`, the same ones the pages of Platformus are made of. They are built
on Bootstrap, so its classes work in your markup too.

## Structure of a page

| Component | What it is | Main parameters |
|---|---|---|
| `Heading` | A heading with the actions on the right | `Text`, `Level`, `Icon`, `ContextActions` |
| `Breadcrumb` | The path to the page | `Items` |
| `LoadingContent` | A spinner until the content is loaded | `IsLoaded` |
| `NothingFound` | The text of an empty list | |
| `Alert` | A message in the page | `Type` |
| `Hint` | A gray explanation | |
| `Badge` | A status | `Type` (`Default`, `Primary`, `Success`, `Warning`, `Danger`), `IsPill` |
| `CodeBlock` | A block of code | `Code` |

## Buttons

| Component | What it is | Main parameters |
|---|---|---|
| `CreateActionButton`, `EditActionButton`, `DeleteActionButton` | The usual actions of a page or a row | `Url` or `OnClick`, `Size`, `IsIconOnly` |
| `ActionButton` | An action of your own, with an icon | `Icon`, `Text`, `Color`, `Size`, `IsIconOnly`, `Url`, `IsExternal`, `OnClick` |
| `Button` | A button without an icon | `Text`, `Color`, `Size`, `IsSubmit`, `IsDisabled`, `Url`, `OnClick` |
| `Buttons` | A row of buttons | `Size`, `IsAlignedRight` |
| `SaveButton`, `CancelButton` | The buttons of a form | `Url` (cancel) |

## Lists

| Component | What it is | Main parameters |
|---|---|---|
| `Table`, `TableColumn` | A list with the sorting and the paging | See [Admin lists](lists.md) |
| `ButtonsTableColumn` | The column with the buttons of a row | |
| `CompactTable` | A small table inside a page | `TableHeader`, `TableBody`, `IsEmpty` |
| `ListCard`, `ListItem`, `QuoteListItem` | A card with a list, e.g. of a widget | `Title`, `Icon`, `ViewAllUrl`, `IsLoaded`, `IsEmpty`; `Url`, `Title`, `Text`, `Aside` |
| `SortableList`, `SortableTableBody`, `SortableTree` | The lists sorted by dragging | `OnReorder` |
| `Pagination` | The pages, for a list without a table | `ActivePageNumber`, `TotalPages`, `OnPageChange` |

## Filters

| Component | What it is | Main parameters |
|---|---|---|
| `Filter` | The search and the panel of the filters | `SearchPropertyPath`, `SearchLabel` |
| `TextFilter`, `SelectFilter`, `DateRangeFilter`, `NumberRangeFilter` | A filter of the panel | `Label`, `FilteringPropertyPath` |
| `SearchField` | A search box of its own | `Value`, `OnSearch`, `Placeholder` |

## Fields

All of them have `id`, `DisplayName`, and `@bind-Value`, and show the validation errors.

| Component | The value | Main parameters |
|---|---|---|
| `TextField` | A text | `IsMultiline`, `Rows`, `Culture`, `HelpText`, `LabelHint` |
| `NumberField` | A number of any type | `TValue` |
| `CheckboxField` | A flag | `HelpText` |
| `DateField` | `DateTime?` | `Type` (a date, or a date and time) |
| `SelectField` with `SelectOption` | One of the options | `TValue` |
| `SegmentedField` with `SegmentedControlOption` | One of a few options, as a switch | `TValue` |
| `CheckboxListField` | Several of the options | `Options`, `Values` |
| `TinyMCEField` | An HTML | `Culture` |
| `IconField` | The name of a Bootstrap icon | |
| `SecretField` | A secret, hidden until it’s shown | |
| `ImageField`, `FileField` | The ID of a file | `File`, `Folder`, `AllowedExtensions` |
| `FileListField` | Several files | `Files`, `IsImage`, `Folder`, `AllowedExtensions` |
| `FolderField` | The ID of a folder | `HelpText` |
| `CultureSelector` | The culture of the localized fields | `Culture` |

`PageForm` wraps the fields, see [Admin forms](forms.md).

## Dialogs

| Component | What it is | Main parameters |
|---|---|---|
| `ConfirmDialog` | A question before an action. `DeleteAsync` of a page uses it | |
| `Dialog` | A dialog with your content | `Title`, `Footer`, `Size`, `IsCentered`, `IsScrollable` |
| `SidePanel` | A panel on the right side, e.g. with a small form | `Title`, `Header`, `Footer` |

## Files

| Component | What it is | Main parameters |
|---|---|---|
| `ImagePreview` | A small image | `File` |
| `FileLink` | A link to a file | `File` |
| `FileCard` | A card of a file or a folder | `File`, `Url`, `Actions` |
| `FileUploadButton` | A button that chooses the files of the computer | `OnUpload`, `Accept`, `IsMultiple` |

The parameters with their types are in the [API reference](xref:Platformus.Core.Admin.Components).

## See also

- [Admin lists](lists.md) and [Admin forms](forms.md), the components in use
- [Bootstrap](https://getbootstrap.com/docs/5.3/) and [Bootstrap Icons](https://icons.getbootstrap.com)
