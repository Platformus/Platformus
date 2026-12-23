// SPDX-FileCopyrightText: Dmitry Sikorsky <dmitry@sikorsky.pro>
// SPDX-License-Identifier: Apache-2.0

using Microsoft.Extensions.DependencyInjection;
using Platformus.Content.Admin.Components;
using Platformus.Content.Shared;
using Platformus.Core.Admin;

namespace Platformus.Content.Admin;

/// <summary>
/// Module of the admin panel that adds to the content, e.g. its own member types (see <see cref="Shared.MemberTypes"/>)
/// with their controls (the editors, the viewers, and the previewers, found in the assemblies of the module). A module
/// without them is derived from <see cref="PlatformusAdminModule"/>.
/// </summary>
public abstract class PlatformusContentAdminModule : PlatformusAdminModule
{
  /// <summary>
  /// Member types of the module (e.g. a rating), they are added to the built-in ones (see
  /// <see cref="Shared.MemberTypes.All"/>). The server module adds the same ones.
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
    MemberValueControls.Add(this.Assemblies);
  }
}
