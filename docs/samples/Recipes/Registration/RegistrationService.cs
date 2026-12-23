using Microsoft.EntityFrameworkCore;
using Platformus.Core.Data.Entities;
using Platformus.Core.Domain.Services.Abstractions;
using Platformus.Core.Shared;

namespace App.Registration;

public class RegistrationService
{
  private readonly DbContext dbContext;
  private readonly IPasswordHasher passwordHasher;

  public RegistrationService(DbContext dbContext, IPasswordHasher passwordHasher)
  {
    this.dbContext = dbContext;
    this.passwordHasher = passwordHasher;
  }

  // Returns false if the email is already used.
  public async Task<bool> RegisterAsync(string name, string email, string password, CancellationToken cancellationToken = default)
  {
    string identifier = EmailNormalizer.Normalize(email);

    if (await this.IsUsedAsync(identifier, cancellationToken))
      return false;

    Role role = await this.dbContext.Set<Role>().SingleAsync(r => r.Code == Customers.RoleCode, cancellationToken);

    this.dbContext.Add(new User {
      Name = name,
      Created = DateTime.UtcNow,
      Credentials = [
        new Credential {
          CredentialTypeId = CredentialTypes.EmailAndPassword,
          Identifier = identifier,
          Secret = this.passwordHasher.Hash(password)
        }
      ],
      UserRoles = [new UserRole { RoleId = role.Id }]
    });

    try
    {
      await this.dbContext.SaveChangesAsync(cancellationToken);
      return true;
    }

    // Two requests with the same email at the same time: the second one breaks the unique index of the credentials.
    catch (DbUpdateException)
    {
      this.dbContext.ChangeTracker.Clear();

      if (await this.IsUsedAsync(identifier, cancellationToken))
        return false;

      throw;
    }
  }

  private Task<bool> IsUsedAsync(string identifier, CancellationToken cancellationToken)
  {
    return this.dbContext.Set<Credential>().AnyAsync(
      c => c.CredentialTypeId == CredentialTypes.EmailAndPassword && c.Identifier == identifier,
      cancellationToken
    );
  }
}
