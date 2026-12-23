// SPDX-FileCopyrightText: Dmitry Sikorsky <dmitry@sikorsky.pro>
// SPDX-License-Identifier: Apache-2.0

namespace Platformus.Content.Domain.Services;

/// <summary>
/// URL of a published object (see <see cref="ObjectService.GetPublishedUrlsAsync"/>).
/// </summary>
/// <param name="Url">URL of the object (e.g. "/about").</param>
/// <param name="Modified">Last change time of the object (UTC).</param>
public record ObjectUrl(string Url, DateTime Modified);
