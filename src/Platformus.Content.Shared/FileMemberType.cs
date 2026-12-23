// SPDX-FileCopyrightText: Dmitry Sikorsky <dmitry@sikorsky.pro>
// SPDX-License-Identifier: Apache-2.0

using System.Text.Json;

namespace Platformus.Content.Shared;

/// <summary>
/// Member type whose values are the files of the file manager (e.g. images, see <see cref="MemberValueKind.File"/>).
/// </summary>
public class FileMemberType : MemberType
{
  /// <inheritdoc/>
  public override MemberValueKind ValueKind => MemberValueKind.File;

  /// <inheritdoc/>
  public override bool CanBeMultiple => true;

  /// <inheritdoc/>
  /// <remarks>The value is the ID of the file or an object with it (e.g. the file of an object).</remarks>
  public override bool TryRead(JsonElement json, out object? value)
  {
    if (json.ValueKind == JsonValueKind.Object && TryGetId(json, out JsonElement id))
      json = id;

    value = json.ValueKind == JsonValueKind.String && json.GetString() is { Length: > 0 } fileId ? fileId : null;
    return value != null || json.ValueKind == JsonValueKind.Null;
  }

  /// <inheritdoc/>
  /// <remarks>The value is the name of the file, its extension is checked.</remarks>
  public override PropertyValueError? Validate(object? value, string? parameters)
  {
    string? filename = value as string;

    if (string.IsNullOrEmpty(filename))
      return JsonParameters.GetBoolean(parameters, MemberTypeParameters.IsRequired) ? new PropertyValueError(PropertyValueError.Required) : null;

    string[] extensions = MemberTypeParameters.ParseExtensions(JsonParameters.GetString(parameters, MemberTypeParameters.Extensions));

    if (extensions.Length != 0 && !extensions.Contains(GetExtension(filename), StringComparer.OrdinalIgnoreCase))
      return new PropertyValueError(PropertyValueError.Extensions, string.Join(", ", extensions));

    return null;
  }

  // Gets the ID of an object ignoring the case (e.g. "id" or "Id").
  private static bool TryGetId(JsonElement json, out JsonElement id)
  {
    foreach (JsonProperty property in json.EnumerateObject())
    {
      if (string.Equals(property.Name, "id", StringComparison.OrdinalIgnoreCase))
      {
        id = property.Value;
        return true;
      }
    }

    id = default;
    return false;
  }

  private static string GetExtension(string filename)
  {
    int index = filename.LastIndexOf('.');

    return index == -1 ? string.Empty : filename.Substring(index + 1);
  }
}
