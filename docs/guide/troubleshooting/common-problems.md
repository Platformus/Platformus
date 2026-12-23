# Common problems

The messages you can meet, with the causes and the fixes. Look at the log of the application first: Platformus logs by
the logging of ASP.NET Core, so the console shows it in the development.

## The application doesn’t start

### `AccessTokenGenerator:ServerKey must be at least 32 bytes long and secret`

The key that signs the tokens isn’t set. Generate it and keep it in the user secrets or an environment variable:

```console
openssl rand -base64 48
dotnet user-secrets set "AccessTokenGenerator:ServerKey" "..."
```

### `Account:Url must be the absolute URL of the admin panel`

The links of the emails lead there. Set it with the scheme: `https://www.example.com/admin`.

### `FileStorage:BaseUrl must be the absolute URL the files are delivered at`

The API returns the absolute URLs of the files. Set it with the scheme: `https://www.example.com/files`.

### `Images:Sizes must be like "w480", "h600", "w480-h360", or "w400-h400-contain"`

A preset is written another way (e.g. `480x360`), or is larger than `Images:MaxSize`, see
[Delivery and images](../files/delivery-and-images.md#presets-and-signatures).

### `Policy '...' is not found, so there is nothing to extend`

`ExtendPolicy` is called before the policy is registered. Call `AddAuthorization` with it after `AddPlatformus`. For the
policies of your own module, extend them after `AddCrudPolicies`.

### `DTO ... has no AuthorizedOnly attribute for the ... method`

`AddCrudPolicies` and `PlatformusPolicies.Of` take the names of the policies from the `[AuthorizedOnly]` attributes. Add
one for each method, see [Entities](../extending/entities.md#the-layers).

### `No Six Labors license found`

It’s a warning of a `Debug` build and an error of a `Release` one, when the project references ImageSharp (the library
that resizes the images) itself, or Platformus is built from the sources. Get a key at
[sixlabors.com](https://sixlabors.com/pricing/), and set it in the project (`SixLaborsLicenseKey`) or keep
`sixlabors.lic` next to it. The apps that use the packages of Platformus don’t need the key.

## Logging in

### `The email or password is invalid.`

The administrator is created once, from the `Installation:Administrator` section, when there are no users. Changing the
password there later does nothing. In the development, delete the database to start again; otherwise, use
**Reset password** on the login page.

### There is no administrator

The log of the first start tells the reason:

| Message | What to do |
|---|---|
| There are no users. Set Installation:Administrator:Email and … Password in the configuration to create the administrator. | Set both |
| The administrator isn't created: … must be at least 8 characters long. | Set a longer password |

Check also that `InstallPlatformusAsync` is called after the database is created.

### The email with the link doesn’t come

The [SMTP settings](../access/login-and-accounts.md#emails) aren’t set or are wrong, the log has the error. The page
says that the email is sent anyway, so nobody can find out which emails are registered.

### All the users are logged out after a deployment

`AccessTokenGenerator:ServerKey` is different. Keep the same key for all the deployments and all the servers.

## The admin panel

### It’s blank, or loads endlessly

Open the console of the browser (F12). A `404` for `_framework/...` usually means that the server project doesn’t
reference the admin one, or `UsePlatformusAdmin` isn’t called. After an update, reload the page bypassing the cache
(Ctrl+F5).

### A section, a page, or a menu item isn’t there

The user has no permission for it. After changing a role, the user gets the new permissions with the next token, in 15
minutes or after logging in again. For your own section, check that the module is added in `Program.cs` of the admin
panel, and that the administrators got the permission in the [seed data](../access/permissions.md#your-own-permissions).

### `The AuthorizationPolicy named: '...' was not found.`

The policy is registered on the server only. Add it to the admin module by `AddPermissionPolicies`, see
[Permissions](../access/permissions.md#your-own-permissions).

## The API

### `401 Unauthorized` for a public site

The GET method of the class isn’t open: choose **Anyone** on its page, see [Classes](../content/classes.md#the-api). The
menus and the forms are opened [in the code](../http-api/menus-and-forms.md#access).

### `401 Unauthorized` with a valid token

A policy of your own has no scheme of Platformus, so the token isn’t read. Add
`AddAuthenticationSchemes(AuthenticationSchemes.Platformus)`, or use `AddPermissionPolicy`.

### `403 Forbidden` with `include`

The class of the included objects isn’t open to the user. Open its GET method too.

### `404 Not Found` for `PATCH`

The content type must be `application/json-patch+json`.

### `The value is required.`, though the value is sent

The member is localizable and required, and the site has several cultures: the values are needed in all of them. Send
them with `culture=*`, see [Creating and changing objects](../http-api/writing-objects.md#create).

### Your own entity is `404 Not Found`

Magicalizer didn’t find its DTO. Check that the DTO has `[Magicalized("/api/v1/...")]`, its assembly is in
[`Assemblies`](../extending/modules.md) of the module, and the module is added. The log of the start lists the DTOs with
their addresses, and explains the skipped ones, see
[Startup diagnostics](https://docs.magicalizer.net/guide/troubleshooting/startup-diagnostics.html).

### The browser blocks the request by CORS

The site is on another domain, see [CORS](../http-api/authentication.md#cors).

## The website

### `The class '...' has no template, the view '~/Views/....cshtml' must be added.`

The object has a URL, so it’s a page, but there is no view named by the code of its class. Add it, or put the class into
`Website:ExcludedClasses` if its objects aren’t pages.

### `The model of the template '...' must be a class with a parameterless constructor`

The type of `@model` is an interface, an abstract class, or a class (a record) that can’t be created without parameters.

### A page is 404

- The object is a draft: publish it.
- The URL of the page differs from the one of the object (e.g. the object has `/en/about`, and must have `/about`).
- `MapPlatformusWebsite` isn’t called.

### A property of the view model is empty

Its name doesn’t match the code of the member, or the value isn’t set in the current culture. The case doesn’t matter.

### The old content is shown

The caches are cleared by the events of the changes, so something changed the data bypassing them:

- a change right in the database, or by a query of the `DbContext`: use the [services](../extending/services.md), or
  publish an event;
- your own entity, whose service isn’t derived from
  [`EventPublishingService`](../events/events.md#the-events-of-your-own-entities);
- another server or another process (e.g. an import): each one clears its own cache, see
  [Several servers](../configuration/deployment.md#several-servers).

Otherwise, the change appears when the cache expires, in 10 minutes by default.

## Forms, files, and webhooks

### A form is `404 Not Found`

There is no form with the code in `_form`, or it has no handlers. Add a [handler](../content/forms.md#the-handlers).

### `Forms:CaptchaHostnames must be set to check the captcha fields.`

Set the hosts of the site, see [Captcha](../content/forms.md#captcha). In the development, add `localhost`.

### An image is `400 Bad Request`

The size isn’t one of the presets, and the URL isn’t signed. Add it to `Images:Sizes`, or use the image tag helper, see
[Delivery and images](../files/delivery-and-images.md#presets-and-signatures).

### The images have a wrong address

`FileStorage:BaseUrl` is another host or port. In the development, it’s the address of the application
(`https://localhost:5001/files`).

### An upload fails with `413` or an empty error

The web server or the proxy has a smaller limit than `FileStorage:MaxFileSize`, see
[Storage](../files/storage.md#upload-limits).

### A webhook doesn’t come

Look for “The request wasn't sent to …” in the log. If there is nothing, the change publishes no event: see
[which ones do](../events/events.md#the-events).

### `The current transaction isn't started by InTransactionAsync`

An event is published inside a transaction started by `BeginTransactionAsync`. Use
[`InTransactionAsync`](../events/events.md#transactions).

## Still stuck?

See the [FAQ](faq.md) and the [issues](https://github.com/Platformus/Platformus/issues), and open a new one with the
version, the log, and the steps, see [Contributing](../about/contributing.md#reporting-a-problem).
