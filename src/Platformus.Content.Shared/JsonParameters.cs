// SPDX-FileCopyrightText: Dmitry Sikorsky <dmitry@sikorsky.pro>
// SPDX-License-Identifier: Apache-2.0

using System.Text.Json;
using System.Text.Json.Nodes;

namespace Platformus.Content.Shared;

/// <summary>
/// Reads and writes the parameters of the members and the form handlers: a JSON object (e.g.
/// {"isRequired":true,"maxLength":64}) that is stored as a string and is an object in the API. The codes are read
/// case-insensitively.
/// </summary>
public static class JsonParameters
{
  /// <summary>
  /// Returns the Boolean parameter, or <c>false</c> if it is not set.
  /// </summary>
  public static bool GetBoolean(string? parameters, string code)
  {
    return ReadBoolean(ToElement(parameters), code);
  }

  /// <inheritdoc cref="GetBoolean(string?, string)"/>
  public static bool GetBoolean(JsonObject? parameters, string code)
  {
    return ReadBoolean(ToElement(parameters), code);
  }

  /// <summary>
  /// Returns the decimal parameter, or <c>null</c> if it is not set or is not a number.
  /// </summary>
  public static decimal? GetDecimal(string? parameters, string code)
  {
    return ReadDecimal(ToElement(parameters), code);
  }

  /// <inheritdoc cref="GetDecimal(string?, string)"/>
  public static decimal? GetDecimal(JsonObject? parameters, string code)
  {
    return ReadDecimal(ToElement(parameters), code);
  }

  /// <summary>
  /// Returns the integer parameter, or <c>null</c> if it is not set or is not an integer.
  /// </summary>
  public static int? GetInteger(string? parameters, string code)
  {
    return ReadInteger(ToElement(parameters), code);
  }

  /// <inheritdoc cref="GetInteger(string?, string)"/>
  public static int? GetInteger(JsonObject? parameters, string code)
  {
    return ReadInteger(ToElement(parameters), code);
  }

  /// <summary>
  /// Returns the string parameter, or <c>null</c> if it is not set.
  /// </summary>
  public static string? GetString(string? parameters, string code)
  {
    return ReadString(ToElement(parameters), code);
  }

  /// <inheritdoc cref="GetString(string?, string)"/>
  public static string? GetString(JsonObject? parameters, string code)
  {
    return ReadString(ToElement(parameters), code);
  }

  /// <summary>
  /// Creates the parameters from the values, skipping the empty ones (null, false, or an empty string).
  /// </summary>
  /// <param name="values">Values by the codes.</param>
  /// <returns>Parameters, or <c>null</c> if nothing is left.</returns>
  public static JsonObject? Create(IDictionary<string, object?> values)
  {
    JsonObject parameters = [];

    foreach (KeyValuePair<string, object?> value in values.Where(v => v.Value != null && v.Value is not false && !(v.Value is string s && string.IsNullOrWhiteSpace(s))))
      parameters[value.Key] = JsonSerializer.SerializeToNode(value.Value);

    return parameters.Count == 0 ? null : parameters;
  }

  /// <summary>
  /// Parses the stored parameters (e.g. for the API).
  /// </summary>
  /// <param name="parameters">Parameters as a string.</param>
  /// <returns>Parameters, or <c>null</c> if they aren't set or aren't a JSON object.</returns>
  public static JsonObject? Parse(string? parameters)
  {
    if (string.IsNullOrEmpty(parameters))
      return null;

    try
    {
      return JsonNode.Parse(parameters) as JsonObject;
    }

    catch (JsonException)
    {
      return null;
    }
  }

  private static bool ReadBoolean(JsonElement? parameters, string code)
  {
    return TryGet(parameters, code, out JsonElement value) && value.ValueKind == JsonValueKind.True;
  }

  private static decimal? ReadDecimal(JsonElement? parameters, string code)
  {
    return TryGet(parameters, code, out JsonElement value) && value.ValueKind == JsonValueKind.Number && value.TryGetDecimal(out decimal result) ? result : null;
  }

  private static int? ReadInteger(JsonElement? parameters, string code)
  {
    return TryGet(parameters, code, out JsonElement value) && value.ValueKind == JsonValueKind.Number && value.TryGetInt32(out int result) ? result : null;
  }

  private static string? ReadString(JsonElement? parameters, string code)
  {
    return TryGet(parameters, code, out JsonElement value) && value.ValueKind == JsonValueKind.String ? value.GetString() : null;
  }

  private static JsonElement? ToElement(string? parameters)
  {
    if (string.IsNullOrEmpty(parameters))
      return null;

    try
    {
      using JsonDocument document = JsonDocument.Parse(parameters);

      return document.RootElement.Clone();
    }

    catch (JsonException)
    {
      return null;
    }
  }

  private static JsonElement? ToElement(JsonObject? parameters)
  {
    return parameters == null ? null : JsonSerializer.SerializeToElement(parameters);
  }

  private static bool TryGet(JsonElement? parameters, string code, out JsonElement value)
  {
    value = default;

    if (parameters?.ValueKind != JsonValueKind.Object)
      return false;

    // The codes are case-insensitive, as the parameters can be written by hand (e.g. "IsRequired").
    foreach (JsonProperty property in parameters.Value.EnumerateObject())
    {
      if (string.Equals(property.Name, code, StringComparison.OrdinalIgnoreCase))
      {
        value = property.Value;
        return true;
      }
    }

    return false;
  }
}
