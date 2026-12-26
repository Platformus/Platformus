# Fitness App Backend

The backend and the admin panel of a mobile app of a fitness studio: there is no site, the app gets everything by the
API. The members register, see the schedule, book the places in the sessions, and cancel the bookings; the app shows the
announcements, the FAQ, the memberships, and the studio info.

[Live demo](https://fitness-app-backend-demo.platformus.net/) · [Source code](https://github.com/Platformus/Platformus-Sample-Fitness-App-Backend)

![The API of the Fitness App Backend sample](../../images/screenshots/sample-fitness-api.png)

## Running

Run the `FitnessAppBackend` project. Then:

- the root is the documentation of the API (Swagger UI), where the requests can be tried: log in with
  `POST /api/v1/access-tokens`, then authorize with the access token;
- the admin panel is at `/admin` (`admin@platformus.net`, `Platformus123!`);
- `FitnessAppBackend.http` has the requests of the app step by step, the member `member@platformus.net` with the
  password `Member123!` has the bookings already.

The live demo has the same admin panel, with the same email and password. Its content is reset regularly.

## What it shows

- **The simple content as classes**: the announcements, the FAQ, the memberships, and the studio info (a singleton)
  have no code, the app gets them by the API of the objects.
- **The rules as entities**: the activities, the trainers, the sessions, and the bookings are the entities of the
  module, with the rules of the studio in their services (a place is booked once, in a future session, while there are
  free places).
- **The users of an app**: the members register by the sample’s own endpoint (`POST /api/v1/sign-up`), which creates a
  user with the “Member” role, and log in with the standard tokens of Platformus.
- **Own data only**: a query prefilter is applied to every query of the bookings, so a member gets only their own,
  whatever the filter or the ID.
- **The policies of an app**: the schedule is public, the bookings need the `Member` policy, the rest is for the staff.

## See also

- [Registration of the users](../recipes/registration.md)
- [Users see only their own data](../recipes/own-data.md)
- [OpenAPI](../http-api/openapi.md)
