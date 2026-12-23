using Magicalizer.Filters.Abstractions;

namespace MyWebsite.Bookings.Filters;

public class BookingFilter : IFilter
{
  public IntegerFilter? Id { get; set; }
  public StringFilter? Name { get; set; }
  public StringFilter? Phone { get; set; }
  public DateTimeFilter? Date { get; set; }
  public BooleanFilter? IsConfirmed { get; set; }
}
