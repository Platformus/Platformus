using FluentValidation;
using Magicalizer.Domain.Services.Abstractions;
using Microsoft.EntityFrameworkCore;
using MyWebsite.Bookings.Domain.Models;
using MyWebsite.Bookings.Filters;
using Platformus.Core.Domain.Services.Abstractions.Events;
using Platformus.Core.Domain.Services.Events;

namespace MyWebsite.Services;

public class BookingService : EventPublishingService<int, Bookings.Data.Entities.Booking, Booking, BookingFilter>
{
  public BookingService(DbContext dbContext, IEventPublisher eventPublisher, IEnumerable<IQueryPrefilter<Bookings.Data.Entities.Booking, BookingFilter>>? queryPrefilters = null, IValidator<Booking>? validator = null) : base(dbContext, eventPublisher, queryPrefilters, validator)
  {
  }

  public override Task<Booking> CreateAsync(Booking booking, CancellationToken cancellationToken = default)
  {
    booking.Created = DateTime.UtcNow;
    return base.CreateAsync(booking, cancellationToken);
  }

  // The bookings aren't shown on the site, so they don't clear the cached pages.
  protected override bool AffectsContent(ModelEventAction action) => false;
}
