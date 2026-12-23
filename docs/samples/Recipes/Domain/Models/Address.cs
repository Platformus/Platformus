using App.Addresses;
using Magicalizer.Domain.Models.Abstractions;

namespace App.Domain.Models;

public class Address : IModel<Data.Entities.Address, AddressFilter>
{
  public int Id { get; set; }
  public int UserId { get; set; }
  public string? City { get; set; }
  public string? Street { get; set; }

  public Address() { }

  public Address(Data.Entities.Address addressEntity)
  {
    this.Id = addressEntity.Id;
    this.UserId = addressEntity.UserId;
    this.City = addressEntity.City;
    this.Street = addressEntity.Street;
  }

  public Data.Entities.Address ToEntity()
  {
    return new Data.Entities.Address {
      Id = this.Id,
      UserId = this.UserId,
      City = this.City!,
      Street = this.Street!
    };
  }
}
