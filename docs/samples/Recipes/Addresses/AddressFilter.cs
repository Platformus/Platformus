using Magicalizer.Filters.Abstractions;

namespace App.Addresses;

public class AddressFilter : IFilter
{
  public IntegerFilter? Id { get; set; }
  public StringFilter? City { get; set; }
}
