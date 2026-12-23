using FluentValidation;
using Microsoft.Extensions.DependencyInjection;
using MyWebsite.Admin.Widgets;
using MyWebsite.Bookings;
using MyWebsite.Bookings.Api.Dto.Validators;
using Platformus.Core.Admin;
using Platformus.Core.Admin.Extensions;
using Platformus.Core.Admin.HomePageWidgets;

namespace MyWebsite.Admin;

public class BookingsAdminModule : PlatformusAdminModule
{
  public override IEnumerable<HomePageWidget> HomePageWidgets => [
    new HomePageWidget { Type = typeof(BookingsWidget), Position = 100 }
  ];

  public override void ConfigureServices(IServiceCollection services)
  {
    services.AddValidatorsFromAssemblyContaining<BookingValidator>();
    services.AddAuthorizationCore(options => options.AddPermissionPolicies(BookingPermissions.View, BookingPermissions.Manage));
  }

  public override Task<IEnumerable<NavElement>> GetNavAsync(IServiceProvider services)
  {
    return Task.FromResult<IEnumerable<NavElement>>([
      new NavItem { Url = "/bookings", Icon = "calendar-check", Label = "Bookings", Position = 150, Policy = BookingPermissions.View }
    ]);
  }
}
