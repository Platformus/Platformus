// SPDX-FileCopyrightText: Dmitry Sikorsky <dmitry@sikorsky.pro>
// SPDX-License-Identifier: Apache-2.0

using System.Globalization;
using System.Text.Json;
using Platformus.Content.Admin.Extensions;
using Platformus.Content.Api.Dto;
using Platformus.Content.Shared;

namespace Platformus.Content.Admin.Pages.Objects;

/// <summary>
/// Value of a member of the edited object. It's read from the values of the objects API in all the cultures and
/// written back in the same format (see <see cref="Read"/> and <see cref="Write"/>). Only the properties of the kind of
/// the values of the member type are used (see <see cref="MemberValueKind"/>).
/// </summary>
public class MemberValue
{
  // The IDs of the files the value refers to, until the files themselves are set (see SetFiles).
  private readonly List<string> fileIds = [];

  /// <summary>
  /// Member with the type.
  /// </summary>
  public Member Member { get; }

  /// <summary>
  /// Text, HTML, or single choice value of a member that isn't localizable.
  /// </summary>
  public string? StringValue { get; set; }

  /// <summary>
  /// Values of a localizable member by culture ID (see <see cref="Localized"/>).
  /// </summary>
  public Dictionary<string, LocalizedValue> LocalizedValues { get; } = [];

  /// <summary>
  /// Number value.
  /// </summary>
  public decimal? DecimalValue { get; set; }

  /// <summary>
  /// Boolean flag value.
  /// </summary>
  public bool BooleanValue { get; set; }

  /// <summary>
  /// Date or date-time value.
  /// </summary>
  public DateTime? DateTimeValue { get; set; }

  /// <summary>
  /// ID of the file of a single image or file member.
  /// </summary>
  public string? FileId { get; set; }

  /// <summary>
  /// File of a single image or file member, to show it.
  /// </summary>
  public Core.Api.Dto.File? File { get; set; }

  /// <summary>
  /// Values of a multiple choice member in the order they are checked.
  /// </summary>
  public List<string> Strings { get; } = [];

  /// <summary>
  /// Files of a multiple image or file member in their order.
  /// </summary>
  public List<Core.Api.Dto.File> Files { get; } = [];

  /// <summary>
  /// IDs of the related objects of a relation member in their order.
  /// </summary>
  public List<int> ObjectIds { get; } = [];

  /// <summary>
  /// IDs of the files the value refers to (they are loaded separately and set by <see cref="SetFiles"/>).
  /// </summary>
  public IEnumerable<string> FileIds => this.fileIds;

  /// <summary>
  /// Creates an empty value.
  /// </summary>
  /// <param name="member">Member with the type.</param>
  public MemberValue(Member member)
  {
    this.Member = member;
  }

  /// <summary>
  /// Returns the value of a localizable member in the culture, adding it if it's missing.
  /// </summary>
  /// <param name="cultureId">Culture ID.</param>
  public LocalizedValue Localized(string cultureId)
  {
    if (!this.LocalizedValues.TryGetValue(cultureId, out LocalizedValue? localizedValue))
      this.LocalizedValues[cultureId] = localizedValue = new LocalizedValue();

    return localizedValue;
  }

  /// <summary>
  /// Sets the files of an image or file member in the order of their IDs (the missing ones are skipped).
  /// </summary>
  /// <param name="files">Files by ID.</param>
  public void SetFiles(IReadOnlyDictionary<string, Core.Api.Dto.File> files)
  {
    if (this.Member.IsMultiple())
      this.Files.AddRange(this.fileIds.Where(files.ContainsKey).Select(id => files[id]));

    else this.File = this.FileId != null ? files.GetValueOrDefault(this.FileId) : null;
  }

