// SPDX-FileCopyrightText: Dmitry Sikorsky <dmitry@sikorsky.pro>
// SPDX-License-Identifier: Apache-2.0

using System.Collections.Concurrent;
using System.Reflection;
using System.Text.Json;
using System.Text.Json.Serialization;
using Magicalizer.Api.Dto.Abstractions;
using Magicalizer.Domain.Models.Abstractions;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Platformus.Core.Domain.Services.Abstractions.Events;
using Platformus.Core.Domain.Services.Abstractions.Webhooks;

namespace Platformus.Core.Api.Events;

/// <summary>
/// Sends the events to the webhooks of the <see cref="EventWebhookOptions"/> by the <see cref="IWebhookSender"/>.
/// The body is <c>{ "id": ..., "name": "Object.Created", "occurred": ..., "data": ... }</c> in camel case, as the API
/// responses are, and the request has the "X-Platformus-Event-Id" (the same for all the webhooks, so the receiver can
/// skip the repeated requests) and "X-Platformus-Event-Name" headers.
/// The data is provided by an <see cref="IEventDataProvider"/>, or else it's the DTO of the model for a model event
/// (the event isn't sent if the model has no DTO), or the event itself for another one.
/// </summary>
public class WebhookEventHandler : IEventHandler
{
  private static readonly JsonSerializerOptions JsonSerializerOptions = new(JsonSerializerDefaults.Web) { ReferenceHandler = ReferenceHandler.IgnoreCycles };

  // The DTO types by the model types (null if a model has no DTO).
  private static readonly ConcurrentDictionary<Type, Type?> DtoTypes = new();

  private readonly IOptions<EventWebhookOptions> options;
  private readonly IEnumerable<IEventDataProvider> dataProviders;
  private readonly IWebhookSender webhookSender;
  private readonly ILogger<WebhookEventHandler> logger;
  private readonly TimeProvider timeProvider;

  /// <summary>
  /// Creates the handler.
  /// </summary>
  public WebhookEventHandler(IOptions<EventWebhookOptions> options, IEnumerable<IEventDataProvider> dataProviders, IWebhookSender webhookSender, ILogger<WebhookEventHandler> logger, TimeProvider timeProvider)
  {
    this.options = options;
    this.dataProviders = dataProviders;
    this.webhookSender = webhookSender;
    this.logger = logger;
    this.timeProvider = timeProvider;
  }

  /// <inheritdoc/>
  public async Task HandleAsync(IEvent @event, CancellationToken cancellationToken = default)
  {
    if (this.options.Value.Webhooks.Count == 0) return;

    object? data = await this.GetDataAsync(@event, cancellationToken);

    if (data == null)
    {
      this.logger.LogDebug("The {EventName} event isn't sent to the webhooks, as it has no data.", @event.Name);
      return;
    }

    Guid eventId = Guid.NewGuid();
    string body = JsonSerializer.Serialize(new { Id = eventId, @event.Name, Occurred = this.timeProvider.GetUtcNow().UtcDateTime, Data = data }, JsonSerializerOptions);
    Dictionary<string, string> headers = new Dictionary<string, string> {
      ["X-Platformus-Event-Id"] = eventId.ToString(),
      ["X-Platformus-Event-Name"] = @event.Name
    };

    foreach (Webhook webhook in this.options.Value.Webhooks)
      this.webhookSender.Send(webhook, body, headers);
  }

  private async Task<object?> GetDataAsync(IEvent @event, CancellationToken cancellationToken)
  {
    foreach (IEventDataProvider dataProvider in this.dataProviders)
    {
      object? data = await dataProvider.GetDataAsync(@event, cancellationToken);

      if (data != null)
        return data;
    }

    if (@event is not IModelEvent<IModel> modelEvent)
      return @event;

    Type? dtoType = GetDtoType(modelEvent.Model.GetType());

    return dtoType == null ? null : Activator.CreateInstance(dtoType, modelEvent.Model);
  }

  // Finds the DTO created from the model (it implements IDto<TModel> and has a constructor with the model), preferring
  // the magicalized one.
  private static Type? GetDtoType(Type modelType)
  {
    return DtoTypes.GetOrAdd(modelType, _ => {
      Type dtoInterfaceType;

      try
      {
        dtoInterfaceType = typeof(IDto<>).MakeGenericType(modelType);
      }

      // The type isn't a model.
      catch (ArgumentException)
      {
        return null;
      }

      return AppDomain.CurrentDomain.GetAssemblies()
        .Where(a => !a.IsDynamic)
        .SelectMany(GetTypes)
        .Where(t => t.IsClass && !t.IsAbstract && dtoInterfaceType.IsAssignableFrom(t) && t.GetConstructor([modelType]) != null)
        .OrderByDescending(t => t.GetCustomAttribute<MagicalizedAttribute>() != null)
        .FirstOrDefault();
    });
  }

  private static IEnumerable<Type> GetTypes(Assembly assembly)
  {
    try
    {
      return assembly.GetTypes();
    }

    catch (ReflectionTypeLoadException e)
    {
      return e.Types.Where(t => t != null).Select(t => t!);
    }
  }
}
