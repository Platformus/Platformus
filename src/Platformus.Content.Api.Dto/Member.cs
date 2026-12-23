// SPDX-FileCopyrightText: Dmitry Sikorsky <dmitry@sikorsky.pro>
// SPDX-License-Identifier: Apache-2.0

using System.Text.Json.Nodes;
using Magicalizer.Api.Dto.Abstractions;
using Platformus.Content.Shared;
using HttpMethod = Magicalizer.Api.Dto.Abstractions.HttpMethod;

namespace Platformus.Content.Api.Dto;

/// <summary>
/// Class member, i.e. a property its objects have (e.g. the news article title).
/// </summary>
[Magicalized("/api/v1/members")]
[AuthorizedOnly($"{nameof(Member)}.{nameof(HttpMethod.Get)}", HttpMethod.Get)]
[AuthorizedOnly($"{nameof(Member)}.{nameof(HttpMethod.Post)}", HttpMethod.Post)]
[AuthorizedOnly($"{nameof(Member)}.{nameof(HttpMethod.Put)}", HttpMethod.Put)]
[AuthorizedOnly($"{nameof(Member)}.{nameof(HttpMethod.Patch)}", HttpMethod.Patch)]
[AuthorizedOnly($"{nameof(Member)}.{nameof(HttpMethod.Delete)}", HttpMethod.Delete)]
public class Member : IDto<Domain.Models.Member>
{
  /// <summary>
  /// Member ID.
  /// </summary>
  public int Id { get; set; }

  /// <summary>
  /// Class the member belongs to.
  /// </summary>
  public Class? Class { get; set; }

  /// <summary>
  /// Display name (e.g. "Title").
  /// </summary>
  public string? Name { get; set; }

  /// <summary>
  /// Code, unique within the class and used in code (e.g. "Title").
  /// </summary>
  public string? Code { get; set; }

  /// <summary>
  /// ID of the member type (e.g. "singleLinePlainText", see <c>MemberTypes</c>).
  /// </summary>
  public string? MemberTypeId { get; set; }

  /// <summary>
  /// Type-specific parameters (e.g. {"isRequired": true, "maxLength": 64}).
  /// </summary>
  public JsonObject? Parameters { get; set; }

  /// <summary>
  /// Whether the values differ per culture (they are stored in the localized properties then).
  /// Only string members can be localizable.
  /// </summary>
  public bool IsLocalizable { get; set; }

  /// <summary>
  /// Whether the values are the object titles (e.g. in the related object selectors).
  /// A class has one such member at most.
  /// </summary>
  public bool IsTitle { get; set; }

  /// <summary>
  /// Whether the member is shown as a column in the admin panel object list.
  /// </summary>
  public bool IsShownInList { get; set; }

  /// <summary>
  /// Whether the objects can be filtered by this member in the admin panel.
  /// </summary>
  public bool IsFilterable { get; set; }

  /// <summary>
  /// Sort order within the class. Assigned automatically if not set.
  /// </summary>
  public int? Position { get; set; }

  /// <summary>
  /// Creates an empty DTO.
  /// </summary>
  public Member() { }

  /// <summary>
  /// Creates a DTO from the model.
  /// </summary>
  public Member(Domain.Models.Member memberModel)
  {
    this.Id = memberModel.Id;
    this.Class = memberModel.Class == null ? null : new Class(memberModel.Class);
    this.Name = memberModel.Name;
    this.Code = memberModel.Code;
    this.MemberTypeId = memberModel.MemberTypeId;
    this.Parameters = JsonParameters.Parse(memberModel.Parameters);
    this.IsLocalizable = memberModel.IsLocalizable;
    this.IsTitle = memberModel.IsTitle;
    this.IsShownInList = memberModel.IsShownInList;
    this.IsFilterable = memberModel.IsFilterable;
    this.Position = memberModel.Position;
  }

  /// <inheritdoc/>
  public Domain.Models.Member ToModel()
  {
    return new Domain.Models.Member {
      Id = this.Id,
      Class = this.Class?.ToModel(),
      Name = this.Name,
      Code = this.Code,
      MemberTypeId = this.MemberTypeId,
      Parameters = this.Parameters?.ToJsonString(),
      IsLocalizable = this.IsLocalizable,
      IsTitle = this.IsTitle,
      IsShownInList = this.IsShownInList,
      IsFilterable = this.IsFilterable,
      Position = this.Position
    };
  }
}
