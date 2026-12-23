// SPDX-FileCopyrightText: Dmitry Sikorsky <dmitry@sikorsky.pro>
// SPDX-License-Identifier: Apache-2.0

using System.Globalization;
using System.Text.Json;

namespace Platformus.Content.Shared;

/// <summary>
/// Member type whose values are related objects (see <see cref="MemberValueKind.Relation"/>).
/// </summary>
public class RelationMemberType : MemberType
{
  /// <inheritdoc/>
  public override MemberValueKind ValueKind => MemberValueKind.Relation;

  /// <inheritdoc/>
  public override bool CanBeMultiple => true;

  /// <inheritdoc/>
  public override bool IsFilterable => true;

  /// <inheritdoc/>
  /// <remarks>The ID is digits only.</remarks>
  public override bool TryParse(string text, out object? value)
  {
    value = int.TryParse(text, NumberStyles.None, CultureInfo.InvariantCulture, out int objectId) ? objectId : null;
    return value != null;
  }

  /// <inheritdoc/>
  /// <remarks>The value is the ID of the related object.</remarks>
  public override bool TryRead(JsonElement json, out object? value)
  {
    value = json.ValueKind == JsonValueKind.Number && json.TryGetInt32(out int objectId) ? objectId : null;
    return value != null || json.ValueKind == JsonValueKind.Null;
  }
}
