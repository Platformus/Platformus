// SPDX-FileCopyrightText: Dmitry Sikorsky <dmitry@sikorsky.pro>
// SPDX-License-Identifier: Apache-2.0

using System.Globalization;
using Magicalizer.Api.Dto.Abstractions;
using Platformus.Core.Api.Dto;
using HttpMethod = Magicalizer.Api.Dto.Abstractions.HttpMethod;

namespace Platformus.Content.Api.Dto;

/// <summary>
/// Form field (e.g. email in the feedback form).
/// </summary>
[Magicalized("/api/v1/fields")]
[AuthorizedOnly($"{nameof(Field)}.{nameof(HttpMethod.Get)}", HttpMethod.Get)]
[AuthorizedOnly($"{nameof(Field)}.{nameof(HttpMethod.Post)}", HttpMethod.Post)]
[AuthorizedOnly($"{nameof(Field)}.{nameof(HttpMethod.Put)}", HttpMethod.Put)]
[AuthorizedOnly($"{nameof(Field)}.{nameof(HttpMethod.Patch)}", HttpMethod.Patch)]
[AuthorizedOnly($"{nameof(Field)}.{nameof(HttpMethod.Delete)}", HttpMethod.Delete)]
public class Field : IDto<Domain.Models.Field>
{
  /// <summary>
  /// Field ID.
  /// </summary>
  public int Id { get; set; }

  /// <summary>
  /// Form the field belongs to.
  /// </summary>
  public Form? Form { get; set; }

  /// <summary>
  /// Code, unique within the form (e.g. "Email").
  /// </summary>
  public string? Code { get; set; }

  /// <summary>
  /// Field type.
  /// </summary>
  public FieldType? FieldType { get; set; }

  /// <summary>
  /// Whether the field must be filled in.
  /// </summary>
  public bool IsRequired { get; set; }

  /// <summary>
  /// Extensions of the files a file upload field accepts, separated by commas (e.g. "pdf, docx"). The ones of the
  /// configuration are accepted if not set (see <c>FormOptions.FileExtensions</c>).
  /// </summary>
  public string? FileExtensions { get; set; }

  /// <summary>
  /// Sort order within the form. Assigned automatically if not set.
  /// </summary>
  public int? Position { get; set; }

  /// <summary>
  /// Localizations (the field name in each culture).
  /// </summary>
  public IEnumerable<LocalizedField>? LocalizedFields { get; set; }

  /// <summary>
  /// Options to choose from (radio button and drop-down lists only).
  /// </summary>
  public IEnumerable<FieldOption>? FieldOptions { get; set; }

  /// <summary>
  /// Creates an empty DTO.
  /// </summary>
  public Field() { }

  /// <summary>
  /// Creates a DTO from the model.
  /// </summary>
  public Field(Domain.Models.Field fieldModel)
  {
    this.Id = fieldModel.Id;
    this.Form = fieldModel.Form == null ? null : new Form(fieldModel.Form);
    this.Code = fieldModel.Code;
    this.FieldType = fieldModel.FieldType == null ? null : new FieldType(fieldModel.FieldType);
    this.IsRequired = fieldModel.IsRequired;
    this.FileExtensions = fieldModel.FileExtensions;
    this.Position = fieldModel.Position;
    this.LocalizedFields = fieldModel.LocalizedFields?.Select(lf => new LocalizedField(lf)).ToList();
    this.FieldOptions = fieldModel.FieldOptions?.Select(fo => new FieldOption(fo)).ToList();
  }

  /// <inheritdoc/>
  /// <remarks>
  /// Localizations are included, options are changed separately.
  /// </remarks>
  public Domain.Models.Field ToModel()
  {
    return new Domain.Models.Field {
      Id = this.Id,
      Form = this.Form?.ToModel(),
      Code = this.Code,
      FieldType = this.FieldType?.ToModel(),
      IsRequired = this.IsRequired,
      FileExtensions = this.FileExtensions,
      Position = this.Position,
      LocalizedFields = this.LocalizedFields?.Select(lf => lf.ToModel()),
    };
  }

  /// <summary>
  /// Returns the localization for the current culture, adding an empty one if it is missing.
  /// </summary>
  public LocalizedField Localized()
  {
    return this.Localized(CultureInfo.CurrentCulture.TwoLetterISOLanguageName);
  }

  /// <summary>
  /// Returns the localization for the culture, adding an empty one to <see cref="LocalizedFields"/> if it is missing.
  /// </summary>
  public LocalizedField Localized(string cultureId)
  {
    LocalizedField? localizedField = this.LocalizedFields?.FirstOrDefault(lf => lf.Culture?.Id == cultureId);

    if (localizedField != null)
      return localizedField;

    localizedField = new LocalizedField { Culture = new Culture { Id = cultureId } };
    this.LocalizedFields = (this.LocalizedFields ?? Enumerable.Empty<LocalizedField>()).Append(localizedField).ToList();
    return localizedField;
  }
}
