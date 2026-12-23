// SPDX-FileCopyrightText: Dmitry Sikorsky <dmitry@sikorsky.pro>
// SPDX-License-Identifier: Apache-2.0

using System.Text.Json.Nodes;
using Magicalizer.Api.Dto.Abstractions;
using Platformus.Content.Shared;
using HttpMethod = Magicalizer.Api.Dto.Abstractions.HttpMethod;

namespace Platformus.Content.Api.Dto;

/// <summary>
/// Handler of the submissions of a form (e.g. sends them by email). The handlers of a form are run one by one.
/// </summary>
[Magicalized("/api/v1/form-handlers")]
[AuthorizedOnly($"{nameof(FormHandler)}.{nameof(HttpMethod.Get)}", HttpMethod.Get)]
[AuthorizedOnly($"{nameof(FormHandler)}.{nameof(HttpMethod.Post)}", HttpMethod.Post)]
[AuthorizedOnly($"{nameof(FormHandler)}.{nameof(HttpMethod.Put)}", HttpMethod.Put)]
[AuthorizedOnly($"{nameof(FormHandler)}.{nameof(HttpMethod.Patch)}", HttpMethod.Patch)]
[AuthorizedOnly($"{nameof(FormHandler)}.{nameof(HttpMethod.Delete)}", HttpMethod.Delete)]
public class FormHandler : IDto<Domain.Models.FormHandler>
{
  /// <summary>
  /// Handler ID.
  /// </summary>
  public int Id { get; set; }

  /// <summary>
  /// Form the handler belongs to.
  /// </summary>
  public Form? Form { get; set; }

  /// <summary>
  /// Full name of the C# class of the handler (e.g. "Platformus.Content.Domain.Services.FormSubmissions.EmailFormHandler",
  /// see <see cref="FormHandlerType"/>).
  /// </summary>
  public string? CSharpClassName { get; set; }

  /// <summary>
  /// Parameters of the handler (e.g. {"recipients": "info@example.com"}), their codes are set by the
  /// handler (see <see cref="FormHandlerType.Parameters"/>).
  /// </summary>
  public JsonObject? Parameters { get; set; }

  /// <summary>
  /// Order the handlers of the form are run in. Assigned automatically if not set.
  /// </summary>
  public int? Position { get; set; }

  /// <summary>
  /// Creates an empty DTO.
  /// </summary>
  public FormHandler() { }

  /// <summary>
  /// Creates a DTO from the model.
  /// </summary>
  public FormHandler(Domain.Models.FormHandler formHandlerModel)
  {
    this.Id = formHandlerModel.Id;
    this.Form = formHandlerModel.Form == null ? null : new Form(formHandlerModel.Form);
    this.CSharpClassName = formHandlerModel.CSharpClassName;
    this.Parameters = JsonParameters.Parse(formHandlerModel.Parameters);
    this.Position = formHandlerModel.Position;
  }

  /// <inheritdoc/>
  public Domain.Models.FormHandler ToModel()
  {
    return new Domain.Models.FormHandler {
      Id = this.Id,
      Form = this.Form?.ToModel(),
      CSharpClassName = this.CSharpClassName,
      Parameters = this.Parameters?.ToJsonString(),
      Position = this.Position
    };
  }
}
