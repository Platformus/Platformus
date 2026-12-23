// SPDX-FileCopyrightText: Dmitry Sikorsky <dmitry@sikorsky.pro>
// SPDX-License-Identifier: Apache-2.0

using Magicalizer.Api.Dto.Abstractions;
using HttpMethod = Magicalizer.Api.Dto.Abstractions.HttpMethod;

namespace Platformus.Content.Api.Dto;

/// <summary>
/// HTTP method of the content API enabled for a class.
/// </summary>
[Magicalized("/api/v1/class-api-methods")]
[AuthorizedOnly($"{nameof(ClassApiMethod)}.{nameof(HttpMethod.Get)}", HttpMethod.Get)]
[AuthorizedOnly($"{nameof(ClassApiMethod)}.{nameof(HttpMethod.Post)}", HttpMethod.Post)]
[AuthorizedOnly($"{nameof(ClassApiMethod)}.{nameof(HttpMethod.Put)}", HttpMethod.Put)]
[AuthorizedOnly($"{nameof(ClassApiMethod)}.{nameof(HttpMethod.Patch)}", HttpMethod.Patch)]
[AuthorizedOnly($"{nameof(ClassApiMethod)}.{nameof(HttpMethod.Delete)}", HttpMethod.Delete)]
public class ClassApiMethod : IDto<Domain.Models.ClassApiMethod>
{
  /// <summary>
  /// Class the method is enabled for.
  /// </summary>
  public Class? Class { get; set; }

  /// <summary>
  /// HTTP method (e.g. "GET").
  /// </summary>
  public string? Method { get; set; }

  /// <summary>
  /// Authorization policy the API users must satisfy (anyone is allowed if not set).
  /// Admin panel users are allowed by their permissions anyway.
  /// </summary>
  public string? PolicyName { get; set; }

  /// <summary>
  /// Creates an empty DTO.
  /// </summary>
  public ClassApiMethod() { }

  /// <summary>
  /// Creates a DTO from the model.
  /// </summary>
  public ClassApiMethod(Domain.Models.ClassApiMethod classApiMethodModel)
  {
    this.Class = classApiMethodModel.Class == null ? null : new Class(classApiMethodModel.Class);
    this.Method = classApiMethodModel.Method;
    this.PolicyName = classApiMethodModel.PolicyName;
  }

  /// <inheritdoc/>
  /// <remarks>
  /// An empty policy name becomes <c>null</c>.
  /// </remarks>
  public Domain.Models.ClassApiMethod ToModel()
  {
    return new Domain.Models.ClassApiMethod {
      Class = this.Class?.ToModel(),
      Method = this.Method,
      PolicyName = string.IsNullOrWhiteSpace(this.PolicyName) ? null : this.PolicyName.Trim()
    };
  }
}
