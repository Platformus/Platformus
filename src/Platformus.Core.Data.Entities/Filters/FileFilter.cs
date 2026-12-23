// SPDX-FileCopyrightText: Dmitry Sikorsky <dmitry@sikorsky.pro>
// SPDX-License-Identifier: Apache-2.0

using Magicalizer.Filters.Abstractions;

namespace Platformus.Core.Filters;

/// <summary>
/// Filter for files. Only the conditions that are set are applied.
/// </summary>
public class FileFilter : IFilter
{
  /// <summary>
  /// Filters by ID.
  /// </summary>
  public StringFilter? Id { get; set; }

  /// <summary>
  /// Filters by parent folder ID.
  /// </summary>
  public StringFilter? ParentId { get; set; }

  /// <summary>
  /// Filters by whether it's a folder.
  /// </summary>
  public BooleanFilter? IsFolder { get; set; }

  /// <summary>
  /// Filters by name.
  /// </summary>
  public StringFilter? Name { get; set; }

  /// <summary>
  /// Filters by whether it's private.
  /// </summary>
  public BooleanFilter? IsPrivate { get; set; }

  /// <summary>
  /// Filters by MIME type.
  /// </summary>
  public StringFilter? ContentType { get; set; }

  /// <summary>
  /// Filters by size.
  /// </summary>
  public LongFilter? Size { get; set; }

  /// <summary>
  /// Filters by creation time.
  /// </summary>
  public DateTimeFilter? Created { get; set; }

  /// <summary>
  /// Filters by localized files (any, none, empty, or not empty).
  /// </summary>
  public EnumerableFilter<LocalizedFileFilter>? LocalizedFiles { get; set; }

  /// <summary>
  /// Creates an empty filter.
  /// </summary>
  public FileFilter() { }

  /// <summary>
  /// Creates a filter with the given conditions.
  /// </summary>
  public FileFilter(StringFilter? id = null, StringFilter? parentId = null, BooleanFilter? isFolder = null, StringFilter? name = null, BooleanFilter? isPrivate = null, StringFilter? contentType = null, LongFilter? size = null, DateTimeFilter? created = null, EnumerableFilter<LocalizedFileFilter>? localizedFiles = null)
  {
    this.Id = id;
    this.ParentId = parentId;
    this.IsFolder = isFolder;
    this.Name = name;
    this.IsPrivate = isPrivate;
    this.ContentType = contentType;
    this.Size = size;
    this.Created = created;
    this.LocalizedFiles = localizedFiles;
  }
}
