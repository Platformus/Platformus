// SPDX-FileCopyrightText: Dmitry Sikorsky <dmitry@sikorsky.pro>
// SPDX-License-Identifier: Apache-2.0

using Microsoft.AspNetCore.Components;
using Platformus.Content.Admin.ApiClients;
using Platformus.Content.Api.Dto;

namespace Platformus.Content.Admin.Components.Viewers;

/// <summary>
/// Base component of a viewer of a member value on the object page (see <see cref="MemberValueViewerAttribute"/>):
/// the name of the member and its value, or nothing if there is no value. The page loads the files and the related
/// objects of all the members together and passes them to the viewers.
/// </summary>
public abstract class MemberValueViewerBase : ComponentBase
{
  /// <summary>
  /// Member of the value.
  /// </summary>
  [Parameter, EditorRequired] public Member Member { get; set; } = default!;

  /// <summary>
  /// Viewed object with the value.
  /// </summary>
  [Parameter, EditorRequired] public ObjectData Object { get; set; } = default!;

  /// <summary>
  /// Files of an image or file member in their order (with the alternative texts).
  /// </summary>
  [Parameter] public IReadOnlyList<Core.Api.Dto.File> Files { get; set; } = [];

  /// <summary>
  /// Class of the related objects of a relation member, or <c>null</c> if it can't be loaded.
  /// </summary>
  [Parameter] public Class? RelatedClass { get; set; }

  /// <summary>
  /// Titles of the related objects of a relation member by their IDs.
  /// </summary>
  [Parameter] public IReadOnlyDictionary<int, string> RelatedTitles { get; set; } = new Dictionary<int, string>();

  /// <summary>
  /// Returns the viewer with the ID.
  /// </summary>
  /// <param name="viewerId">Viewer ID (see <see cref="Shared.MemberType.ViewerId"/>).</param>
  /// <returns>Type of the component, or <c>null</c> if there is no such viewer.</returns>
  public static Type? GetViewerType(string? viewerId)
  {
    return MemberValueControls.GetType<MemberValueViewerAttribute>(viewerId);
  }
}
