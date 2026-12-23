// SPDX-FileCopyrightText: Dmitry Sikorsky <dmitry@sikorsky.pro>
// SPDX-License-Identifier: Apache-2.0

using Magicalizer.Api.Dto.Abstractions;

namespace Platformus.Core.Admin.ApiClients;

/// <summary>
/// Builds an inclusion of nested related objects (e.g. <c>.Add(c => c.Members).ThenAdd(m => m.MemberType).Build()</c>).
/// </summary>
/// <typeparam name="TDto">DTO type.</typeparam>
public class InclusionBuilder<TDto> : PropertyPathBuilder<TDto, Inclusion<TDto>> where TDto : class, IDto
{
  /// <summary>
  /// Creates the builder.
  /// </summary>
  public InclusionBuilder() : base(propertyPath => new Inclusion<TDto>(propertyPath))
  {
  }
}
