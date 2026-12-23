# Registration of the users

The users of Platformus are the team, so there is no registration. But a shop or a mobile app has its own users, who
register themselves. They can be ordinary users of Platformus with a role of their own: they get the login, the refresh
tokens, and the password reset, and no access to the admin panel.

## 1. Add the role

The role is a row of the seed data. It has no permissions: what its users can do is decided by your policies:

[!code-csharp[](../../samples/Recipes/Registration/Customers.cs)]

[!code-csharp[](../../samples/Recipes/AppDbContext.cs#Role)]

## 2. Create a user

A registered user is a user with a credential (the email and the hash of the password) and the role, saved together:

[!code-csharp[](../../samples/Recipes/Registration/RegistrationService.cs)]

`EmailNormalizer` makes the same email look the same (`Neil@Example.com` and `neil@example.com`), and `IPasswordHasher`
is the one the login checks the passwords with.

## 3. Add the endpoint

[!code-csharp[](../../samples/Recipes/Registration/RegistrationRequest.cs)]

[!code-csharp[](../../samples/Recipes/Registration/RegistrationController.cs)]

```http
POST /api/v1/registration
Content-Type: application/json

{ "name": "Neil", "email": "neil@example.com", "password": "..." }
```

The response is `204 No Content`, or `400 Bad Request` with the errors. Then the app logs the user in as any other one,
by `POST /api/v1/access-tokens`, see [Authentication](../http-api/authentication.md).

## 4. Protect the API

A policy lets the customers in by the role of their token:

[!code-csharp[](../../samples/Recipes/Program.cs#Policy)]

Use its name in `AuthorizedOnly` of a DTO, in `[Authorize]` of a controller, or for a method of a class in the admin
panel (**By policy**).

> [!IMPORTANT]
> The policy must have the scheme of Platformus (`AuthenticationSchemes.Platformus`): it isn’t the default one, so
> without it the tokens aren’t read, and each request is `401 Unauthorized`.

## Before the production

- **Limit the attempts.** Add the rate limiting of ASP.NET Core to the registration and the login.
- **Confirm the email**, if it matters who the user is: send a link with a token by `IEmailSender`, and give the role
  only after it’s followed.
- **Mind the answer.** “The email is already used” tells a stranger that the person is registered. If it’s sensitive,
  always answer the same, and write about it to the email.

The customers are in **Access → Users**, where the administrator can delete them or reset their passwords.

## See also

- [Users see only their own data](own-data.md), the next step
- [Users and roles](../access/users-and-roles.md)
- [Fitness App Backend](../samples/fitness-app-backend.md), the backend of a mobile app with the registration
