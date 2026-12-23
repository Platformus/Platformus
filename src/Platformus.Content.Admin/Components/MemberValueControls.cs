// SPDX-FileCopyrightText: Dmitry Sikorsky <dmitry@sikorsky.pro>
// SPDX-License-Identifier: Apache-2.0

using System.Reflection;

namespace Platformus.Content.Admin.Components;

// Controls of the member values (e.g. the editors), found by their attributes in the assemblies of the content modules
// of the admin panel (see PlatformusContentAdminModule).
internal static class MemberValueControls
{
  private static readonly Lock AddLock = new Lock();

  // The dictionary is replaced (not changed) when the controls of a module are added, so it's read without a lock. The
  // key is the type of the attribute (the kind of the controls) and the control ID.
  private static IReadOnlyDictionary<(Type Kind, string Id), Type> types = new Dictionary<(Type Kind, string Id), Type>();

  // Returns the type of the component of the control of the kind with the ID, or null if there is no such control.
  internal static Type? GetType<TAttribute>(string? id) where TAttribute : MemberValueControlAttribute
  {
    return id != null && types.TryGetValue((typeof(TAttribute), id), out Type? type) ? type : null;
  }

  // Adds the controls of the assemblies. The ones that are already added (e.g. the assembly of two modules) are
  // skipped, and an ID can't be used by another control of the same kind.
  internal static void Add(IEnumerable<Assembly> assemblies)
  {
    lock (AddLock)
    {
      Dictionary<(Type Kind, string Id), Type> newTypes = new Dictionary<(Type Kind, string Id), Type>(types);
      IEnumerable<(MemberValueControlAttribute Attribute, Type Type)> controls = assemblies
        .SelectMany(assembly => assembly.GetTypes())
        .Where(type => type.IsClass && !type.IsAbstract)
        .SelectMany(type => type.GetCustomAttributes<MemberValueControlAttribute>().Select(attribute => (attribute, type)));

      foreach ((MemberValueControlAttribute attribute, Type type) in controls)
      {
        if (newTypes.TryGetValue((attribute.GetType(), attribute.Id), out Type? addedType))
        {
          if (addedType == type)
            continue;

          throw new InvalidOperationException($"There is another control with the ID \"{attribute.Id}\".");
        }

        newTypes.Add((attribute.GetType(), attribute.Id), type);
      }

      types = newTypes;
    }
  }
}
