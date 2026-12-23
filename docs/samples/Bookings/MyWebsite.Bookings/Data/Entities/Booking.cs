using Magicalizer.Data.Entities.Abstractions;

namespace MyWebsite.Bookings.Data.Entities;

public class Booking : IEntity<int>
{
  public int Id { get; set; }
  public string Name { get; set; } = null!;
  public string Phone { get; set; } = null!;
  public DateTime Date { get; set; }
  public int Guests { get; set; }
  public bool IsConfirmed { get; set; }
  public DateTime Created { get; set; }
}
