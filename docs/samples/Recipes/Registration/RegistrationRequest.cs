using System.ComponentModel.DataAnnotations;

namespace App.Registration;

public class RegistrationRequest
{
  [Required]
  [MaxLength(64)]
  public string? Name { get; set; }

  [Required]
  [EmailAddress]
  [MaxLength(64)]
  public string? Email { get; set; }

  [Required]
  [StringLength(128, MinimumLength = 8)]
  public string? Password { get; set; }
}
