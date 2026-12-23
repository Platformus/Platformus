using Platformus.Content.Domain.Models;
using Platformus.Content.Domain.Services;
using Platformus.Core.Domain.Services.Abstractions.Events;
using Platformus.Core.Domain.Services.Events;
using Object = Platformus.Content.Domain.Models.Object;

namespace App.Events;

public class PostChangesHandler : IEventHandler
{
  private readonly ClassCache classCache;
  private readonly ILogger<PostChangesHandler> logger;

  public PostChangesHandler(ClassCache classCache, ILogger<PostChangesHandler> logger)
  {
    this.classCache = classCache;
    this.logger = logger;
  }

  public async Task HandleAsync(IEvent @event, CancellationToken cancellationToken = default)
  {
    if (@event is not ModelEvent<Object> objectEvent) return;

    // The object of an event has only the ID of its class.
    Class? @class = await this.classCache.GetByIdAsync(objectEvent.Model.Class!.Id, cancellationToken);

    if (@class?.Code != "Post") return;

    this.logger.LogInformation("The post {Id} is changed ({Action}).", objectEvent.Model.Id, objectEvent.Action);
  }
}
