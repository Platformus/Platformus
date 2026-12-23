using App.Data.Entities;
using Magicalizer.Domain.Services.Abstractions;

namespace App.Addresses;

public class AddressPrefilter : IQueryPrefilter<Address, AddressFilter>
{
  private readonly CurrentUser currentUser;

  public AddressPrefilter(CurrentUser currentUser)
  {
    this.currentUser = currentUser;
  }

  public IQueryable<Address> Apply(IQueryable<Address> query, AddressFilter? filter)
  {
    int? userId = this.currentUser.Id;

    return query.Where(a => a.UserId == userId);
  }
}
