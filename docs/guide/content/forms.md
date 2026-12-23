# Forms

The forms of the visitors (the contact form, a request for a quote, the comments) are made in **Content → Forms**
without code: the fields, the button, and the handlers, which do something with the submissions. A form is shown by the
built-in website or by any frontend, and is submitted without logging in.

![The forms with their fields](../../images/screenshots/admin-forms.png)

## A form

| Field | Example | What it’s for |
|---|---|---|
| Name | Feedback | The name in the admin panel |
| Code | `Feedback` | The unique name the site finds the form by |
| Submit button title | Send | The text of the button, in each culture |
| URL after submission | `/thank-you` | The page the visitor is redirected to. If it’s empty, they return to the page of the form |

## The fields

| Type | ID | What it is |
|---|---|---|
| Text box | `textBox` | A single-line text |
| Text area | `textArea` | A multiline text |
| Checkbox | `checkbox` | Yes or no |
| Radio button list | `radioButtonList` | One of the options, as radio buttons |
| Drop down list | `dropDownList` | One of the options, as a list |
| File upload | `fileUpload` | A file (e.g. a CV), with the allowed extensions |
| Google reCAPTCHA | `googleReCaptcha` | The captcha of Google |
| Cloudflare Turnstile | `cloudflareTurnstile` | The captcha of Cloudflare |

A field has a code (the name of its value, e.g. `Email`), and a name in each culture. It can be required. The options of
the lists have the names in each culture too.

## The handlers

The submissions aren’t stored by themselves: the handlers decide what to do with them. They are on the page of a form,
and are run one by one when it’s submitted. A form without handlers can’t be submitted (`404 Not Found`).

![The handlers of a form](../../images/screenshots/admin-form-handlers.png)

| Handler | What it does |
|---|---|
| Send by email | Sends the submission to the recipients (separated by commas), with the names of the fields and the files attached. It needs the [SMTP settings](../access/login-and-accounts.md#emails) |
| Create object | Creates an object of a class: the values of the fields go to the members with the same codes. It’s a draft unless **Publish at once** is checked, so an editor checks it first (e.g. a comment) |

![The parameters of the Create object handler](../../images/screenshots/admin-form-handler.png)

To keep the submissions in the admin panel, create a class with the members of the same codes (e.g. “Request” with
`Name`, `Email`, and `Message`), and add the **Create object** handler. Your own handlers (e.g. to a CRM or a messenger)
are written in C#, see [Form handlers](../extending/form-handlers.md).

## The checks

A submission is checked before the handlers: the required fields, the options of the lists, the extensions and the size
of the files, and the captcha. The errors are returned by the codes of the fields.

The bots are caught by a hidden field that only a bot fills in: such a submission looks successful, but it isn’t
handled. For more protection, add a captcha field.

## Captcha

The keys of the captcha are in the `Forms` section of the configuration (keep the secret ones out of the source code):

```json
"Forms": {
  "CloudflareTurnstileSiteKey": "0x4AAAAAAA...",
  "CloudflareTurnstileSecretKey": "0x4AAAAAAA...",
  "CaptchaHostnames": [ "www.example.com" ]
}
```

`GoogleReCaptchaSiteKey` and `GoogleReCaptchaSecretKey` are the ones of reCAPTCHA. `CaptchaHostnames` is required: a
token is accepted only if it’s issued on one of these hosts, so a captcha solved on another site doesn’t pass.

## Files

`Forms:FileExtensions` sets the extensions a file field accepts if it doesn’t set its own. By default they are `pdf`,
`doc`, `docx`, `xls`, `xlsx`, `odt`, `ods`, `rtf`, `txt`, `jpg`, `jpeg`, `png`, and `webp`. `Forms:MaxFileSize` is the
maximum size of a file, 10 MB by default.

To keep the files closed from the visitors, choose a private folder in the file member of the class, see
[Private files](../files/private-files.md).

## See also

- [Showing menus and forms](../website/menus-and-forms.md) on the website, and [of the API](../http-api/menus-and-forms.md)
- [Form handlers](../extending/form-handlers.md)
- [Comments of the visitors](../recipes/comments.md)
