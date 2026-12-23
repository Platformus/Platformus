// SPDX-FileCopyrightText: Dmitry Sikorsky <dmitry@sikorsky.pro>
// SPDX-License-Identifier: Apache-2.0

using System.Text.Json;

namespace Platformus.Content.Shared;

/// <summary>
/// Member type (see <see cref="MemberTypes.All"/>): the kind of its values, what its members can be, and their
/// parameters. The derived classes describe what the values are, what they can do, and how they are parsed, read,
/// written, and checked (e.g. <see cref="TextMemberType"/>), and their instances are the types themselves: their IDs,
/// names, positions, editors, viewers, previewers, and parameters. The code works with the types by it, so a type is
/// described in one place. The types live in the code only, and the members refer to them by the IDs.
/// </summary>
public abstract class MemberType
{
  /// <summary>
  /// Member type ID (e.g. "singleLinePlainText").
  /// </summary>
  public required string Id { get; init; }

  /// <summary>
  /// Localization key of the name (e.g. "MemberTypes.SingleLinePlainText").
  /// </summary>
  public required string Name { get; init; }

  /// <summary>
  /// Position in the lists of the types.
  /// </summary>
  public int Position { get; init; }

  /// <summary>
  /// Editor of the values in the admin panel, one of <see cref="MemberValueEditors"/> or the one of a module.
  /// </summary>
  public required string EditorId { get; init; }

  /// <summary>
  /// Viewer of the values on the object pages of the admin panel, one of <see cref="MemberValueViewers"/> or the one of
  /// a module.
  /// </summary>
  public required string ViewerId { get; init; }

  /// <summary>
  /// Previewer of the values in the object lists of the admin panel, one of <see cref="MemberValuePreviewers"/> or the
  /// one of a module.
  /// </summary>
  public required string PreviewerId { get; init; }

  /// <summary>
  /// Kind of the values: where they are stored and how the objects are filtered and sorted by them.
  /// </summary>
  public abstract MemberValueKind ValueKind { get; }

  /// <summary>
  /// Whether the values can differ per culture (they are stored in the localized properties then).
  /// </summary>
  public virtual bool CanBeLocalizable => false;

  /// <summary>
  /// Whether a member can have several values (see <see cref="MemberTypeParameters.IsMultiple"/>).
  /// </summary>
  public virtual bool CanBeMultiple => false;

  /// <summary>
  /// Whether the values can be the object titles (e.g. in the related object selectors).
  /// </summary>
  public virtual bool CanBeTitle => false;

  /// <summary>
  /// Whether the objects can be filtered by the values.
  /// </summary>
  public virtual bool IsFilterable => false;

  /// <summary>
  /// Whether the objects can be sorted by the values (unless a member has several values).
  /// </summary>
  public virtual bool IsSortable => false;

  /// <summary>
  /// Parameters of the members, stored in <c>Member.Parameters</c>.
  /// </summary>
  public IReadOnlyList<MemberTypeParameter> Parameters { get; init; } = [];

  /// <summary>
  /// Parses the text of a form field (see <c>ObjectFormHandler</c>).
  /// </summary>
  /// <param name="text">Text of the field.</param>
  /// <param name="value">
  /// Value of the API (see <see cref="Write"/>): a Boolean for the flags, a decimal for the numbers, an ID for the
  /// related objects, or the text itself by default (e.g. for the text values and the dates).
  /// </param>
  /// <returns><c>true</c> if the text is parsed.</returns>
  public virtual bool TryParse(string text, out object? value)
  {
    value = text;
    return true;
  }

  /// <summary>
  /// Reads a value of the API: a value of a member, an item of the array if a member has several values, or a
  /// localization if it's localizable.
  /// </summary>
  /// <param name="json">JSON value.</param>
  /// <param name="value">
  /// Value to store: a string for the text values, a decimal for the flags and numbers, a <see cref="DateTime"/> for
  /// the dates, an ID for the files and related objects, or <c>null</c> if the JSON value is <c>null</c>.
  /// </param>
  /// <returns><c>true</c> if the JSON value is a valid value of the type or <c>null</c>.</returns>
  public abstract bool TryRead(JsonElement json, out object? value);

  /// <summary>
  /// Returns the value of the API for a stored value (see <see cref="TryRead"/>).
  /// </summary>
  /// <param name="value">Stored value, or <c>null</c> if there is no value.</param>
  /// <returns>Value of the API. It's the stored one by default (e.g. a string or a date).</returns>
  public virtual object? Write(object? value) => value;

  /// <summary>
  /// Checks a value by the parameters of the member. For a localizable member, each localization is checked separately,
  /// and so is each value of a member that can have several ones (their number is checked separately too).
  /// </summary>
  /// <param name="value">
  /// Value: a string for the text values and the files (the path or the name of the file), a decimal for the flags and
  /// numbers, a <see cref="DateTime"/> for the dates, or <c>null</c> if there is no value.
  /// </param>
  /// <param name="parameters">Member parameters (see <see cref="Parameters"/>).</param>
  /// <returns>Error, or <c>null</c> if the value is valid. There is nothing to check by default.</returns>
  public virtual PropertyValueError? Validate(object? value, string? parameters) => null;
}
