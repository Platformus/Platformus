# Authentication

The API knows the user by a bearer token in the `Authorization` header: an access token of a user who logged in, or an
API key of another app. The requests without it are anonymous, and get only what’s open to anyone.

## Access tokens

An app that logs a user in gets an access token by the credentials:

```http
POST /api/v1/access-tokens
Content-Type: application/json

{ "identifier": "editor@example.com", "secret": "..." }
```

```json
{ "id": "eyJhbGciOi...", "refreshToken": "..." }
```

The access token (a JWT) is sent with the requests:

```http
GET /api/v1/objects/posts?ispublished.equals=false
Authorization: Bearer eyJhbGciOi...
```

It expires in 15 minutes, then the refresh token gets a new pair (a refresh token is used once, and lives for 30 days):

```http
POST /api/v1/access-tokens
Content-Type: application/json

{ "refreshToken": "..." }
```

Wrong credentials, or an expired, used, or revoked refresh token, are `400 Bad Request`.

`POST /api/v1/access-tokens/revoke` with the refresh token logs the user out. The lifetimes are set in the
`AccessTokenGenerator:Expires` and `RefreshTokens:Expires` settings (in minutes).

> [!NOTE]
> The apps in the browser (e.g. the admin panel) keep the tokens in the HttpOnly cookies instead (`usecookies=true`),
> so a script of the page can’t steal them.

## API keys

An API key is for another app or a server (e.g. a static site generator or a synchronization with a store): it doesn’t
expire and doesn’t need a password. It’s a credential of a user, so the app gets the permissions of the roles of the
user. Create a user for the app (e.g. “Website build”), give it a role with only the permissions it needs, and add an
API key to its credentials in **Access → Users**:

![The API key of a user](../../images/screenshots/admin-api-key.png)

The key starts with `pfk_` and is sent as a bearer token:

```http
GET /api/v1/objects/posts
Authorization: Bearer pfk_...
```

The key is stored hashed, so it’s shown once, when it’s created. Delete the credential to revoke it.

## Policies

The access to the API of a class can be given by an authorization policy of the application (see
[Classes](../content/classes.md#the-api)), e.g. to the customers of a store logged in by your own authentication:

```csharp
builder.Services.AddAuthorization(options =>
  options.AddPolicy("Customers", p => p.RequireClaim("customer_id"))
);
```

Then choose **By policy** for a method of the class and enter `Customers`. The policies of the other parts of Platformus
(e.g. the menus and the forms) are extended in the code, see [Permissions](../access/permissions.md).

## CORS

A frontend on another domain calls the API from the browser only if the application allows it by CORS, the ASP.NET Core
way:

```csharp
builder.Services.AddCors(options =>
  options.AddDefaultPolicy(p => p
    .WithOrigins("https://www.example.com")
    .AllowAnyHeader().AllowAnyMethod()
    .WithExposedHeaders("Paging-Total-Count", "Paging-Offset", "Paging-Limit")
  )
);

// ...

app.UseCors();
```

`UseCors` goes before `UsePlatformusCoreApi`. Without `WithExposedHeaders`, the scripts of the page can’t read the
headers of the paging.

A frontend that renders on the server (e.g. Next.js) calls the API from the server and doesn’t need CORS.

## See also

- [Login and accounts](../access/login-and-accounts.md)
- [API keys](../access/api-keys.md)
- [Registration of the users](../recipes/registration.md) of an app
