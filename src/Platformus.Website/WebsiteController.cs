// SPDX-FileCopyrightText: Dmitry Sikorsky <dmitry@sikorsky.pro>
// SPDX-License-Identifier: Apache-2.0

using System.Globalization;
using System.Reflection;
using FluentValidation;
using Magicalizer.Domain;
using Magicalizer.Domain.Services.Abstractions;
using Magicalizer.Filters.Abstractions;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Razor;
using Microsoft.AspNetCore.Mvc.ViewEngines;
using Microsoft.AspNetCore.OutputCaching;
using Microsoft.AspNetCore.StaticFiles;
using Microsoft.Extensions.Options;
using Platformus.Content.Domain.Models;
using Platformus.Content.Domain.Services;
using Platformus.Content.Domain.Services.Abstractions.FormSubmissions;
using Platformus.Content.Domain.Services.FormSubmissions;
using Platformus.Content.Filters;
using Platformus.Content.Shared;
using Platformus.Website.Caching;
using Platformus.Website.Forms;
using Platformus.Website.Localization;

namespace Platformus.Website;

/// <summary>
/// Shows the published objects with the URLs (see <see cref="Content.Shared.MemberTypes.Url"/>) as the pages of the
/// site: the object of the requested URL is rendered with the template of its class, the view of the app named by the
/// class code by default (e.g. "Views/Post.cshtml", see <see cref="WebsiteOptions.TemplatePath"/> and
/// <see cref="WebsiteOptions.Templates"/>). The model of the view is the object as the type of its <c>@model</c> (e.g.
/// <c>@model PostViewModel</c>, whose properties match the member codes ignoring case, see
/// <see cref="ObjectService"/>), or the values of the object by member codes if the template has no model type (e.g.
/// <c>Model["Title"]</c>).
/// The objects of <see cref="WebsiteOptions.ExcludedClasses"/> aren't shown. The culture is the first segment of the
/// URL if <see cref="WebsiteOptions.UseCultureSegment"/> is set.
/// An object that isn't published is shown by its URL with the token of its preview (e.g. "/about?preview=...", see
/// <see cref="PreviewTokenService"/>), such a page isn't cached or indexed.
/// The forms of the site (see <see cref="FormViewComponent"/>) are submitted to it too.
/// </summary>
[AllowAnonymous]
public class WebsiteController : Controller
{
  /// <summary>
  /// Name of the controller (for the routes).
  /// </summary>
  public const string Name = "Website";

  /// <summary>
  /// Name of the value with the code of the submitted form.
  /// </summary>
  public const string FormKey = "_form";

  /// <summary>
  /// Name of the value with the URL of the page the form is submitted from.
  /// </summary>
  public const string OriginKey = "_origin";

  /// <summary>
  /// Name of the hidden field that only a bot fills in.
  /// </summary>
  public const string HoneypotKey = "_honeypot";

  // The values of the captchas are sent by their widgets with their own names, not the field codes.
  private static readonly Dictionary<string, string> CaptchaResponseKeys = new Dictionary<string, string> {
    [FieldTypes.GoogleReCaptcha] = "g-recaptcha-response",
    [FieldTypes.CloudflareTurnstile] = "cf-turnstile-response"
  };

  private static readonly FileExtensionContentTypeProvider ContentTypeProvider = new FileExtensionContentTypeProvider();
  private static readonly MethodInfo GetObjectAsTypeMethod = typeof(WebsiteController).GetMethod(nameof(GetObjectAsTypeAsync), BindingFlags.NonPublic | BindingFlags.Instance)!;

  private readonly ObjectService objectService;
  private readonly PreviewTokenService previewTokenService;
  private readonly FormSubmissionService formSubmissionService;
  private readonly ICompositeViewEngine viewEngine;
  private readonly IService<int, Form, FormFilter> formService;
  private readonly WebsiteOptions options;
  private readonly RequestLocalizationOptions localizationOptions;

  /// <summary>
  /// Creates the controller.
  /// </summary>
  public WebsiteController(ObjectService objectService, PreviewTokenService previewTokenService, FormSubmissionService formSubmissionService, ICompositeViewEngine viewEngine, IService<int, Form, FormFilter> formService, IOptions<WebsiteOptions> options, IOptions<RequestLocalizationOptions> localizationOptions)
  {
    this.objectService = objectService;
    this.previewTokenService = previewTokenService;
    this.formSubmissionService = formSubmissionService;
    this.viewEngine = viewEngine;
    this.formService = formService;
    this.options = options.Value;
    this.localizationOptions = localizationOptions.Value;
  }

