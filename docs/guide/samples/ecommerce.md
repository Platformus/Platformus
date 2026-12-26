# Ecommerce

A site of a pizza delivery: the catalogs, the product pages, the cart and the order, the “about us” page, and the
reviews with the ratings, in English and Ukrainian. It shows the two ways to build a site with Platformus side by side:
the content pages are objects, and the shop is its own module with the entities, the API, and the admin pages.

[Live demo](https://ecommerce-demo.platformus.net/) · [Source code](https://github.com/Platformus/Platformus-Sample-Ecommerce)

![The site of the Ecommerce sample](../../images/screenshots/sample-ecommerce.png)

## Running

Run the `Ecommerce` project. The site is at `/`, the admin panel is at `/admin` (`admin@platformus.net`,
`Platformus123!`).

The live demo has the same admin panel, with the same email and password. Its content is reset regularly.

## What it shows

- **The content and the entities together**: the “about us” and the reviews are objects, the catalogs, the
  categories, the products, and the orders are the entities of the module (see [Extending](../extending/overview.md)).
- **The admin pages** of the shop (the Shop dropdown), the order states in the Configuration dropdown, and the widgets
  of the latest orders and reviews on the home page.
- **A member type**: the rating of the reviews, with its editor, viewer, and previewer.
- **Own routes of the site**: the catalogs and the products are rendered by `CatalogController` with their own URLs
  (`/en/catalog/pizza/margherita`), next to the pages of the objects, and cached with the same policy.
- **A form handler** that creates the order from the cart (`OrderFormHandler`).
- **The cart without scripts**: the cart is in a cookie, and its buttons are forms.

![The Shop section of the admin panel](../../images/screenshots/admin-ecommerce-products.png)

## See also

- [Extending the server](../extending/overview.md)
- [Extending the admin panel](../admin/pages.md)
