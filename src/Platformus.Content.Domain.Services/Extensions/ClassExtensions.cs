// SPDX-FileCopyrightText: Dmitry Sikorsky <dmitry@sikorsky.pro>
// SPDX-License-Identifier: Apache-2.0

using FluentValidation;
using FluentValidation.Results;
using Platformus.Content.Domain.Models;

namespace Platformus.Content.Domain.Services.Extensions;

/// <summary>
/// Extensions of <see cref="Class"/>.
/// </summary>
public static class ClassExtensions
{
  /// <summary>
  /// Returns the member with the given code, ignoring case.
  /// </summary>
  /// <param name="class">Class with the members included.</param>
  /// <param name="code">Member code in any case (e.g. "PublicationDate" or "publicationDate").</param>
  /// <returns>Member, or <c>null</c> if there is no such member.</returns>
  public static Member? GetMember(this Class @class, string code)
  {
    return @class.Members?.FirstOrDefault(m => string.Equals(m.Code, code, StringComparison.OrdinalIgnoreCase));
  }

  // Returns the member with the given code, a ValidationException (named by the code) is thrown if there is no such
  // member.
  internal static Member GetRequiredMember(this Class @class, string code)
  {
    return @class.GetMember(code) ?? throw new ValidationException([new ValidationFailure(code, $"There is no member '{code}'.")]);
  }
}
