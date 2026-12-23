using FluentValidation;
using Magicalizer.Validators.Abstractions;

namespace MyWebsite.Bookings.Api.Dto.Validators;

public class BookingValidator : AbstractValidator<Booking>
{
  public BookingValidator()
  {
    this.RuleFor(b => b.Name).NotEmpty().MaximumLength(64);
    this.RuleFor(b => b.Phone).NotEmpty().MaximumLength(32);
    this.RuleFor(b => b.Guests).InclusiveBetween(1, 12);

    this.RuleSet(RuleSetName.Create, () => {
      this.RuleFor(b => b.Date).GreaterThan(_ => DateTime.UtcNow).WithMessage("The date must be in the future.");
    });
  }
}
