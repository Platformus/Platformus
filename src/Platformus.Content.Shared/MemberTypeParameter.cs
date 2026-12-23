// SPDX-FileCopyrightText: Dmitry Sikorsky <dmitry@sikorsky.pro>
// SPDX-License-Identifier: Apache-2.0

namespace Platformus.Content.Shared;

/// <summary>
/// Parameter of the members of a type, stored in <c>Member.Parameters</c>.
/// </summary>
public class MemberTypeParameter
{
  /// <summary>
  /// Parameter code, the key in the JSON (e.g. "maxLength").
  /// </summary>
  public string Code { get; }

  /// <summary>
  /// Editor in the admin panel, one of <see cref="MemberTypeParameterEditors"/>.
  /// </summary>
  public string Editor { get; }

  /// <summary>
  /// Name of the parameter: a key of the resources of the admin panel (e.g. "MemberTypeParameters.MaxLength").
  /// </summary>
  public string Name { get; }

  /// <summary>
  /// Creates a parameter.
  /// </summary>
  /// <param name="code">Parameter code.</param>
  /// <param name="name">Name of the parameter (a key of the resources of the admin panel).</param>
  /// <param name="editor">Editor, one of <see cref="MemberTypeParameterEditors"/>.</param>
  public MemberTypeParameter(string code, string name, string editor)
  {
    this.Code = code;
    this.Name = name;
    this.Editor = editor;
  }
}
