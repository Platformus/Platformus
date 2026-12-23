// SPDX-FileCopyrightText: Dmitry Sikorsky <dmitry@sikorsky.pro>
// SPDX-License-Identifier: Apache-2.0

namespace Platformus.Core.Api.Caching;

/// <summary>
/// Cached response of the content API: the body with the headers (e.g. the paging ones) and its ETag.
/// </summary>
/// <param name="ContentType">Content type of the body.</param>
/// <param name="Body">Body.</param>
/// <param name="Headers">Headers set by the action (e.g. "Paging-Total-Count").</param>
/// <param name="ETag">Entity tag of the body (in quotes).</param>
public record ContentCacheEntry(string? ContentType, byte[] Body, IReadOnlyList<KeyValuePair<string, string>> Headers, string ETag);