  /// <summary>
  /// Reads the value from the values of the objects API (in all the cultures).
  /// </summary>
  /// <param name="value">Value of the member, or <c>null</c> if the object has none.</param>
  public void Read(JsonElement? value)
  {
    if (value == null || value.Value.ValueKind is JsonValueKind.Null or JsonValueKind.Undefined) return;

    JsonElement element = value.Value;

    switch (MemberTypes.GetValueKind(this.Member.MemberTypeId))
    {
      case MemberValueKind.Boolean:
        this.BooleanValue = element.ValueKind == JsonValueKind.True;
        break;

      case MemberValueKind.Integer or MemberValueKind.Decimal:
        this.DecimalValue = element.ValueKind == JsonValueKind.Number ? element.GetDecimal() : null;
        break;

      case MemberValueKind.Text when this.Member.IsMultiple():
        this.Strings.AddRange(GetItems(element).Where(i => i.ValueKind == JsonValueKind.String).Select(i => i.GetString()!));
        break;

      case MemberValueKind.Text when this.Member.IsLocalizable && element.ValueKind == JsonValueKind.Object:
        foreach (JsonProperty localization in element.EnumerateObject())
          this.Localized(localization.Name).Value = localization.Value.ValueKind == JsonValueKind.String ? localization.Value.GetString() : null;

        break;

      case MemberValueKind.Text:
        this.StringValue = element.ValueKind == JsonValueKind.String ? element.GetString() : null;
        break;

      // A date is a day of the calendar, a moment is in UTC, so it's edited in the local time.
      case MemberValueKind.DateTime:
        this.DateTimeValue = element.ValueKind == JsonValueKind.String && element.TryGetDateTime(out DateTime dateTime)
          ? this.Member.MemberTypeId == MemberTypes.Date ? dateTime : dateTime.ToLocalTime()
          : null;

        break;

      case MemberValueKind.File:
        this.fileIds.AddRange(GetItems(element).Select(GetFileId).OfType<string>());

        if (!this.Member.IsMultiple())
          this.FileId = this.fileIds.FirstOrDefault();

        break;

      case MemberValueKind.Relation:
        this.ObjectIds.AddRange(GetItems(element).Where(i => i.ValueKind == JsonValueKind.Number).Select(i => i.GetInt32()));
        break;
    }
  }

  /// <summary>
  /// Returns the value to write to the objects API in all the cultures (a localizable value as an object with the
  /// values by culture).
  /// </summary>
  /// <param name="cultureIds">IDs of all the cultures.</param>
  public object? Write(IEnumerable<string> cultureIds)
  {
    return MemberTypes.GetValueKind(this.Member.MemberTypeId) switch {
      MemberValueKind.Boolean => this.BooleanValue,
      MemberValueKind.Integer or MemberValueKind.Decimal => this.DecimalValue,
      MemberValueKind.Text when this.Member.IsMultiple() => this.Strings,
      MemberValueKind.Text when this.Member.IsLocalizable => cultureIds.ToDictionary(c => c, c => GetString(this.Localized(c).Value)),
      MemberValueKind.Text => GetString(this.StringValue),
      MemberValueKind.DateTime => this.WriteDateTime(),
      MemberValueKind.File => this.Member.IsMultiple() ? this.Files.Select(f => f.Id).ToList() : this.File?.Id ?? this.FileId,
      MemberValueKind.Relation => this.Member.IsMultiple() ? this.ObjectIds : this.ObjectIds.Count == 0 ? null : this.ObjectIds[0],
      _ => null
    };
  }

  // A date is written without the time (e.g. "1969-07-20"), a moment is written in UTC (the editor has the local time).
  private string? WriteDateTime()
  {
    if (this.DateTimeValue is not DateTime value)
      return null;

    return this.Member.MemberTypeId == MemberTypes.Date
      ? value.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture)
      : DateTime.SpecifyKind(value, DateTimeKind.Local).ToUniversalTime().ToString("yyyy-MM-dd'T'HH:mm:ss'Z'", CultureInfo.InvariantCulture);
  }

  // A single value or the items of an array.
  private static IEnumerable<JsonElement> GetItems(JsonElement element)
  {
    return element.ValueKind == JsonValueKind.Array ? element.EnumerateArray().ToList() : [element];
  }

  // The ID of a file in the values of an object: an object with the "id" value.
  private static string? GetFileId(JsonElement element)
  {
    return element.ValueKind == JsonValueKind.Object && element.TryGetProperty("id", out JsonElement id) && id.ValueKind == JsonValueKind.String ? id.GetString() : null;
  }

  // An empty text (e.g. a cleared field) is no value.
  private static string? GetString(string? value)
  {
    return string.IsNullOrEmpty(value) ? null : value;
  }
}