  /// <summary>
  /// Shows the page of the requested URL.
  /// </summary>
  /// <param name="cancellationToken">Token to cancel the request.</param>
  /// <returns>
  /// The page, 404 if there is no published object with the URL (or no object with the URL and the token of its
  /// preview), or no such culture, or a redirect to the URL with the current culture for the root if the URLs start
  /// with the cultures.
  /// </returns>
  /// <exception cref="InvalidOperationException">
  /// The class of the object has no template, or its model can't be created (it's not a class with a parameterless
  /// constructor).
  /// </exception>
  [HttpGet]
  [OutputCache(PolicyName = WebsiteOutputCachePolicy.Name)]
  public async Task<IActionResult> IndexAsync(CancellationToken cancellationToken = default)
  {
    string url = this.Request.Path.Value ?? "/";
    string? cultureId = null;

    if (this.options.UseCultureSegment)
    {
      // The root has no culture, so it's redirected to the current one (the one of the browser or the default one, see CultureLocalization).
      if (url == "/")
      {
        string currentCultureId = CultureInfo.CurrentUICulture.TwoLetterISOLanguageName;

        return CultureRouteConstraint.IsSupported(this.localizationOptions, currentCultureId) ? this.Redirect($"/{currentCultureId}{this.Request.QueryString}") : this.NotFound();
      }

      cultureId = CultureRouteConstraint.GetCultureId(this.localizationOptions, url);

      if (cultureId == null)
        return this.NotFound();

      url = url.Length == 1 + cultureId.Length ? "/" : url[(1 + cultureId.Length)..];
    }

    ObjectAtUrl? @object = await this.objectService.GetObjectAtUrlAsync(url, cancellationToken);
    Class? @class = @object?.Class;

    if (@class?.Code == null || this.options.ExcludedClasses.Contains(@class.Code, StringComparer.OrdinalIgnoreCase))
      return this.NotFound();

    string templatePath = this.options.Templates.TryGetValue(@class.Code, out string? path) ? path : string.Format(CultureInfo.InvariantCulture, this.options.TemplatePath, @class.Code);
    ViewEngineResult template = this.viewEngine.GetView(executingFilePath: null, viewPath: templatePath, isMainPage: true);

    if (!template.Success)
      throw new InvalidOperationException($"The class '{@class.Code}' has no template, the view '{templatePath}' must be added.");

    bool isPreview = this.previewTokenService.IsValid(@object!.Id, this.Request.Query[PreviewTokenService.ParameterName]);
    ObjectFilter filter = new ObjectFilter {
      Id = new IntegerFilter { Equals = @object.Id },
      Class = new ClassFilter { Id = new IntegerFilter { Equals = @class.Id } },
      IsPublished = isPreview ? null : new BooleanFilter { Equals = true }
    };

    Type? modelType = GetModelType(template.View!);
    object? model;

    // The template without a model type gets the values of the object (e.g. @model IDictionary<string, object?>).
    if (modelType == null || modelType.IsAssignableFrom(typeof(Dictionary<string, object?>)))
      model = (await this.objectService.GetAllAsync(@class, filter, cultureId: cultureId, cancellationToken: cancellationToken)).FirstOrDefault();

    else if (!modelType.IsClass || modelType.IsAbstract || modelType.GetConstructor(Type.EmptyTypes) == null)
      throw new InvalidOperationException($"The model of the template '{templatePath}' ({modelType.Name}) must be a class with a parameterless constructor, the object is mapped to it.");

    else model = await (Task<object?>)GetObjectAsTypeMethod.MakeGenericMethod(modelType).Invoke(this, [filter, cultureId, cancellationToken])!;

    if (model == null)
      return this.NotFound();

    // The preview is for the ones who have the link only (see WebsiteOutputCachePolicy too).
    if (isPreview)
    {
      this.Response.Headers.CacheControl = "no-store";
      this.Response.Headers["X-Robots-Tag"] = "noindex";
    }

    ViewResult view = this.View(templatePath, model);

    return cultureId == null ? view : new CultureResult(view, CultureInfo.GetCultureInfo(cultureId));
  }

