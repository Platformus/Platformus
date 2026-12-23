// SPDX-FileCopyrightText: Dmitry Sikorsky <dmitry@sikorsky.pro>
// SPDX-License-Identifier: Apache-2.0

using Platformus.Content.Domain.Models;

namespace Platformus.Content.Domain.Services;

/// <summary>
/// Object (published or not) that has a URL, with its class (see
/// <see cref="ObjectService.GetObjectAtUrlAsync"/>).
/// </summary>
/// <param name="Id">ID of the object.</param>
/// <param name="Class">Class of the object, with the members and API methods.</param>
public record ObjectAtUrl(int Id, Class Class);
