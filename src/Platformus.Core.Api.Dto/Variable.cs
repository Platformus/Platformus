// SPDX-FileCopyrightText: Dmitry Sikorsky <dmitry@sikorsky.pro>
// SPDX-License-Identifier: Apache-2.0

using Magicalizer.Api.Dto.Abstractions;
using HttpMethod = Magicalizer.Api.Dto.Abstractions.HttpMethod;

namespace Platformus.Core.Api.Dto;

/// <summary>
/// Configuration variable, available in the app configuration under the "{configuration code}:{variable code}" key
/// (e.g. "Email:SmtpServer").
/// </summary>
[Magicalized("/api/v1/variables")]
[AuthorizedOnly($"{nameof(Variable)}.{nameof(HttpMethod.Get)}", HttpMethod.Get)]
[AuthorizedOnly($"{nameof(Variable)}.{nameof(HttpMethod.Post)}", HttpMethod.Post)]
[AuthorizedOnly($"{nameof(Variable)}.{nameof(HttpMethod.Put)}", HttpMethod.Put)]
[AuthorizedOnly($"{nameof(Variable)}.{nameof(HttpMethod.Patch)}", HttpMethod.Patch)]
[AuthorizedOnly($"{nameof(Variable)}.{nameof(HttpMethod.Delete)}", HttpMethod.Delete)]
public class Variable : IDto<Domain.Models.Variable>
{
  /// <summary>
  /// Variable ID.
  /// </summary>
  public int Id { get; set; }

  /// <summary>
  /// Configuration the variable belongs to.
  /// </summary>
  public Configuration? Configuration { get; set; }

  /// <summary>
  /// Display name.
  /// </summary>
  public string? Name { get; set; }

  /// <summary>
  /// Code, unique within the configuration (e.g. "SmtpServer").
  /// </summary>
  public string? Code { get; set; }

  /// <summary>
  /// Value of the variable.
  /// </summary>
  public string? Value { get; set; }

  /// <summary>
  /// Sort order within the configuration. Assigned automatically if not set.
  /// </summary>
  public int? Position { get; set; }

  /// <summary>
  /// Creates an empty DTO.
  /// </summary>
  public Variable() { }

  /// <summary>
  /// Creates a DTO from the model.
  /// </summary>
  public Variable(Domain.Models.Variable variableModel)
  {
    this.Id = variableModel.Id;
    this.Configuration = variableModel.Configuration == null ? null : new Configuration(variableModel.Configuration);
    this.Name = variableModel.Name;
    this.Code = variableModel.Code;
    this.Value = variableModel.Value;
    this.Position = variableModel.Position;
  }

  /// <inheritdoc/>
  public Domain.Models.Variable ToModel()
  {
    return new Domain.Models.Variable {
      Id = this.Id,
      Configuration = this.Configuration?.ToModel(),
      Name = this.Name,
      Code = this.Code,
      Value = this.Value,
      Position = this.Position
    };
  }
}
