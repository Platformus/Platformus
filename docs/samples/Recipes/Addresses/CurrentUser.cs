using System.Security.Claims;
using Platformus.Core.Api.Extensions;

namespace App.Addresses;

public class CurrentUser
{
  private readonly IHttpContextAccessor httpContextAccessor;

  public int? Id
  {
    get
    {
      ClaimsPrincipal? principal = this.httpContextAccessor.HttpContext?.User;

      return principal?.Identity?.IsAuthenticated == true ? principal.GetUserId() : null;
    }
  }

  public CurrentUser(IHttpContextAccessor httpContextAccessor)
  {
    this.httpContextAccessor = httpContextAccessor;
  }
}
