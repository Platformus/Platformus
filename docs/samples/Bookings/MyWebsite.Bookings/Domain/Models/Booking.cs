using Magicalizer.Domain.Models.Abstractions;
using MyWebsite.Bookings.Filters;

namespace MyWebsite.Bookings.Domain.Models;

public class Booking : IModel<Data.Entities.Booking, BookingFilter>
{
  public int Id { get; set; }
  public string? Name { get; set; }
  public string? Phone { get; set; }
  public DateTime Date { get; set; }
  public int Guests { get; set; }
  public bool IsConfirmed { get; set; }
  public DateTime Created { get; set; }

  public Booking() { }

  public Booking(Data.Entities.Booking bookingEntity)
  {
    this.Id = bookingEntity.Id;
    this.Name = bookingEntity.Name;
    this.Phone = bookingEntity.Phone;
    this.Date = bookingEntity.Date;
    this.Guests = bookingEntity.Guests;
    this.IsConfirmed = bookingEntity.IsConfirmed;
    this.Created = bookingEntity.Created;
  }

  public Data.Entities.Booking ToEntity()
  {
    return new Data.Entities.Booking {
      Id = this.Id,
      Name = this.Name!,
      Phone = this.Phone!,
      Date = this.Date,
      Guests = this.Guests,
      IsConfirmed = this.IsConfirmed,
      Created = this.Created
    };
  }
}
