using System.ComponentModel.DataAnnotations;
using App.Registration;
using Magicalizer.Api.Dto.Abstractions;

namespace App.Api.Dto;

[Magicalized("/api/v1/addresses")]
[AuthorizedOnly(Customers.PolicyName)]
public class Address : IDto<Domain.Models.Address>
{
  public int Id { get; set; }

  [Required]
  [MaxLength(64)]
  public string? City { get; set; }

  [Required]
  [MaxLength(128)]
  public string? Street { get; set; }

  public Address() { }

  public Address(Domain.Models.Address addressModel)
  {
    this.Id = addressModel.Id;
    this.City = addressModel.City;
    this.Street = addressModel.Street;
  }

  public Domain.Models.Address ToModel()
  {
    return new Domain.Models.Address { Id = this.Id, City = this.City, Street = this.Street };
  }
}
