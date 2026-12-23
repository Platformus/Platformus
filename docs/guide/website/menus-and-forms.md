# Showing menus and forms

The [menus](../content/menus.md) and the [forms](../content/forms.md) made in the admin panel are rendered by two view
components, with plain markup that you style or replace.

The tag helpers and the view components are added in `_ViewImports.cshtml`:

```cshtml
@addTagHelper *, Microsoft.AspNetCore.Mvc.TagHelpers
@addTagHelper *, Platformus.Website
```

## A menu

```cshtml
<vc:menu code="Main" additional-css-class="header__menu" />
```

It’s rendered as the nested blocks of the links with the BEM classes, so each level can be styled:

| Class | What it is |
|---|---|
| `menu` (with `additional-css-class`) | The menu |
| `menu__items`, `menu__items-level-2`, … | The list of the items of a level |
| `menu__item`, `menu__item-level-2`, … | An item |
| `menu__item-name` | The link of an item |
| `menu__item--active` | The item of the current page and its ancestors (e.g. to highlight the section) |

The URLs get the culture if the URLs of the site start with it (e.g. `/uk/about`). Nothing is rendered if there is no
such menu.

## Your own markup of a menu

The markup is replaced by the views of the application at the same paths:

- `Views/Shared/Components/Menu/Default.cshtml`: the menu, `MenuViewModel` (`Code`, `AdditionalCssClass`, `MenuItems`).
- `Views/Shared/_MenuItem.cshtml`: an item with its nested ones, `MenuItemViewModel` (`Name`, `Url`, `IsActive`,
  `Level`, `MenuItems`).

E.g. the main menu as a Bootstrap navbar:

```cshtml
@using Platformus.Website.Menus
@model MenuViewModel

<ul class="navbar-nav @Model.AdditionalCssClass">
  @foreach (MenuItemViewModel item in Model.MenuItems)
  {
    <li class="nav-item">
      <a class="nav-link @(item.IsActive ? "active" : null)" href="@item.Url" aria-current="@(item.IsActive ? "page" : null)">@item.Name</a>
    </li>
  }
</ul>
```

![The main menu in the header of the site](../../images/screenshots/website-menu.png)

## A form

```cshtml
<vc:form code="Feedback" additional-css-class="contacts__form" />
```

The form works without JavaScript: it’s posted to `/form-submissions`, then the visitor is redirected to the URL of the
form if it’s set (e.g. `/thank-you`), or returns to the page. If there are errors, the form shows the entered values
with the errors next to the fields.

![A form with an error on the website](../../images/screenshots/website-form.png)

| Class | What it is |
|---|---|
| `form` (with `additional-css-class`) | The form |
| `form__field`, `field--invalid` | A field, and a field with an error |
| `field__label`, `field__text-box`, `field__text-area`, … | The label and the input |
| `field__error` | The error |
| `form__buttons`, `buttons__button` | The button |

## Your own markup of a form

- `Views/Shared/Components/Form/Default.cshtml`: the form, `FormViewModel`.
- `Views/Shared/_Field.cshtml`: a field with its label and error, `FieldViewModel`.
- `Views/Shared/_TextBox.cshtml`, `_TextArea.cshtml`, …: the input of each field type, named by its ID.

> [!WARNING]
> Keep the hidden fields `_form`, `_origin`, and `_honeypot` in your own view of the form: the submission is found by
> them, returned to the page, and protected from the bots.

## See also

- [Menus](../content/menus.md) and [Forms](../content/forms.md) in the admin panel
- [Comments of the visitors](../recipes/comments.md)
- [Multilingual sites](multilingual-sites.md)
