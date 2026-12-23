// SPDX-FileCopyrightText: Dmitry Sikorsky <dmitry@sikorsky.pro>
// SPDX-License-Identifier: Apache-2.0

using Platformus.Content.Api.Dto;

namespace Platformus.Content.Admin.ApiClients;

/// <summary>
/// Relation of the objects of another class to the objects of a class, seen from the related objects (e.g. the posts
/// of a category). It's shown as a link to the list of the relating objects filtered by the related one.
/// </summary>
public class ReverseRelation
{
  /// <summary>
  /// Class of the relating objects (e.g. posts), with the members.
  /// </summary>
  public Class Class { get; }

  /// <summary>
  /// Relation member of the relating objects (e.g. the post category).
  /// </summary>
  public Member Member { get; }

  /// <summary>
  /// Link text: the plural name of the class (the name of a singleton), with the member name if the class has several
  /// such relations (e.g. "Posts (Category)").
  /// </summary>
  public string Text { get; }

  /// <summary>
  /// Creates a reverse relation.
  /// </summary>
  /// <param name="class">Class of the relating objects.</param>
  /// <param name="member">Relation member of the relating objects.</param>
  /// <param name="isAmbiguous">
  /// Whether the class has several relations to the same class (then the member name is in the text).
  /// </param>
  public ReverseRelation(Class @class, Member member, bool isAmbiguous)
  {
    string name = @class.PluralName ?? @class.Name ?? string.Empty;

    this.Class = @class;
    this.Member = member;
    this.Text = isAmbiguous ? $"{name} ({member.Name})" : name;
  }

  /// <summary>
  /// Returns the URL of the list of the objects relating to the object (e.g. "/objects/posts?category.equals=5").
  /// </summary>
  /// <param name="objectId">ID of the related object (e.g. the category).</param>
  public string GetListUrl(int objectId)
  {
    return $"/objects/{this.Class.Slug}?{this.Member.Code!.ToLowerInvariant()}.equals={objectId}";
  }
}
