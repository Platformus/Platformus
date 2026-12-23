# Getting menus and forms

A frontend on another platform gets the [menus](../content/menus.md) and the [forms](../content/forms.md) by the API,
renders them its own way, and submits the forms to the API too.

## Access

Unlike the objects of the classes, the menus and the forms are opened to the visitors in the code of the application, by
extending their policies:

```csharp
builder.Services.AddAuthorization(options => options.ExtendPolicies(
  [
    PlatformusPolicies.Of<Menu>(HttpMethod.Get), PlatformusPolicies.Of<MenuItem>(HttpMethod.Get),
    PlatformusPolicies.Of<Form>(HttpMethod.Get), PlatformusPolicies.Of<Field>(HttpMethod.Get),
    PlatformusPolicies.Of<FieldOption>(HttpMethod.Get)
  ],
  p => p.RequireAssertion(_ => true)
));
```

The types are the DTOs of `Platformus.Content.Api.Dto`, and `HttpMethod` is the one of
`Magicalizer.Api.Dto.Abstractions`. Submitting a form needs no access.

## A menu

The items of a menu are got by its code, in their order, with their names:

```http
GET /api/v1/menu-items?menu.code.equals=Main&sort=position&include=localizedmenuitems
```

```json
[
  {
    "id": 1,
    "menu": { "id": 1 },
    "parent": null,
    "url": "/blog",
    "position": 1,
    "localizedMenuItems": [
      { "culture": { "id": "en" }, "name": "Blog" },
      { "culture": { "id": "uk" }, "name": "Блог" }
    ]
  }
]
```

The empty properties are left out here. The items are a flat list, `parent.id` makes a tree of them:

```js
const getItems = (items, culture, parentId = null) =>
  items.filter(i => (i.parent?.id ?? null) === parentId).map(i => ({
    url: i.url,
    name: i.localizedMenuItems.find(l => l.culture.id === culture)?.name,
    items: getItems(items, culture, i.id)
  }));
```

## A form

A form with its fields, their options, and all the names is one request:

```http
GET /api/v1/forms?code.equals=Feedback&include=localizedforms,fields.localizedfields,fields.fieldoptions.localizedfieldoptions
```

```json
[
  {
    "id": 1,
    "code": "Feedback",
    "redirectUrl": null,
    "localizedForms": [{ "culture": { "id": "en" }, "submitButtonTitle": "Send" }],
    "fields": [
      {
        "id": 1,
        "code": "Name",
        "fieldType": { "id": "textBox" },
        "isRequired": true,
        "position": 1,
        "localizedFields": [{ "culture": { "id": "en" }, "name": "Name" }],
        "fieldOptions": []
      }
    ]
  }
]
```

The IDs of the field types are in [Forms](../content/forms.md#the-fields).

## Submitting a form

The submission is `multipart/form-data` (or `application/x-www-form-urlencoded` without files), with the code of the
form in `_form` and the values by the codes of the fields:

```console
curl -i https://www.example.com/api/v1/form-submissions \
  -F _form=Feedback -F Name=Neil -F Email=neil@example.com -F "Message=One small step"
```

| Response | What it means |
|---|---|
| `204 No Content` | The form is submitted, and all the handlers are done |
| `400 Bad Request` | A value or a file is invalid, the errors are by the codes of the fields |
| `404 Not Found` | There is no form with this code, or it has no handlers |

```json
{
  "title": "One or more validation errors occurred.",
  "status": 400,
  "errors": {
    "Name": ["The value is required."],
    "Email": ["The value is required."]
  }
}
```

In the browser:

```js
form.addEventListener('submit', async event => {
  event.preventDefault();

  const response = await fetch(`${apiUrl}/api/v1/form-submissions`, { method: 'POST', body: new FormData(form) });

  if (response.ok) showSuccess();
  else if (response.status === 400) showErrors((await response.json()).errors);
});
```

- Add a hidden `_honeypot` field to the form: only a bot fills it in, and such a submission is `204` but isn’t handled.
- A checkbox is `true` or `false`.
- The value of a captcha field is the token its script gives.
- A site on another domain needs [CORS](authentication.md#cors).

## See also

- [Forms](../content/forms.md), the fields, the handlers, and the captcha
- [Form handlers](../extending/form-handlers.md)
- [Permissions](../access/permissions.md#opening-the-api-to-others)
