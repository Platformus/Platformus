using System.Reflection;
using MyWebsite.Bookings;
using Platformus.Core.Api.Extensions;
using Platformus.Core.Domain.Services;

namespace MyWebsite;

public class BookingsModule : PlatformusModule
{
  // Magicalizer finds the entity, the model, the DTO, and the validator in this assembly.
  public override IEnumerable<Assembly> Assemblies => [typeof(BookingPermissions).Assembly];

  public override void ConfigureServices(IServiceCollection services)
  {
    services.AddAuthorization(options =>
      options.AddCrudPolicies<Bookings.Api.Dto.Booking>(BookingPermissions.View, BookingPermissions.Manage)
    );
  }
}
