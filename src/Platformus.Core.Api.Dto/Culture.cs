// SPDX-FileCopyrightText: Dmitry Sikorsky <dmitry@sikorsky.pro>
// SPDX-License-Identifier: Apache-2.0

using Magicalizer.Api.Dto.Abstractions;
using HttpMethod = Magicalizer.Api.Dto.Abstractions.HttpMethod;

namespace Platformus.Core.Api.Dto;

/// <summary>
/// Language the content is localized to.
/// </summary>
[Magicalized("/api/v1/cultures")]
[AuthorizedOnly($"{nameof(Culture)}.{nameof(HttpMethod.Get)}", HttpMethod.Get)]
[AuthorizedOnly($"{nameof(Culture)}.{nameof(HttpMethod.Post)}", HttpMethod.Post)]
[AuthorizedOnly($"{nameof(Culture)}.{nameof(HttpMethod.Put)}", HttpMethod.Put)]
[AuthorizedOnly($"{nameof(Culture)}.{nameof(HttpMethod.Patch)}", HttpMethod.Patch)]
[AuthorizedOnly($"{nameof(Culture)}.{nameof(HttpMethod.Delete)}", HttpMethod.Delete)]
public class Culture : IDto<Domain.Models.Culture>
{
  /// <summary>
  /// Two-letter ISO language code (e.g. "en").
  /// </summary>
  public string Id { get; set; } = null!;

  /// <summary>
  /// Display name (e.g. "English").
  /// </summary>
  public string? Name { get; set; }

  /// <summary>
  /// Whether it's the default culture of the content: the sites and the API use it when the language of the visitor
  /// isn't supported, and the admin panel edits the content in it first. There is one default culture.
  /// </summary>
  public bool IsDefault { get; set; }

  /// <summary>
  /// Creates an empty DTO.
  /// </summary>
  public Culture() { }

  /// <summary>
  /// Creates a DTO from the model.
  /// </summary>
  public Culture(Domain.Models.Culture cultureModel)
  {
    this.Id = cultureModel.Id;
    this.Name = cultureModel.Name;
    this.IsDefault = cultureModel.IsDefault;
  }

  /// <inheritdoc/>
  public Domain.Models.Culture ToModel()
  {
    return new Domain.Models.Culture {
      Id = this.Id,
      Name = this.Name,
      IsDefault = this.IsDefault
    };
  }
}
