// SPDX-FileCopyrightText: Dmitry Sikorsky <dmitry@sikorsky.pro>
// SPDX-License-Identifier: Apache-2.0

namespace Platformus.Content.Admin.Components;

/// <summary>
/// Marks a component as a control of the member values with the given ID (e.g. an editor, see
/// <see cref="Editors.MemberValueEditorAttribute"/>). The controls are found in the assemblies of the content modules
/// of the admin panel (see <see cref="PlatformusContentAdminModule"/>), so a module adds one just by having it. An ID
/// can't be used twice by the controls of the same kind.
/// </summary>
[AttributeUsage(AttributeTargets.Class, Inherited = false)]
public abstract class MemberValueControlAttribute : Attribute
{
  /// <summary>
  /// Control ID (e.g. "textBox").
  /// </summary>
  public string Id { get; }

  /// <summary>
  /// Creates an attribute.
  /// </summary>
  /// <param name="id">Control ID.</param>
  protected MemberValueControlAttribute(string id)
  {
    this.Id = id;
  }
}
