// SPDX-FileCopyrightText: Dmitry Sikorsky <dmitry@sikorsky.pro>
// SPDX-License-Identifier: Apache-2.0

namespace Platformus.Content.Admin.Components.Editors;

/// <summary>
/// Marks a component derived from <see cref="MemberValueEditorBase"/> as the editor of the member values with the given
/// ID (see <see cref="Shared.MemberType.EditorId"/>).
/// </summary>
[AttributeUsage(AttributeTargets.Class, Inherited = false)]
public class MemberValueEditorAttribute : MemberValueControlAttribute
{
  /// <summary>
  /// Creates an attribute.
  /// </summary>
  /// <param name="id">Editor ID (e.g. "textBox").</param>
  public MemberValueEditorAttribute(string id) : base(id) { }
}
