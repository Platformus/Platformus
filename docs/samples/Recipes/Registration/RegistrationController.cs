using Microsoft.AspNetCore.Mvc;

namespace App.Registration;

[ApiController]
[Route("api/v1/registration")]
public class RegistrationController : ControllerBase
{
  private readonly RegistrationService registrationService;

  public RegistrationController(RegistrationService registrationService)
  {
    this.registrationService = registrationService;
  }

  [HttpPost]
  public async Task<IActionResult> PostAsync([FromBody] RegistrationRequest request, CancellationToken cancellationToken)
  {
    if (await this.registrationService.RegisterAsync(request.Name!, request.Email!, request.Password!, cancellationToken))
      return this.NoContent();

    this.ModelState.AddModelError(nameof(request.Email), "The email is already used.");
    return this.ValidationProblem();
  }
}
