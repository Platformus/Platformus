# Login and accounts

How the users log in, change their emails and passwords, and restore the forgotten ones. All of it is in the admin
panel, and in the API for your own apps.

## Login

The users log in to the admin panel with their emails and passwords. The admin panel gets the tokens in the HttpOnly
cookies, so the scripts of the pages can’t read them.

![The login page of the admin panel](../../images/screenshots/admin-login.png)

Another app logs in by the API and gets the tokens in the response (see
[Authentication](../http-api/authentication.md)):

```http
POST /api/v1/access-tokens
Content-Type: application/json

{ "identifier": "editor@example.com", "secret": "..." }
```

| Token | Lifetime | What it is |
|---|---|---|
| Access token | 15 minutes | A JWT with the ID, the name, the roles, and the permissions of the user, sent with each request |
| Refresh token | 30 days | Gets a new pair of tokens when the access token expires |

The lifetimes are in minutes in `AccessTokenGenerator:Expires` and `RefreshTokens:Expires`.

A refresh token is used once: each refresh issues a new one. If an old refresh token is used again (e.g. it was
stolen), all the refresh tokens of the user are revoked, so both the attacker and the user have to log in again. Only
the hashes of the refresh tokens are stored, so they can’t be taken from the database.

`POST /api/v1/access-tokens/revoke` with the refresh token logs the user out.

## Cookies

The apps in the browser (e.g. your own admin pages or a SPA on the same site) get the tokens in the cookies instead of
the response with `usecookies=true`:

- the cookies are HttpOnly and `SameSite=Strict`, sent only to `/api` (the refresh token only to the token requests);
- they are accepted only with the `X-Requested-With` header (of any value), which a page of another site can’t add
  without the permission of CORS, so it can’t make the requests on behalf of the user (CSRF).

## The profile

**Profile** in the menu of the user lets each user change their own name, password, and email, without any
permissions.

![The profile of a user in the admin panel](../../images/screenshots/admin-account.png)

| Change | How it works |
|---|---|
| Name | Saved at once, shown after the token is refreshed |
| Password | Needs the current password. The user is logged out everywhere else, and gets an email about it |
| Email | Needs the current password. A link is sent to the new email, and the email is changed when it’s followed. The old email gets a notification |

## A forgotten password

The login page has the **Reset password** link: the user enters the email, and gets a link to set a new one. The
response is the same whether the email is registered or not (and the email is sent in the background, so the response
time is the same too), so nobody can find out the emails of the users.

The links of the password reset and the email change:

- lead to the admin panel at `Account:Url` (it isn’t taken from the requests, as their host can’t be trusted);
- are valid for an hour (`Account:PasswordResetExpires` and `Account:EmailChangeExpires`, in minutes);
- can be used once: the change makes all the links issued before invalid.

```json
"Account": {
  "Url": "https://www.example.com/admin",
  "PasswordResetExpires": 60
}
```

## By the API

An app does the same with its own pages:

| Request | What it does |
|---|---|
| `GET /api/v1/profile` | Gets the current user: the name, the email, the roles, and the permissions |
| `PUT /api/v1/profile` | Changes the name |
| `PUT /api/v1/account/password` | Changes the password |
| `POST /api/v1/account/email-change-requests` | Sends the link to the new email |
| `POST /api/v1/account/email-changes` | Changes the email by the token of the link |
| `POST /api/v1/account/password-reset-requests` | Sends the link to reset the password |
| `POST /api/v1/account/password-resets` | Sets a new password by the token of the link |

```json
{
  "name": "Neil",
  "email": "neil@example.com",
  "created": "2026-12-21T10:30:00Z",
  "roles": ["Authors"],
  "permissions": ["Content.Post.Manage", "Files.Manage"]
}
```

## Emails

The account emails are sent by SMTP, in the language of the request:

```json
"Smtp": {
  "Host": "smtp.example.com",
  "Port": 587,
  "UseSsl": true,
  "Username": "...",
  "Password": "...",
  "SenderEmail": "noreply@example.com",
  "SenderName": "Example"
}
```

The same settings are used by the email form handler (see [Forms](../content/forms.md)), and they can be edited in the
admin panel as a [configuration](../configuration/configurations.md). An email that fails is logged instead of failing
the request, as the SMTP server may be not configured yet.

## See also

- [API keys](api-keys.md)
- [Registration of the users](../recipes/registration.md)
- [Configurations](../configuration/configurations.md)
