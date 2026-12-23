// SPDX-FileCopyrightText: Dmitry Sikorsky <dmitry@sikorsky.pro>
// SPDX-License-Identifier: Apache-2.0

namespace Platformus.Content.Shared;

/// <summary>
/// Codes of the content module permissions. Each section has a view permission and a manage one.
/// The objects of each class have the permissions of their own too (e.g. "Content.NewsArticle.View"), the content ones
/// include them (see <see cref="Extensions.ClaimsPrincipalExtensions"/>).
/// </summary>
public class Permissions
{
  /// <summary>
  /// Allows to view the objects, menus, and forms.
  /// </summary>
  public const string ContentView = "Content.View";

  /// <summary>
  /// Allows to manage the objects, menus, and forms (includes viewing).
  /// </summary>
  public const string ContentManage = "Content.Manage";

  /// <summary>
  /// Prefix of the content permissions (the ones of the classes included).
  /// </summary>
  public const string ContentPrefix = "Content.";

  /// <summary>
  /// Allows to view the classes and members.
  /// </summary>
  public const string DataModelView = "DataModel.View";

  /// <summary>
  /// Allows to manage the classes, members, and their API methods (includes viewing).
  /// </summary>
  public const string DataModelManage = "DataModel.Manage";

  /// <summary>
  /// Returns the permission to view the objects of a class (e.g. "Content.NewsArticle.View").
  /// </summary>
  /// <param name="classCode">Class code.</param>
  public static string ContentViewOf(string classCode) => $"{ContentPrefix}{classCode}.View";

  /// <summary>
  /// Returns the permission to manage the objects of a class (e.g. "Content.NewsArticle.Manage"), includes viewing them.
  /// </summary>
  /// <param name="classCode">Class code.</param>
  public static string ContentManageOf(string classCode) => $"{ContentPrefix}{classCode}.Manage";
}
