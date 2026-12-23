// SPDX-FileCopyrightText: Dmitry Sikorsky <dmitry@sikorsky.pro>
// SPDX-License-Identifier: Apache-2.0

namespace Platformus.Content.Admin.Pages.Objects;

/// <summary>
/// Value of a localizable member in a culture (a class, so the fields can be bound to it).
/// </summary>
public class LocalizedValue
{
  /// <summary>
  /// Value.
  /// </summary>
  public string? Value { get; set; }
}
