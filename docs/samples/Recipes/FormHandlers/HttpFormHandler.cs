using Platformus.Content.Domain.Services.Abstractions.FormSubmissions;
using Platformus.Content.Shared;

namespace App.FormHandlers;

// Posts the values of a submission as JSON to the URL of the handler (e.g. to a CRM or a messenger).
public class HttpFormHandler : IFormHandler
{
  private const string UrlParameter = "url";

  private readonly HttpClient httpClient;

  public string Name => "Send to a URL";
  public IEnumerable<FormHandlerParameter> Parameters => [new FormHandlerParameter(UrlParameter, "URL", "textBox")];

  public HttpFormHandler(HttpClient httpClient)
  {
    this.httpClient = httpClient;
  }

  public IEnumerable<string> GetParameterErrors(string? parameters)
  {
    if (!Uri.IsWellFormedUriString(JsonParameters.GetString(parameters, UrlParameter), UriKind.Absolute))
      yield return "The URL must be absolute.";
  }

  public async Task HandleAsync(FormSubmission submission, string? parameters, CancellationToken cancellationToken = default)
  {
    HttpResponseMessage response = await this.httpClient.PostAsJsonAsync(
      JsonParameters.GetString(parameters, UrlParameter),
      new { form = submission.Form.Code, values = submission.Values },
      cancellationToken
    );

    response.EnsureSuccessStatusCode();
  }
}
