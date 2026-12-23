// SPDX-FileCopyrightText: Dmitry Sikorsky <dmitry@sikorsky.pro>
// SPDX-License-Identifier: Apache-2.0

using Microsoft.AspNetCore.Components.Forms;
using Platformus.Core.Shared.Extensions;

namespace Platformus.Core.Admin.Extensions;

/// <summary>
/// Extensions of the Blazor inputs.
/// </summary>
public static class InputBaseExtensions
{
  /// <summary>
  /// Returns the ID of the input element to bind the label to: the "id" attribute if it's set, otherwise the
  /// camel-cased name of the bound property ("Model.Email" becomes "email").
  /// </summary>
  /// <typeparam name="TValue">Value type.</typeparam>
  /// <param name="input">Input.</param>
  /// <returns>ID, or <c>null</c> if the input isn't bound.</returns>
  public static string? GetId<TValue>(this InputBase<TValue> input)
  {
    if (input.AdditionalAttributes?.TryGetValue("id", out object? id) == true && id != null)
      return id.ToString();

    return input.ValueExpression == null ? null : FieldIdentifier.Create(input.ValueExpression).FieldName.ToCamelCase();
  }
}
