// SPDX-FileCopyrightText: Dmitry Sikorsky <dmitry@sikorsky.pro>
// SPDX-License-Identifier: Apache-2.0

namespace Platformus.Content.Admin.Pages.Objects;

/// <summary>
/// Model of the object form: the fields of the object itself (the values of the members are edited by their editors,
/// see <see cref="MemberValue"/>).
/// </summary>
public class ObjectForm
{
  /// <summary>
  /// Whether the object is published.
  /// </summary>
  public bool IsPublished { get; set; }
}
