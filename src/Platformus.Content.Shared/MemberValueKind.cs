// SPDX-FileCopyrightText: Dmitry Sikorsky <dmitry@sikorsky.pro>
// SPDX-License-Identifier: Apache-2.0

namespace Platformus.Content.Shared;

/// <summary>
/// Kind of the values of a member type: where they are stored and how the objects are filtered and sorted by them (see
/// <see cref="MemberType.ValueKind"/>).
/// </summary>
public enum MemberValueKind
{
  /// <summary>
  /// Yes or no, stored in <c>DecimalValue</c> as 0 or 1.
  /// </summary>
  Boolean,

  /// <summary>
  /// Integer, stored in <c>DecimalValue</c>.
  /// </summary>
  Integer,

  /// <summary>
  /// Decimal number, stored in <c>DecimalValue</c>.
  /// </summary>
  Decimal,

  /// <summary>
  /// Text, stored in <c>StringValue</c> (or in the localized properties if the member is localizable).
  /// </summary>
  Text,

  /// <summary>
  /// Date or date and time, stored in <c>DateTimeValue</c>.
  /// </summary>
  DateTime,

  /// <summary>
  /// File of the file manager, its ID is stored in <c>FileValueId</c>.
  /// </summary>
  File,

  /// <summary>
  /// Related object, its ID is stored in <c>ObjectValueId</c>.
  /// </summary>
  Relation
}
