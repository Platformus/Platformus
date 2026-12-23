// SPDX-FileCopyrightText: Dmitry Sikorsky <dmitry@sikorsky.pro>
// SPDX-License-Identifier: Apache-2.0

using Platformus.Content.Shared;

namespace Platformus.Content.Api.Dto;

/// <summary>
/// Form handler available on the server: a standard one or the one added by the app. The admin panel offers them for
/// the forms.
/// </summary>
public class FormHandlerType
{
  /// <summary>
  /// Full name of the C# class of the handler, it's stored in <see cref="FormHandler.CSharpClassName"/>.
  /// </summary>
  public string? CSharpClassName { get; set; }

  /// <summary>
  /// Name of the handler: a key of the resources of the admin panel or the text itself.
  /// </summary>
  public string? Name { get; set; }

  /// <summary>
  /// Parameters of the handler, their values are stored in <see cref="FormHandler.Parameters"/>.
  /// </summary>
  public IEnumerable<FormHandlerParameter>? Parameters { get; set; }
}
