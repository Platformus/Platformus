// SPDX-FileCopyrightText: Dmitry Sikorsky <dmitry@sikorsky.pro>
// SPDX-License-Identifier: Apache-2.0

using Microsoft.Extensions.DependencyInjection;
using Platformus.Content.Shared;
using Platformus.Core.Domain.Services;

namespace Platformus.Content.Domain.Services;

/// <summary>
/// Module that adds to the content, e.g. its own member types (see <see cref="Shared.MemberTypes"/>). A module without
/// them is derived from <see cref="PlatformusModule"/>.
/// </summary>
public abstract class PlatformusContentModule : PlatformusModule
{
  /// <summary>
  /// Member types of the module (e.g. a rating), they are added to the built-in ones (see
  /// <see cref="Shared.MemberTypes.All"/>).
  /// </summary>
  public virtual IEnumerable<MemberType> MemberTypes => [];

  /// <inheritdoc/>
  protected sealed override void Register(IServiceCollection services)
  {
    this.AddMemberTypes();
  }

  private void AddMemberTypes()
  {
    Shared.MemberTypes.Add(this.MemberTypes);
  }
}
