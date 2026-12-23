// SPDX-FileCopyrightText: Dmitry Sikorsky <dmitry@sikorsky.pro>
// SPDX-License-Identifier: Apache-2.0

using Microsoft.AspNetCore.Components;
using Platformus.Content.Admin.Pages.Objects;
using Platformus.Content.Api.Dto;
using Platformus.Core.Api.Dto;
using Platformus.Core.Shared.Extensions;

namespace Platformus.Content.Admin.Components.Editors;

/// <summary>
/// Base component of an editor of a member value in the object form (see <see cref="MemberValueEditorAttribute"/>).
/// The editor changes the value, and the form checks and saves it.
/// </summary>
public abstract class MemberValueEditorBase : ComponentBase
{
  /// <summary>
  /// Value of the member, the editor changes it.
  /// </summary>
  [Parameter, EditorRequired] public MemberValue Value { get; set; } = default!;

  /// <summary>
  /// Culture of the form, the localizable values are edited in it.
  /// </summary>
  [Parameter, EditorRequired] public Culture Culture { get; set; } = default!;

  /// <summary>
  /// ID of the edited object, or <c>null</c> if a new one is created.
  /// </summary>
  [Parameter] public int? ObjectId { get; set; }

  /// <summary>
  /// Validation error of the values of a member that can have several ones (or a relation), to show under the field.
  /// The errors of the other values are shown by the fields themselves.
  /// </summary>
  [Parameter] public string? Error { get; set; }

  /// <summary>
  /// Is called after the values of a member that can have several ones (or a relation) are changed.
  /// </summary>
  [Parameter] public EventCallback OnChanged { get; set; }

  /// <summary>
  /// Member of the value.
  /// </summary>
  protected Member Member => this.Value.Member;

  /// <summary>
  /// ID of the field, the member code in camel case (e.g. "title").
  /// </summary>
  protected string FieldId => this.Member.Code!.ToCamelCase();

  /// <summary>
  /// ID of the field of a localizable value in the culture of the form (e.g. "titleEn").
  /// </summary>
  protected string LocalizedFieldId => this.FieldId + this.Culture.Id!.ToPascalCase();

  /// <summary>
  /// Returns the editor with the ID.
  /// </summary>
  /// <param name="editorId">Editor ID (see <see cref="Shared.MemberType.EditorId"/>).</param>
  /// <returns>Type of the component, or <c>null</c> if there is no such editor.</returns>
  public static Type? GetEditorType(string? editorId)
  {
    return MemberValueControls.GetType<MemberValueEditorAttribute>(editorId);
  }
}
