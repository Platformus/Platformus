// SPDX-FileCopyrightText: Dmitry Sikorsky <dmitry@sikorsky.pro>
// SPDX-License-Identifier: Apache-2.0

using Magicalizer.Api.Dto.Abstractions;
using HttpMethod = Magicalizer.Api.Dto.Abstractions.HttpMethod;

namespace Platformus.Core.Api.Dto;

/// <summary>
/// Group of variables stored in the database and exposed as an app configuration section (e.g. "Email"), so the
/// variables are available via <c>IConfiguration</c>.
/// </summary>
[Magicalized("/api/v1/configurations")]
[AuthorizedOnly($"{nameof(Configuration)}.{nameof(HttpMethod.Get)}", HttpMethod.Get)]
[AuthorizedOnly($"{nameof(Configuration)}.{nameof(HttpMethod.Post)}", HttpMethod.Post)]
[AuthorizedOnly($"{nameof(Configuration)}.{nameof(HttpMethod.Put)}", HttpMethod.Put)]
[AuthorizedOnly($"{nameof(Configuration)}.{nameof(HttpMethod.Patch)}", HttpMethod.Patch)]
[AuthorizedOnly($"{nameof(Configuration)}.{nameof(HttpMethod.Delete)}", HttpMethod.Delete)]
public class Configuration : IDto<Domain.Models.Configuration>
{
  /// <summary>
  /// Configuration ID.
  /// </summary>
  public int Id { get; set; }

  /// <summary>
  /// Display name.
  /// </summary>
  public string? Name { get; set; }

  /// <summary>
  /// Unique code, also the configuration section name (e.g. "Email").
  /// </summary>
  public string? Code { get; set; }

  /// <summary>
  /// Sort order. Assigned automatically if not set.
  /// </summary>
  public int? Position { get; set; }

  /// <summary>
  /// Variables of the configuration.
  /// </summary>
  public IEnumerable<Variable>? Variables { get; set; }

  /// <summary>
  /// Creates an empty DTO.
  /// </summary>
  public Configuration() { }

  /// <summary>
  /// Creates a DTO from the model.
  /// </summary>
  public Configuration(Domain.Models.Configuration configurationModel)
  {
    this.Id = configurationModel.Id;
    this.Name = configurationModel.Name;
    this.Code = configurationModel.Code;
    this.Position = configurationModel.Position;
    this.Variables = configurationModel.Variables?.Select(v => new Variable(v)).ToList();
  }

  /// <inheritdoc/>
  /// <remarks>
  /// Related object lists aren't included, they are changed separately.
  /// </remarks>
  public Domain.Models.Configuration ToModel()
  {
    return new Domain.Models.Configuration {
      Id = this.Id,
      Name = this.Name,
      Code = this.Code,
      Position = this.Position
    };
  }
}
