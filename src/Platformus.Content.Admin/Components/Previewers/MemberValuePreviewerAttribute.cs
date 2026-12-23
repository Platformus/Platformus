// SPDX-FileCopyrightText: Dmitry Sikorsky <dmitry@sikorsky.pro>
// SPDX-License-Identifier: Apache-2.0

namespace Platformus.Content.Admin.Components.Previewers;

/// <summary>
/// Marks a component derived from <see cref="MemberValuePreviewerBase"/> as the previewer of the member values with the
/// given ID (see <see cref="Shared.MemberType.PreviewerId"/>).
/// </summary>
[AttributeUsage(AttributeTargets.Class, Inherited = false)]
public class MemberValuePreviewerAttribute : MemberValueControlAttribute
{
  /// <summary>
  /// Creates an attribute.
  /// </summary>
  /// <param name="id">Previewer ID (e.g. "text").</param>
  public MemberValuePreviewerAttribute(string id) : base(id) { }
}
