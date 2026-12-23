// SPDX-FileCopyrightText: Dmitry Sikorsky <dmitry@sikorsky.pro>
// SPDX-License-Identifier: Apache-2.0

using System.Text.Json;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ViewFeatures;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;

namespace Platformus.Website.Forms;

// Result of a submission with the errors, passed to the page the visitor returns to (in the temporary data, as a JSON
// string): the submitted values and the errors.
internal sealed class FormSubmissionResult
{
  private const string Key = "Platformus.FormSubmissionResult";

  public string FormCode { get; set; } = string.Empty;

  public Dictionary<string, string?> Values { get; set; } = new Dictionary<string, string?>(StringComparer.OrdinalIgnoreCase);

  public Dictionary<string, string> Errors { get; set; } = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);

  public void Save(ITempDataDictionary tempData)
  {
    tempData[Key] = JsonSerializer.Serialize(this);
  }

  // Returns the result of the form, or null if it's not the one that has just been submitted. The temporary data is
  // read only if the visitor has it, otherwise its cookie would be removed in the response, so the page couldn't be
  // cached.
  public static FormSubmissionResult? Load(HttpContext httpContext, ITempDataDictionary tempData, string formCode)
  {
    string cookieName = httpContext.RequestServices.GetRequiredService<IOptions<CookieTempDataProviderOptions>>().Value.Cookie.Name!;

    if (!httpContext.Request.Cookies.ContainsKey(cookieName) || tempData.Peek(Key) is not string json)
      return null;

    FormSubmissionResult? result = JsonSerializer.Deserialize<FormSubmissionResult>(json);

    if (result == null || !string.Equals(result.FormCode, formCode, StringComparison.OrdinalIgnoreCase))
      return null;

    // The comparers aren't deserialized.
    result.Values = new Dictionary<string, string?>(result.Values, StringComparer.OrdinalIgnoreCase);
    result.Errors = new Dictionary<string, string>(result.Errors, StringComparer.OrdinalIgnoreCase);
    tempData.Remove(Key);
    return result;
  }
}
