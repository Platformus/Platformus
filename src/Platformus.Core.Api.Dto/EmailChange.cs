// SPDX-FileCopyrightText: Dmitry Sikorsky <dmitry@sikorsky.pro>
// SPDX-License-Identifier: Apache-2.0

namespace Platformus.Core.Api.Dto;

/// <summary>
/// Confirmation of the new email by the link from the email sent to it.
/// </summary>
public class EmailChange
{
  /// <summary>
  /// Token from the link.
  /// </summary>
  public string? Token { get; set; }
}
