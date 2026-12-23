using Magicalizer.Data.Entities.Abstractions;
using Platformus.Core.Data.Entities;

namespace App.Data.Entities;

public class Address : IEntity<int>
{
  public int Id { get; set; }
  public int UserId { get; set; }
  public string City { get; set; } = null!;
  public string Street { get; set; } = null!;

  public User? User { get; set; }
}
