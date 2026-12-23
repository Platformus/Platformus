# Platformus documentation

The source of https://docs.platformus.net, built by [DocFX](https://dotnet.github.io/docfx/) with its modern
template.

| Path | Contents |
|---|---|
| `index.md` | The home page. |
| `guide/` | The articles, by section (`guide/toc.yml` is the navigation). |
| `samples/` | The projects with the code of the articles; they are built, so the code stays correct. |
| `template/` | The additions to the modern template (the brand color, the GitHub link). |
| `images/` | The images. |
| `api/` | The API reference, generated from the XML comments of the projects in `src` (not in the repository). |

## Building

```
dotnet tool update -g docfx
docfx docfx.json --serve
```

The site is generated into `_site` and served at http://localhost:8080. The samples are built and tested separately:

```
dotnet build samples/Bookings/MyWebsite
dotnet test samples/Recipes.Tests
```

| Sample | Articles |
|---|---|
| `samples/Bookings` | Your first module, and the examples of the sections about extending |
| `samples/Recipes`, `samples/Recipes.Tests` | The recipes |

## Writing

- The articles are in English, one Markdown file per page, the title is the first heading.
- The code is included from the samples by regions or lines, e.g.
  `[!code-csharp[](../../samples/Recipes/Program.cs)]`, rather than copied into the articles.
- Each article ends with “See also” (two to four links), the introduction and getting started ones with “Next”.
- The HTTP requests are in `http` code blocks, the JSON in `json` ones.
- The sample applications (Ecommerce, Headless Blog, and the others) are linked as
  `https://github.com/Platformus/Platformus/tree/HEAD/samples/...`; they are moving to the repositories of their own,
  so these links are replaced then.
