// SPDX-FileCopyrightText: Dmitry Sikorsky <dmitry@sikorsky.pro>
// SPDX-License-Identifier: Apache-2.0

namespace Platformus.Content.Api.Dto;

/// <summary>
/// What the import of a <see cref="DataModel"/> does: the classes and members it creates and skips, and the errors that
/// prevent it. Nothing is imported if there is an error.
/// </summary>
public class DataModelImportPlan
{
  /// <summary>
  /// Errors of the whole file (e.g. an unknown format).
  /// </summary>
  public List<string> Errors { get; set; } = [];

  /// <summary>
  /// Classes in the order of the file.
  /// </summary>
  public List<DataModelImportPlanClass> Classes { get; set; } = [];

  /// <summary>
  /// Whether the data model can be imported (there are no errors).
  /// </summary>
  public bool IsValid => this.Errors.Count == 0 && this.Classes.All(c => c.Errors.Count == 0 && c.Members.All(m => m.Errors.Count == 0));

  /// <summary>
  /// Whether the import changes anything (some classes or members are created).
  /// </summary>
  public bool HasChanges => this.Classes.Any(c => c.Action == DataModelImportActions.Create || c.Members.Any(m => m.Action == DataModelImportActions.Create));
}