  /// <summary>
  /// Submits a form of the site (see <see cref="FormViewComponent"/>): the code is in the "_form" value, the URL of the
  /// page in "_origin", the other values (and the files) are named by the field codes. After a successful submission the
  /// visitor is redirected to the URL of the form if it's set (e.g. "/thank-you", with the culture of the page if the
  /// URLs start with the cultures), otherwise returns to the page. If there are errors, the visitor returns to the page
  /// with them in the temporary data, so the form shows the values with the errors. A submission with the honeypot
  /// filled in (by a bot) is redirected as a successful one, but it isn't handled.
  /// </summary>
  /// <param name="cancellationToken">Token to cancel the request.</param>
  /// <returns>A redirect to the page, or 404 if there is no such form or it has no handlers.</returns>
  [HttpPost]
  [IgnoreAntiforgeryToken]
  public async Task<IActionResult> SubmitFormAsync(CancellationToken cancellationToken = default)
  {
    IFormCollection form = await this.Request.ReadFormAsync(cancellationToken);
    string? formCode = form[FormKey];
    string? origin = form[OriginKey];

    if (string.IsNullOrWhiteSpace(formCode))
      return this.NotFound();

    // The visitor is returned to a page of the site only.
    if (!this.Url.IsLocalUrl(origin))
      origin = "/";

    FormSubmissionResult result = new FormSubmissionResult { FormCode = formCode };
    Form? formModel = (await this.formService.GetAllAsync(
      new FormFilter { Code = new StringFilter { Equals = formCode } },
      inclusions: [new InclusionBuilder<Form>().Add(f => f.Fields).Build()],
      cancellationToken: cancellationToken
    )).FirstOrDefault();

    string? redirectUrl = formModel?.RedirectUrl;

    if (!string.IsNullOrEmpty(form[HoneypotKey]))
      return this.RedirectAfterSubmission(origin, redirectUrl);

    Dictionary<string, string?> values = form.Where(v => !v.Key.StartsWith('_')).ToDictionary(v => v.Key, v => (string?)v.Value.ToString());
    Dictionary<string, FormSubmissionFile> files = [];

    // The captcha values are passed by the field codes.
    List<Field> captchaFields = (formModel?.Fields ?? []).Where(f => CaptchaResponseKeys.ContainsKey(f.FieldType?.Id ?? string.Empty)).ToList();

    foreach (Field captchaField in captchaFields)
      values[captchaField.Code!] = form[CaptchaResponseKeys[captchaField.FieldType!.Id]];

    // The extensions and the sizes of the files are checked by the fields (see FormOptions).
    foreach (IFormFile file in form.Files.Where(f => f.Length != 0))
    {
      // The type is detected by the extension (the one sent by the browser can't be trusted).
      files[file.Name] = new FormSubmissionFile(
        file.FileName,
        ContentTypeProvider.TryGetContentType(file.FileName, out string? contentType) ? contentType : "application/octet-stream",
        file.Length,
        file.OpenReadStream
      );
    }

    try
    {
      if (!await this.formSubmissionService.SubmitAsync(formCode, values, files, cancellationToken))
        return this.NotFound();
    }

    catch (ValidationException e)
    {
      foreach (FluentValidation.Results.ValidationFailure failure in e.Errors)
        result.Errors.TryAdd(failure.PropertyName, failure.ErrorMessage);
    }

    // The values are returned with the errors, so the visitor doesn't enter them again (except the captchas, they are
    // passed again, and the files, they can't be).
    if (result.Errors.Count != 0)
    {
      result.Values = new Dictionary<string, string?>(values.Where(v => !captchaFields.Any(cf => cf.Code == v.Key)), StringComparer.OrdinalIgnoreCase);
      result.Save(this.TempData);
      return this.Redirect(origin);
    }

    return this.RedirectAfterSubmission(origin, redirectUrl);
  }

  // Redirects to the URL of the form after a successful submission (with the culture of the page, e.g. "/uk/thank-you"
  // for the page "/uk/contacts", if the URLs start with the cultures and the page has a supported one), or returns to
  // the page.
  private RedirectResult RedirectAfterSubmission(string origin, string? redirectUrl)
  {
    if (string.IsNullOrEmpty(redirectUrl))
      return this.Redirect(origin);

    if (this.options.UseCultureSegment)
    {
      string? cultureId = CultureRouteConstraint.GetCultureId(this.localizationOptions, origin);

      if (cultureId != null)
        redirectUrl = WebsiteUrls.AddCulture(redirectUrl, cultureId);
    }

    return this.Redirect(redirectUrl);
  }

  // Returns the object as the type of the model of the template (it's called by the type found out at runtime).
  private async Task<object?> GetObjectAsTypeAsync<T>(ObjectFilter filter, string? cultureId, CancellationToken cancellationToken) where T : class, new()
  {
    return (await this.objectService.GetAllAsync<T>(filter, cultureId: cultureId, cancellationToken: cancellationToken)).FirstOrDefault();
  }

  // Returns the type of the model of the view (e.g. PostViewModel for "@model PostViewModel"), or null if it can't be
  // found out (e.g. it's not a Razor view).
  private static Type? GetModelType(IView view)
  {
    for (Type? type = (view as RazorView)?.RazorPage.GetType(); type != null; type = type.BaseType)
    {
      if (type.IsGenericType && type.GetGenericTypeDefinition() == typeof(RazorPage<>))
        return type.GetGenericArguments()[0];
    }

    return null;
  }

  // Executes the result in the culture of the page, so the views (e.g. the formatting of the dates) follow it. The
  // culture is set here, as the one set by an async action is restored when the action returns, before the view is
  // rendered.
  private sealed class CultureResult : IActionResult
  {
    private readonly IActionResult result;
    private readonly CultureInfo culture;

    public CultureResult(IActionResult result, CultureInfo culture)
    {
      this.result = result;
      this.culture = culture;
    }

    public Task ExecuteResultAsync(ActionContext context)
    {
      CultureInfo.CurrentCulture = CultureInfo.CurrentUICulture = this.culture;
      return this.result.ExecuteResultAsync(context);
    }
  }
}
