// SPDX-FileCopyrightText: Dmitry Sikorsky <dmitry@sikorsky.pro>
// SPDX-License-Identifier: Apache-2.0

namespace Platformus.Content.Api.Dto;

/// <summary>
/// Data model (the classes with their members and API methods) exported from one server to be imported on another one
/// (e.g. from a development one to the production one).
/// The classes are referenced by the codes, not the IDs, as the IDs differ between the servers (e.g. the related class
/// of a relation member is the code in its parameters).
/// </summary>
public class DataModel
{
  /// <summary>
  /// Format of the files, the other ones aren't imported.
  /// </summary>
  public const string FormatName = "platformus-data-model";

  /// <summary>
  /// Current version of the format.
  /// </summary>
  public const int CurrentVersion = 1;

  /// <summary>
  /// Format, <see cref="FormatName"/>.
  /// </summary>
  public string? Format { get; set; } = FormatName;

  /// <summary>
  /// Version of the format, <see cref="CurrentVersion"/>.
  /// </summary>
  public int Version { get; set; } = CurrentVersion;

  /// <summary>
  /// Classes.
  /// </summary>
  public List<DataModelClass>? Classes { get; set; }
}
