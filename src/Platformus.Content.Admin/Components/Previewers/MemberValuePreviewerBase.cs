// SPDX-FileCopyrightText: Dmitry Sikorsky <dmitry@sikorsky.pro>
// SPDX-License-Identifier: Apache-2.0

using Microsoft.AspNetCore.Components;
using Platformus.Content.Admin.ApiClients;
using Platformus.Content.Api.Dto;

namespace Platformus.Content.Admin.Components.Previewers;

/// <summary>
/// Base component of a previewer of a member value in a cell of the object list (see
/// <see cref="MemberValuePreviewerAttribute"/>). The list loads the titles of the related objects of all the objects
/// together and passes them to the previewers.
/// </summary>
public abstract class MemberValuePreviewerBase : ComponentBase
{
  /// <summary>
  /// Member of the value.
  /// </summary>
  [Parameter, EditorRequired] public Member Member { get; set; } = default!;

  /// <summary>
  /// Object of the row with the value.
  /// </summary>
  [Parameter, EditorRequired] public ObjectData Object { get; set; } = default!;

  /// <summary>
  /// Titles of the related objects of a relation member by their IDs.
  /// </summary>
  [Parameter] public IReadOnlyDictionary<int, string> RelatedTitles { get; set; } = new Dictionary<int, string>();

  /// <summary>
  /// Returns the previewer with the ID.
  /// </summary>
  /// <param name="previewerId">Previewer ID (see <see cref="Shared.MemberType.PreviewerId"/>).</param>
  /// <returns>Type of the component, or <c>null</c> if there is no such previewer.</returns>
  public static Type? GetPreviewerType(string? previewerId)
  {
    return MemberValueControls.GetType<MemberValuePreviewerAttribute>(previewerId);
  }
}
