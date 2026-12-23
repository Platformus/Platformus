// SPDX-FileCopyrightText: Dmitry Sikorsky <dmitry@sikorsky.pro>
// SPDX-License-Identifier: Apache-2.0

using System.Reflection;
using Magicalizer.Api.Dto.Abstractions;
using HttpMethod = Magicalizer.Api.Dto.Abstractions.HttpMethod;

namespace Platformus.Core.Api.Authorization;

/// <summary>
/// Finds the names of the authorization policies of the DTOs. The names are taken from the
/// <see cref="AuthorizedOnlyAttribute"/> attributes of the DTOs (the same ones Magicalizer applies to their
/// controllers), so they are specified in a single place and can have any format.
/// </summary>
public static class PlatformusPolicies
{
  /// <summary>
  /// Gets the name of the policy that is applied to the specified HTTP method of the DTO's controller.
  /// </summary>
  /// <typeparam name="TDto">DTO type.</typeparam>
  /// <param name="httpMethod">HTTP method (a specific one, not <see cref="HttpMethod.Any"/>).</param>
  /// <returns>Name of the policy.</returns>
  /// <exception cref="InvalidOperationException">The DTO has no policy for the HTTP method, or it has more than one.</exception>
  public static string Of<TDto>(HttpMethod httpMethod) where TDto : IDto => Of(typeof(TDto), httpMethod);

  /// <summary>
  /// Gets the name of the policy that is applied to the specified HTTP method of the DTO's controller.
  /// </summary>
  /// <param name="dtoType">DTO type.</param>
  /// <param name="httpMethod">HTTP method (a specific one, not <see cref="HttpMethod.Any"/>).</param>
  /// <returns>Name of the policy.</returns>
  /// <exception cref="InvalidOperationException">The DTO has no policy for the HTTP method, or it has more than one.</exception>
  public static string Of(Type dtoType, HttpMethod httpMethod)
  {
    if (httpMethod == HttpMethod.Any)
      throw new ArgumentException("A specific HTTP method is required, as each one can have its own policy.", nameof(httpMethod));

    // The same rule Magicalizer uses: an attribute applies to its own HTTP method or, if it's specified for any one, to
    // all of them.
    List<string> policyNames = dtoType.GetCustomAttributes<AuthorizedOnlyAttribute>()
      .Where(a => a.HttpMethod == HttpMethod.Any || a.HttpMethod == httpMethod)
      .Select(a => a.PolicyName)
      .Distinct()
      .ToList();

    if (policyNames.Count == 0)
      throw new InvalidOperationException($"DTO {dtoType.Name} has no AuthorizedOnly attribute for the {httpMethod} method, so it has no policy for it.");

    // All the policies must be satisfied then, so it is unclear which one is meant.
    if (policyNames.Count > 1)
      throw new InvalidOperationException(
        $"DTO {dtoType.Name} has several AuthorizedOnly attributes for the {httpMethod} method ({string.Join(", ", policyNames)}), so the policy must be specified by its name."
      );

    return policyNames[0];
  }
}
