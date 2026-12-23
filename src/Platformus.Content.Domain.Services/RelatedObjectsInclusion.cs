// SPDX-FileCopyrightText: Dmitry Sikorsky <dmitry@sikorsky.pro>
// SPDX-License-Identifier: Apache-2.0

using Platformus.Content.Domain.Models;

namespace Platformus.Content.Domain.Services;

/// <summary>
/// Related objects of a relation member to include in the values of the objects instead of their IDs.
/// </summary>
/// <param name="Member">Relation member.</param>
/// <param name="Class">Class of the related objects, with the members.</param>
/// <param name="Inclusions">Related objects of the related objects to include (e.g. the parent of a product category).</param>
/// <param name="IsPublishedOnly">
/// Whether only the published related objects are included, even if the drafts of the objects themselves are returned
/// (e.g. the user manages the objects, but not the related ones).
/// </param>
public record RelatedObjectsInclusion(Member Member, Class Class, IReadOnlyCollection<RelatedObjectsInclusion>? Inclusions = null, bool IsPublishedOnly = false);
