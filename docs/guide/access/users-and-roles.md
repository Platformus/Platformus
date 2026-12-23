# Users and roles

The people who work in the admin panel and the apps that call the API are the users. A user logs in with a credential
(an email and a password, or an API key) and gets the permissions of their roles.

![The users in the admin panel](../../images/screenshots/admin-users.png)

## Users

A user is created in **Access → Users** by a user with the `Access.Manage` permission. Platformus has no registration of
its own, as its users are the team, but an app can [add one](../recipes/registration.md).

| Part | What it is |
|---|---|
| Name | The name shown in the admin panel (e.g. in the menu of the account) |
| Credentials | How the user logs in: an email and a password, an API key, or several of them |
| Roles | What the user is allowed to do |

The first user, the administrator, is created when the application starts for the first time, from the
`Installation:Administrator` settings (see [Installation](../getting-started/installation.md)).

## Credentials

| Type | What it’s for |
|---|---|
| Email and password | A person logs in to the admin panel or to an app. The email is unique, and the password is stored as a hash (PBKDF2 with SHA-256, 600 000 iterations) |
| API key | Another app or a script calls the API (see [API keys](api-keys.md)) |

A password is 8 to 64 characters. The administrator sets the first password of a new user, and the user changes it
in the menu of the account (see [Login and accounts](login-and-accounts.md)).

![The credentials of a user](../../images/screenshots/admin-user-credentials.png)

## Roles

A role is a named set of permissions, given to the users: e.g. “Editors” can manage the content, “Authors” only the
posts, “Developers” the classes and the configuration.

![A role with its permissions](../../images/screenshots/admin-role-class.png)

The **Administrator** role is created on the installation with all the manage permissions of Platformus. **Manage
content** covers the classes created later too, but the permissions of your own modules are given to the role in their
[seed data](permissions.md#your-own-permissions). A user can have several roles: their permissions are combined.

> [!NOTE]
> The roles and the permissions are put into the access token when the user logs in, so a change of the roles of a
> user takes effect when the token is refreshed (in 15 minutes at most).

## See also

- [Permissions](permissions.md)
- [Login and accounts](login-and-accounts.md)
- [API keys](api-keys.md)
