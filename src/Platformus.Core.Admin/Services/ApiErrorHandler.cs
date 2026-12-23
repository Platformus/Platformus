// SPDX-FileCopyrightText: Dmitry Sikorsky <dmitry@sikorsky.pro>
// SPDX-License-Identifier: Apache-2.0

using System.Net;
using System.Text.Json;
using Microsoft.Extensions.Localization;

namespace Platformus.Core.Admin.Services;

/// <summary>
/// Shows a toast when the API is unavailable or fails.
/// Instead of throwing an exception (which crashes the page), an unavailable API returns a 503 response, so the API
/// clients return null or false as for any other failed request.
/// Validation errors (400 responses, e.g. a wrong password) are shown with the server messages, the other errors with
/// the short messages by their status codes. 401 responses aren't shown (the access token is refreshed or the user is
/// sent to the login page).
/// </summary>
public class ApiErrorHandler : DelegatingHandler
{
  /// <summary>
  /// Request option that turns off the toasts for the request (e.g. when the access token is refreshed in the background).
  /// </summary>
  public static readonly HttpRequestOptionsKey<bool> IsSilent = new("Platformus.IsSilent");

  // How long the same message isn't shown again: as long as a toast is visible, 5 seconds.
  private static readonly TimeSpan RepeatDelay = TimeSpan.FromSeconds(5);

  private readonly ToastService toastService;
  private readonly IStringLocalizer<Resources.Core> coreLocalizer;
  private string? lastMessage;
  private DateTime lastMessageShown;

  /// <summary>
  /// Creates the handler.
  /// </summary>
  public ApiErrorHandler(ToastService toastService, IStringLocalizer<Resources.Core> coreLocalizer)
  {
    this.toastService = toastService;
    this.coreLocalizer = coreLocalizer;
    this.InnerHandler = new HttpClientHandler();
  }

  /// <inheritdoc/>
  protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
  {
    HttpResponseMessage response;

    try
    {
      response = await base.SendAsync(request, cancellationToken);
    }

    catch (HttpRequestException)
    {
      this.ShowError(this.coreLocalizer["ApiError.Unavailable"]);
      return new HttpResponseMessage(HttpStatusCode.ServiceUnavailable) { RequestMessage = request };
    }

    if (response.IsSuccessStatusCode || response.StatusCode == HttpStatusCode.Unauthorized || request.Options.TryGetValue(IsSilent, out bool isSilent) && isSilent)
      return response;

    List<string> messages = response.StatusCode == HttpStatusCode.BadRequest ? await GetValidationMessagesAsync(response, cancellationToken) : [];

    this.ShowError(messages.Count != 0 ? string.Join(Environment.NewLine, messages) : this.coreLocalizer[GetMessageKey(response.StatusCode)]);
    return response;
  }

  private void ShowError(string message)
  {
    // A page makes several requests at once, so the same error must not be shown several times.
    if (message == this.lastMessage && DateTime.UtcNow - this.lastMessageShown < RepeatDelay) return;

    this.lastMessage = message;
    this.lastMessageShown = DateTime.UtcNow;
    this.toastService.Notify(new ToastMessage { Type = ToastType.Danger, Title = this.coreLocalizer["ApiError"], Message = message });
  }

  // Returns the key of the message of the error status code. The gateway errors mean the server is unavailable (e.g. it
  // is restarted behind a proxy), so they have the same message as the failed connection.
  private static string GetMessageKey(HttpStatusCode statusCode)
  {
    return statusCode switch {
      HttpStatusCode.BadRequest => "ApiError.BadRequest",
      HttpStatusCode.Forbidden => "ApiError.Forbidden",
      HttpStatusCode.NotFound => "ApiError.NotFound",
      HttpStatusCode.RequestEntityTooLarge => "ApiError.TooLarge",
      HttpStatusCode.BadGateway or HttpStatusCode.ServiceUnavailable or HttpStatusCode.GatewayTimeout => "ApiError.Unavailable",
      >= HttpStatusCode.InternalServerError => "ApiError.ServerError",
      _ => "ApiError.Failed"
    };
  }

  // Reads the validation error messages from the problem details. The content is buffered, so it can be read again.
  private static async Task<List<string>> GetValidationMessagesAsync(HttpResponseMessage response, CancellationToken cancellationToken)
  {
    List<string> messages = [];

    try
    {
      await response.Content.LoadIntoBufferAsync(cancellationToken);

      using JsonDocument document = JsonDocument.Parse(await response.Content.ReadAsStringAsync(cancellationToken));

      if (document.RootElement.ValueKind == JsonValueKind.Object && document.RootElement.TryGetProperty("errors", out JsonElement errors) && errors.ValueKind == JsonValueKind.Object)
      {
        foreach (JsonProperty error in errors.EnumerateObject().Where(e => e.Value.ValueKind == JsonValueKind.Array))
          messages.AddRange(error.Value.EnumerateArray().Where(m => m.ValueKind == JsonValueKind.String).Select(m => m.GetString()!));
      }
    }

    // The response isn't problem details, so the general message is shown.
    catch (JsonException)
    {
    }

    return messages;
  }
}
