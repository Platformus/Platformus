// SPDX-FileCopyrightText: Dmitry Sikorsky <dmitry@sikorsky.pro>
// SPDX-License-Identifier: Apache-2.0

namespace Platformus.Core.Admin;

/// <summary>
/// Parameters of the TinyMCE editor used by the rich text fields of the admin panel (the "TinyMCE" configuration).
/// </summary>
public class TinyMCEOptions
{
  /// <summary>
  /// Name of the configuration section.
  /// </summary>
  public const string SectionName = "TinyMCE";

  /// <summary>
  /// Address of the TinyMCE script, "/tinymce/tinymce.min.js" by default.
  /// </summary>
  public string ScriptSrc { get; set; } = "/tinymce/tinymce.min.js";

  /// <summary>
  /// TinyMCE configuration (the plugins, the toolbar, etc.), see the TinyMCE documentation for the available keys.
  /// It is set in code (e.g. <c>services.Configure&lt;TinyMCEOptions&gt;(o =&gt; o.Configuration["height"] = 500)</c>),
  /// not in the configuration file, because the configuration binder reads all the values as strings, while TinyMCE
  /// expects the booleans and numbers.
  /// </summary>
  public Dictionary<string, object> Configuration { get; set; } = new Dictionary<string, object>
  {
    { "plugins", "lists advlist link autolink anchor image media table charmap fullscreen code" },
    { "menubar", false },
    { "toolbar", "styles bold italic underline | bullist numlist | link unlink image media table charmap | removeformat | fullscreen | code" },
    { "statusbar", false }
  };

  /// <summary>
  /// TinyMCE license key, "gpl" by default (the open source GPL license).
  /// </summary>
  public string LicenseKey { get; set; } = "gpl";
}
