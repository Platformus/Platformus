# Admin lists

A list has the columns, the search, the filters, the sorting, the paging, and the actions with the items. All of them
are components, and the page only loads the items and describes the columns.

## A list page

[!code-cshtml[](../../samples/Bookings/MyWebsite.Admin/Pages/BookingsPage.razor)]

`ListPageBase<TKey, TDto, TFilter>` keeps the sorting, the page, and the filters in the address of the page. So a list
can be bookmarked or shared, and the **Back** button returns to the same place.

| Member | What it is |
|---|---|
| `Sort`, `Offset`, `Limit` | The sorting and the paging of the address, passed to the API |
| `FilterMapper.Map<TFilter>()` | The filter of the address as your filter class |
| `ApiClient` | The client of the API of the DTO |
| `DeleteAsync(id)` | Deletes an item after the confirmation, and reloads the list |

The members of [`PageBase`](pages.md#pagebase) are there too.

## The columns

```razor
<Table TItem="Booking" Items="Bookings" Sort="-date" OnRowClick="OnRowClick">
  <TableColumns>
    <TableColumn Title="Date" SortingPropertyPath="date">
      <CellTemplate>@context.Date.ToLocalTime().ToString("g")</CellTemplate>
    </TableColumn>
  </TableColumns>
</Table>
```

- `SortingPropertyPath` is the `sort` of the API, a path too (`customer.name`). A column without it isn’t sorted.
- `Sort` of the table is the default sorting. Use the same one in `LoadAsync`.
- `OnRowClick` usually opens the item.
- `ButtonsTableColumn` is the last column, with the buttons.
- A related entity needs an inclusion: pass `[new InclusionBuilder<Booking>().Add(b => b.Customer).Build()]` to
  `GetAllAsync`.

## The filters

```razor
<Filter SearchPropertyPath="name" SearchLabel="Name">
  <TextFilter Label="Phone" FilteringPropertyPath="phone" />
  <DateRangeFilter Label="Date" FilteringPropertyPath="date" />
  <SelectFilter TValue="string" Label="Status" FilteringPropertyPath="isConfirmed">
    <SelectOption Value="@("true")" Text="Confirmed" />
    <SelectOption Value="@("false")" Text="New" />
  </SelectFilter>
</Filter>
```

`NumberRangeFilter` is for the numbers. The paths are the properties of the filter class. `SearchPropertyPath` is the
search box above the table (without it, there is no search), and the others are in the panel of the **Filter** button.

## Actions with several items

`IsSelectable` adds the checkboxes, and `BulkActions` the buttons for the selected items:

```razor
<Table TItem="Booking" Items="Bookings" IsSelectable="true">
  <BulkActions Context="selected">
    <DeleteActionButton Size="ButtonSize.Small" OnClick="() => DeleteAsync(selected, b => b.Id)" />
  </BulkActions>
  <TableColumns>
    ...
  </TableColumns>
</Table>
```

## Changing the order

`SortableList`, `SortableTableBody`, and `SortableTree` change the order of the items by dragging. `OnReorder` gets the
items in the new order, and the page saves their positions, e.g. by `PatchAsync`.

## See also

- [Admin pages](pages.md)
- [Components](components.md)
- [Filters](https://docs.magicalizer.net/guide/building-blocks/filters.html) of Magicalizer
