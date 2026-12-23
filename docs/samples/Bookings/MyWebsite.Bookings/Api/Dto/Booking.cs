using Magicalizer.Api.Dto.Abstractions;
using HttpMethod = Magicalizer.Api.Dto.Abstractions.HttpMethod;

namespace MyWebsite.Bookings.Api.Dto;

[Magicalized("/api/v1/bookings")]
[AuthorizedOnly("Booking.Get", HttpMethod.Get)]
[AuthorizedOnly("Booking.Post", HttpMethod.Post)]
[AuthorizedOnly("Booking.Put", HttpMethod.Put)]
[AuthorizedOnly("Booking.Patch", HttpMethod.Patch)]
[AuthorizedOnly("Booking.Delete", HttpMethod.Delete)]
public class Booking : IDto<Domain.Models.Booking>
{
  public int Id { get; set; }
  public string? Name { get; set; }
  public string? Phone { get; set; }
  public DateTime Date { get; set; }
  public int Guests { get; set; }
  public bool IsConfirmed { get; set; }
  public DateTime Created { get; set; }

  public Booking() { }

  public Booking(Domain.Models.Booking bookingModel)
  {
    this.Id = bookingModel.Id;
    this.Name = bookingModel.Name;
    this.Phone = bookingModel.Phone;
    this.Date = bookingModel.Date;
    this.Guests = bookingModel.Guests;
    this.IsConfirmed = bookingModel.IsConfirmed;
    this.Created = bookingModel.Created;
  }

  public Domain.Models.Booking ToModel()
  {
    return new Domain.Models.Booking {
      Id = this.Id,
      Name = this.Name,
      Phone = this.Phone,
      Date = this.Date,
      Guests = this.Guests,
      IsConfirmed = this.IsConfirmed,
      Created = this.Created
    };
  }
}
