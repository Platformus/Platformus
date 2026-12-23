// SPDX-FileCopyrightText: Dmitry Sikorsky <dmitry@sikorsky.pro>
// SPDX-License-Identifier: Apache-2.0

namespace Platformus.Content.Admin.Components.Viewers;

/// <summary>
/// Marks a component derived from <see cref="MemberValueViewerBase"/> as the viewer of the member values with the given
/// ID (see <see cref="Shared.MemberType.ViewerId"/>).
/// </summary>
[AttributeUsage(AttributeTargets.Class, Inherited = false)]
public class MemberValueViewerAttribute : MemberValueControlAttribute
{
  /// <summary>
  /// Creates an attribute.
  /// </summary>
  /// <param name="id">Viewer ID (e.g. "text").</param>
  public MemberValueViewerAttribute(string id) : base(id) { }
}
