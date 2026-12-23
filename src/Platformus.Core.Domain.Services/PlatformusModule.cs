// SPDX-FileCopyrightText: Dmitry Sikorsky <dmitry@sikorsky.pro>
// SPDX-License-Identifier: Apache-2.0

using System.Reflection;
using Microsoft.Extensions.DependencyInjection;

namespace Platformus.Core.Domain.Services;

/// <summary>
/// Module of Platformus (e.g. the content one) or of an application (e.g. the shop of a site): its assemblies and its
/// services. The modules are added by <c>services.AddPlatformus(p => p.AddModule&lt;ContentModule&gt;())</c>, a module
/// is created by Platformus and has no state.
/// </summary>
public abstract class PlatformusModule
{
  /// <summary>
  /// Assemblies whose entities, models, services, DTOs, and validators are found by Magicalizer (e.g.
  /// <c>typeof(Domain.Models.Product).Assembly</c>). Magicalizer finds them in the loaded assemblies only, and getting
  /// an assembly by its type loads it.
  /// </summary>
  public virtual IEnumerable<Assembly> Assemblies => [];

  /// <summary>
  /// Registers the services of the module.
  /// </summary>
  /// <param name="services">Services to add to.</param>
  public virtual void ConfigureServices(IServiceCollection services)
  {
  }

  /// <summary>
  /// Registers what the base class of a kind of modules adds (e.g. the member types of the content modules). It's
  /// called before <see cref="ConfigureServices"/>, so a derived module doesn't have to call the base one.
  /// </summary>
  /// <param name="services">Services to add to.</param>
  protected internal virtual void Register(IServiceCollection services)
  {
  }
}
