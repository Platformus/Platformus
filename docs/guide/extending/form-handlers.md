# Form handlers

A form handler does something with the submissions of the [forms](../content/forms.md). Two are built in, an email and a
new object, and your own ones (a CRM, a messenger, an order) are C# classes that the editors choose in the admin panel
as the built-in ones.

## Writing a handler

A handler implements `IFormHandler`. This one posts the values to a URL, set for each form:

[!code-csharp[](../../samples/Recipes/FormHandlers/HttpFormHandler.cs)]

It’s registered as a service, here with an HTTP client:

[!code-csharp[](../../samples/Recipes/Program.cs#FormHandler)]

A handler without a client is registered as `builder.Services.AddScoped<IFormHandler, MyFormHandler>()`. That’s all:
it’s in the list of the handlers of a form.

| Member | What it is |
|---|---|
| `Name` | The name in the admin panel |
| `Parameters` | The parameters the editors fill in, the same handler has other ones in each form |
| `GetParameterErrors` | Checks the parameters when the handler is saved in the admin panel |
| `HandleAsync` | Handles a submission |

> [!WARNING]
> A form refers to a handler by the full name of its class. If you rename the class or its namespace, choose the handler
> in the forms again.

## The parameters

A parameter has a code, a name, and an editor:

| Editor | The value |
|---|---|
| `textBox` | A text, `JsonParameters.GetString(parameters, "url")` |
| `checkbox` | A flag, `JsonParameters.GetBoolean(parameters, "isPublished")` |
| `classSelect` | The ID of a class, `JsonParameters.GetInteger(parameters, "class")` |

Don’t put the secrets (e.g. the token of a CRM) there: anyone who manages the content sees them. Read them from the
configuration.

## The submission

| Member | What it is |
|---|---|
| `Form` | The form with its fields and their names in each culture |
| `Values` | The values by the codes of the fields. The empty ones are skipped, a checkbox is `true` or `false` |
| `Files` | The uploaded files: the name, the content type, the size, and `OpenReadStream` |

The submission is already checked: the required values, the options, the files, and the captcha. To report an error of
your own, throw a `ValidationException` with the code of the field, and the visitor sees it next to the field:

```csharp
throw new ValidationException([new ValidationFailure("Phone", "The phone isn't in our area.")]);
```

The handlers of a form run one by one within the request, in the order set in the admin panel. An exception stops them,
and the visitor gets an error, though the previous handlers are done already. So put the ones that check something
first, and queue the slow work.

## See also

- [Comments of the visitors](../recipes/comments.md), a handler that creates an object
- [Forms](../content/forms.md)
- [Services](services.md)
