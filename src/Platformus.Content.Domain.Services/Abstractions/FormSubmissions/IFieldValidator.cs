// SPDX-FileCopyrightText: Dmitry Sikorsky <dmitry@sikorsky.pro>
// SPDX-License-Identifier: Apache-2.0

namespace Platformus.Content.Domain.Services.Abstractions.FormSubmissions;

/// <summary>
/// Checks the submitted values of the fields of a type (e.g. a captcha), besides the standard checks. A field type
/// refers to its validator by the full name of its C# class (<see cref="Models.FieldType.ValidatorCSharpClassName"/>),
/// so all the fields of the type are checked and a check can't be forgotten. An app adds its own validator by
/// registering it as a service (<c>services.AddScoped&lt;IFieldValidator, PhoneFieldValidator&gt;()</c>) for its field
/// type.
/// </summary>
public interface IFieldValidator
{
  /// <summary>
  /// Checks the value of a field.
  /// </summary>
  /// <param name="value">Submitted value, or <c>null</c> if it's empty.</param>
  /// <param name="cancellationToken">Token to cancel the operation.</param>
  /// <returns><c>true</c> if the value is valid.</returns>
  Task<bool> IsValidAsync(string? value, CancellationToken cancellationToken = default);
}
