// SPDX-FileCopyrightText: Dmitry Sikorsky <dmitry@sikorsky.pro>
// SPDX-License-Identifier: Apache-2.0

using System.Globalization;
using Platformus.IntegrationTests.Infrastructure;

namespace Platformus.IntegrationTests.Objects;

/// <summary>
/// The objects the query tests work with (see <see cref="QueryTestsFactory"/>): the tours by their numbers (1-5) and
/// the related objects by their titles (e.g. "Weekends" for a category, "Zero-G" for a tag).
/// </summary>
public record QueryDataSet(TestClass Class, int[] ObjectIds, Dictionary<string, int> RelatedIds)
{
  /// <summary>
  /// Replaces "{1}"-"{5}" in the query with the tour IDs and "{Weekends}", "{Zero-G}" etc. with the related object IDs.
  /// </summary>
  public string Resolve(string query)
  {
    for (int i = 0; i < this.ObjectIds.Length; i++)
      query = query.Replace($"{{{i + 1}}}", this.ObjectIds[i].ToString(CultureInfo.InvariantCulture), StringComparison.Ordinal);

    foreach (KeyValuePair<string, int> relatedId in this.RelatedIds)
      query = query.Replace($"{{{relatedId.Key}}}", relatedId.Value.ToString(CultureInfo.InvariantCulture), StringComparison.Ordinal);

    return query;
  }

  /// <summary>
  /// Returns the IDs of the tours by their numbers (e.g. "1,3").
  /// </summary>
  public List<int> Ids(string numbers)
  {
    return numbers.Split(',', StringSplitOptions.RemoveEmptyEntries).Select(n => this.ObjectIds[int.Parse(n, CultureInfo.InvariantCulture) - 1]).ToList();
  }
}
