// SPDX-FileCopyrightText: Dmitry Sikorsky <dmitry@sikorsky.pro>
// SPDX-License-Identifier: Apache-2.0

namespace Platformus.Core.Shared;

/// <summary>
/// Codes of the core permissions. Each section has a view permission and a manage one.
/// </summary>
public class Permissions
{
  /// <summary>
  /// Allows to view the files and folders.
  /// </summary>
  public const string FilesView = "Files.View";

  /// <summary>
  /// Allows to manage the files and folders: upload, rename, and delete them (includes viewing).
  /// </summary>
  public const string FilesManage = "Files.Manage";

  /// <summary>
  /// Allows to view the users, credentials, and roles.
  /// </summary>
  public const string AccessView = "Access.View";

  /// <summary>
  /// Allows to manage the users, credentials, and roles (includes viewing).
  /// </summary>
  public const string AccessManage = "Access.Manage";

  /// <summary>
  /// Allows to view the cultures, configurations, and variables.
  /// </summary>
  public const string ConfigurationView = "Configuration.View";

  /// <summary>
  /// Allows to manage the cultures, configurations, and variables (includes viewing).
  /// </summary>
  public const string ConfigurationManage = "Configuration.Manage";
}
