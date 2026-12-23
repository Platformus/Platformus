// SPDX-FileCopyrightText: Dmitry Sikorsky <dmitry@sikorsky.pro>
// SPDX-License-Identifier: Apache-2.0

using System.Text.Json;
using Platformus.Content.Shared;

namespace Platformus.Content.Admin.ApiClients;

/// <summary>
/// Object as the objects API returns it: the values by the member codes in camel case (ignoring case) and the object
/// fields (see <see cref="ObjectFields"/>).
/// </summary>
public class ObjectData : Dictionary<string, JsonElement>
{
  /// <summary>
  /// Object ID, or 0 if it's missing.
  /// </summary>
  public int Id => this.TryGetValue(ObjectFields.Id, out JsonElement id) ? id.GetInt32() : 0;

  /// <summary>
  /// Whether the object is published.
  /// </summary>
  public bool IsPublished => this.TryGetValue(ObjectFields.IsPublished, out JsonElement isPublished) && isPublished.ValueKind == JsonValueKind.True;

  /// <summary>
  /// When the object was created, in the local time, or null if it's missing.
  /// </summary>
  public DateTime? Created => this.GetLocalTime(ObjectFields.Created);

  /// <summary>
  /// When the object was last changed, in the local time, or null if it's missing.
  /// </summary>
  public DateTime? Modified => this.GetLocalTime(ObjectFields.Modified);

  /// <summary>
  /// Creates the object from the values.
  /// </summary>
  /// <param name="values">Values by keys.</param>
  public ObjectData(IDictionary<string, JsonElement> values) : base(values, StringComparer.OrdinalIgnoreCase) { }

  // The times are in UTC in the API.
  private DateTime? GetLocalTime(string key)
  {
    return this.TryGetValue(key, out JsonElement value) && value.ValueKind == JsonValueKind.String && value.TryGetDateTime(out DateTime dateTime)
      ? dateTime.ToLocalTime()
      : null;
  }
}
