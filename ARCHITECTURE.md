# Architecture

How Platformus is built: its modules, data, files, security, and caching. The code style and organization are described
in `CONVENTIONS.md`.

## Projects

Platformus is built on [Magicalizer](https://github.com/Magicalizer/Magicalizer), and the projects of a module follow
its layers (a module has the ones it needs):

| Project | Contents |
|---|---|
| `*.Api.Dto` | DTOs and their validators (the contract of the API) |
| `*.Api` | Module class, controllers, authentication and authorization, events, and caching |
| `*.Api.OpenApi` | OpenAPI description of the API |
| `*.Domain.Models` | Models |
| `*.Domain.Services` | Services of the models |
| `*.Data.Entities` | Entities and their filters |
| `*.Data` | Database context (the mapping of the entities), and in the core, the configuration provider of the database |
| `*.Shared` | Types shared by the module and its admin panel (e.g. the permissions and the member types) |
| `*.Admin` | Admin panel (Blazor WebAssembly) |

The other projects: `Platformus.Core.Admin.Hosting` (serves the admin panel), `Platformus.Files` (the file delivery),
`Platformus.FileStorage.*` (the file storages), `Platformus.Installation.*` (the installation: the first administrator),
and `Platformus.Website` (the website).

## Modules

The modules are registered in the order of their dependencies (Core, Files, Installation, Content, Website). A module
is described by its class (e.g. `ContentModule`, derived from `PlatformusModule`, or `PlatformusContentModule` if it
adds the member types): its assemblies and its services. The application adds the modules by
`services.AddPlatformus(p => p.AddModule<ContentModule>())`, the core one is always added.

The admin panel has the modules too (e.g. `ContentAdminModule`, derived from `PlatformusAdminModule`, or
`PlatformusContentAdminModule` if it adds the member types and their controls): their pages, the items of the
navigation menu, the widgets of the home page, and the services. The application adds them by
`services.AddPlatformusAdmin(p => p.AddModule<ContentAdminModule>())`, the core one is always added.

The file delivery isn't a module, the application adds it by `services.AddPlatformusFiles()` and
`app.MapPlatformusFiles()`. A separate application can deliver the files with the services of Platformus and their
database, as the files are found there.

## Sections and entities

The entities are grouped into the sections of the admin panel and the API. The sections: Objects, Menus, Forms, Files,
the sections of the application (e.g. Products), Access (Users, Roles), and Configuration (Classes, Cultures,
Configurations). The permissions: Content, Files, Access, DataModel, Configuration. Each module lists its own sections
and entities in this order (see `CONVENTIONS.md`).

| Section | Entities |
|---|---|
| Objects | Object, Property, LocalizedProperty |
| Menus | Menu, MenuItem, LocalizedMenuItem |
| Forms | Form, LocalizedForm, Field, LocalizedField, FieldOption, LocalizedFieldOption, FormHandler, FieldType |
| Files | File, LocalizedFile |
| Users | User, Credential, CredentialType, RefreshToken |
| Roles | Role, UserRole, Permission, RolePermission |
| Classes | Class, Member, ClassApiMethod |
| Cultures | Culture |
| Configurations | Configuration, Variable |

## Files

### URLs

A file is delivered by its ID and its current name, at the one absolute URL of the files (`FileStorage:BaseUrl`, it's
checked on start), e.g. "https://example.com/files/k3f9x2qa/red-sneakers.jpg". The ID is a random string of 8 lowercase
letters and digits (see `FileIds`), the name must be exactly the current one (otherwise it's 404), so a file has one
URL. The API returns it ready (the `url` of a file, see `FileUrlBuilder`), the clients don't build it (they only add
the image parameters, e.g. `file.GetImageUrl(64, 64)` in the admin panel). The MIME type of a file is detected once, by
the extension it's uploaded with (see `FileService`), the type sent by the browser is ignored.

### Storage and folders

The folders of the file manager exist only in the database, and the content of a file is in the storage by its own path
that never changes (the upload date, the ID, and the name it's uploaded with, see `File.StorageFilepath`), so the files
and folders are renamed and moved only in the database. A renamed file gets another URL, a moved one keeps it. The names
are unique in a folder: an uploaded file with a taken name gets a number (e.g. "photo-1.jpg"), and a file can't be
renamed to a taken name. It's checked by the code only (a unique index would work differently on the different
databases), so the concurrent uploads could rarely get the same name, which is harmless, as the URLs have the IDs.

The delivery reads the content by the path the file has in the storage, so a path from the client never reaches the
storage. It calls the storage only to read the content (one request to a cloud): the modification time is the upload
time, the type is in the database, and the content that is lost is found by reading it (it's 404).

### Temporary files

The files uploaded for an object (in the admin panel or with a form of the site) are temporary ones first: they are in
the hidden private ".temp" folder till the object is saved, then they are moved to the folder of their member (see
`MemberTypeParameters.Folder` and `Subfolder`). There are no folders inside it, the other files can't be moved there,
and it can't be changed (e.g. made public) or deleted, so a file is temporary only if it's right in it.
`FileCleanupService` deletes the ones that are left (of the objects that weren't saved) and the content in the storage
without the records soon after the start and then every hour.

### Private files

The private files (see `File.IsPrivate`) are protected only by the file delivery: it gives them only by the URLs with
the tokens (see `FileTokenService`, a token is valid only for the file it's issued for) the API returns to the ones who
can view the files (only with the permissions of the files, e.g. the content managers need them to choose and upload the
files of the objects), the others get only the IDs of the private files. The privacy of a folder is the default of the
new files and folders in it, and a folder that becomes private makes all its content private once (each file can be
made public then). A file becomes private or public at once, its URL stays the same (with the token when it's private),
as the delivery asks the database each time. So the storage must not be reachable another way (e.g. a public bucket, a
folder inside `wwwroot`, or a CDN that reads the storage directly), and a CDN in front of the delivery must keep the
query string in its cache keys.

### HTTP caching

A URL of a file always means the same content (the content of a file never changes, another file has another ID, and a
renamed one has another name), so a public file is cached for a year (`immutable`), and the private files are never
kept by the shared caches. A public file that becomes private (or is deleted or renamed) stays in the caches that
already have it (it could be downloaded while it was public anyway), so a CDN must be purged then.

### Images

An image is processed (resized or cropped) by the query parameters (e.g. "?w=480"), and the result is cached in the
storage, so the delivery allows only the preset sizes (`ImageOptions.Sizes`, e.g. "w480" or "w400-h400-contain", the
ones of the admin panel are always allowed) without the signature of the server (`ImageUrlSigner`, the "s" parameter,
e.g. the images of the site have it, so they can have any size). Otherwise anyone could fill the cache and load the CPU
with the endless combinations. Only the types of `ImageTypes` are processed (JPEG, PNG, WebP, BMP, and TIFF, not the SVG
and GIF images), the parameters of the other files are ignored, and the site and the admin panel don't add them. An
image larger than `ImageOptions.MaxPixels` with all its frames is delivered as it is.

## Security

### Signing

The access tokens, the tokens of the private files, the signatures of the images, the account tokens (e.g. of a
password reset), and the tokens of the previews of the objects are signed with the server key by `Signer`: the server
trusts what it gave out without storing it. Each of them has its own purpose (a key derived from the server key with
HKDF, and the server key itself signs nothing), so a signature can't be used as another one, and the server key revokes
all of them if it's changed.

### Previews of drafts

A draft is shown by the website only by its URL with the token of its preview (see `PreviewTokenService`, e.g.
"/about?preview=...", for a day), the admin panel gets it for the ones who manage the objects, and such a page isn't
cached or indexed.

### HTML values

The HTML values of the objects can come from anyone (e.g. a form of the site that creates the objects, or the API open
to the anonymous users), while the admin panel, the website, and the other frontends show them as they are. So they are
saved sanitized (`HtmlValueSanitizer`): without the scripts, the forms, and the iframes of the hosts that aren't allowed
(`HtmlValueOptions.IframeHosts`, YouTube and Vimeo by default).

### Forms of the site

The files of the forms of the site come from anyone and go to the staff (e.g. attached to the emails), so a file upload
field accepts only the files with its extensions (`Field.FileExtensions`, or `FormOptions.FileExtensions` if it has
none: the documents and the images by default) and not larger than `FormOptions.MaxFileSize` (10 MB by default). A
captcha token is accepted only if it's issued on a page of one of `FormOptions.CaptchaHostnames` (the verification
service returns its hostname), so a token solved on another site with the same site key isn't.

### Tokens of the admin panel

The admin panel keeps the access and refresh tokens in the HttpOnly cookies the API sets for it (the "usecookies=true"
parameter of the token requests, see `AccessTokenCookies`), so a script injected into a page can't steal them. The
cookies are always secure (even if the request comes over HTTP, e.g. behind a proxy that terminates HTTPS). The other
clients get the tokens in the responses and send the access token in the `Authorization` header. The API takes the
cookies only from the same site (SameSite=Strict) and only with the `X-Requested-With` header, which a page of another
site can't add without the permission of CORS, so it can't make the requests on behalf of the user. The admin panel
calls the API of its own host, so the cookies need no settings, and it gets the roles and the permissions of the user
from the profile, as it can't read the tokens. `UsePlatformusAdmin` also forbids showing the pages of the admin panel in
a frame of another site.

## Caching

The content API (`ContentCache`, the paths in `ContentCacheOptions.CachedPaths`) and the pages of the site (the output
cache) are cleared only by the events of the changes (`ContentCacheEventHandler`, `WebsiteCacheEventHandler`), so the
changes made by the API and the code (e.g. a seeder or an import) are seen at once. The services of the models whose
changes are in the content publish the events (they derive from `EventPublishingService`), the system and sensitive
ones don't (e.g. the users and the credentials, as the events are sent to the webhooks too). So a model of the
application that is shown on the pages or returned by a cached path needs its own service derived from
`EventPublishingService` (e.g. `ProductService` of the Ecommerce sample), otherwise its changes are seen only when the
cache expires. The events that don't change the content (`IEvent.AffectsContent`, e.g. a submitted form or a created
file, see `EventPublishingService.AffectsContent`) keep the caches.

The responses of the content API are revalidated by the clients each time (by their ETags), and the ones of the
authenticated users aren't kept by the shared caches at all (`private`), as a user can be authenticated by a cookie.

The classes are cached separately (`ClassCache`), their services clear it after the changes are committed.
