using App.Domain.Models;
using FluentValidation;
using Magicalizer.Domain.Services;
using Magicalizer.Domain.Services.Abstractions;
using Microsoft.EntityFrameworkCore;

namespace App.Addresses;

public class AddressService : Service<int, Data.Entities.Address, Address, AddressFilter>
{
  private readonly CurrentUser currentUser;

  public AddressService(DbContext dbContext, CurrentUser currentUser, IEnumerable<IQueryPrefilter<Data.Entities.Address, AddressFilter>>? queryPrefilters = null, IValidator<Address>? validator = null) : base(dbContext, queryPrefilters, validator)
  {
    this.currentUser = currentUser;
  }

  public override Task<Address> CreateAsync(Address address, CancellationToken cancellationToken = default)
  {
    address.UserId = this.currentUser.Id ?? throw new InvalidOperationException("The user isn't authenticated.");
    return base.CreateAsync(address, cancellationToken);
  }

  public override Task EditAsync(Address address, CancellationToken cancellationToken = default)
  {
    address.UserId = this.currentUser.Id ?? throw new InvalidOperationException("The user isn't authenticated.");
    return base.EditAsync(address, cancellationToken);
  }
}
