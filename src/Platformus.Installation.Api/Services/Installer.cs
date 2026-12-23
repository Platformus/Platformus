// SPDX-FileCopyrightText: Dmitry Sikorsky <dmitry@sikorsky.pro>
// SPDX-License-Identifier: Apache-2.0

using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Platformus.Core.Api.Dto.Validators;
using Platformus.Core.Data.Entities;
using Platformus.Core.Domain.Services.Abstractions;
using Platformus.Core.Shared;
using Platformus.Installation.Api.Services.Abstractions;

namespace Platformus.Installation.Api.Services;

/// <summary>
/// Installs the app by creating the first administrator from <see cref="InstallationOptions"/>.
/// </summary>
public class Installer : IInstaller
{
  private readonly DbContext dbContext;
  private readonly IPasswordHasher passwordHasher;
  private readonly IOptionsMonitor<InstallationOptions> options;
  private readonly ILogger<Installer> logger;
  private readonly TimeProvider timeProvider;

  /// <summary>
  /// Creates the installer.
  /// </summary>
  public Installer(DbContext dbContext, IPasswordHasher passwordHasher, IOptionsMonitor<InstallationOptions> options, ILogger<Installer> logger, TimeProvider timeProvider)
  {
    this.dbContext = dbContext;
    this.passwordHasher = passwordHasher;
    this.options = options;
    this.logger = logger;
    this.timeProvider = timeProvider;
  }

  /// <inheritdoc/>
  public async Task<bool> IsInstalledAsync(CancellationToken cancellationToken = default)
  {
    return await this.dbContext.Set<User>().AnyAsync(cancellationToken);
  }

  /// <inheritdoc/>
  /// <remarks>
  /// Concurrent installations (e.g. on several servers) can't create two administrators: the email of a credential is
  /// unique in the database, so the one that saves the administrator second fails and finds it installed.
  /// Logs a warning if the password is still in the configuration after the installation.
  /// </remarks>
  public async Task<bool> InstallAsync(CancellationToken cancellationToken = default)
  {
    AdministratorOptions administrator = this.options.CurrentValue.Administrator;

    if (await this.IsInstalledAsync(cancellationToken))
    {
      if (!string.IsNullOrEmpty(administrator.Password))
        this.logger.LogWarning("The administrator already exists, remove {Key} from the configuration.", $"{InstallationOptions.SectionName}:Administrator:Password");

      return true;
    }

    if (string.IsNullOrWhiteSpace(administrator.Email) || string.IsNullOrEmpty(administrator.Password))
    {
      this.logger.LogWarning("There are no users. Set {EmailKey} and {PasswordKey} in the configuration to create the administrator.", $"{InstallationOptions.SectionName}:Administrator:Email", $"{InstallationOptions.SectionName}:Administrator:Password");
      return false;
    }

    // The administrator can do anything, so the password isn't weaker than the ones the API requires for the other
    // users.
    if (administrator.Password.Length < Passwords.MinimumLength)
    {
      this.logger.LogError("The administrator isn't created: {PasswordKey} must be at least {MinimumLength} characters long.", $"{InstallationOptions.SectionName}:Administrator:Password", Passwords.MinimumLength);
      return false;
    }

    try
    {
      await this.CreateAdministratorAsync(administrator, cancellationToken);
    }

    // Another installation could just create the administrator (the email is unique), the unsaved one is forgotten.
    catch (DbUpdateException)
    {
      this.dbContext.ChangeTracker.Clear();

      if (await this.IsInstalledAsync(cancellationToken))
        return true;

      throw;
    }

    this.logger.LogInformation("The administrator {Email} is created.", administrator.Email.Trim());
    return true;
  }

  // Creates a user with the administrator role (it's seeded with all the permissions).
  private async Task CreateAdministratorAsync(AdministratorOptions administrator, CancellationToken cancellationToken)
  {
    Role? role = await this.dbContext.Set<Role>().FirstOrDefaultAsync(r => r.Code == Roles.AdministratorCode, cancellationToken);
    this.dbContext.Add(new User {
      Name = string.IsNullOrWhiteSpace(administrator.Name) ? "Administrator" : administrator.Name.Trim(),
      Created = this.timeProvider.GetUtcNow().UtcDateTime,
      Credentials = [
        new Credential {
          CredentialTypeId = CredentialTypes.EmailAndPassword,
          Identifier = EmailNormalizer.Normalize(administrator.Email!),
          Secret = this.passwordHasher.Hash(administrator.Password!)
        }
      ],
      UserRoles = [new UserRole { Role = role }]
    });

    await this.dbContext.SaveChangesAsync(cancellationToken);
  }
}
