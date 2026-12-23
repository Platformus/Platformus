// SPDX-FileCopyrightText: Dmitry Sikorsky <dmitry@sikorsky.pro>
// SPDX-License-Identifier: Apache-2.0

namespace Platformus.Content.Shared;

/// <summary>
/// Codes of the member parameters and the parameters themselves, the member types of the modules use them too (e.g.
/// <see cref="IsRequiredParameter"/>).
/// </summary>
public class MemberTypeParameters
{
  /// <summary>
  /// Whether a value (or a related object) is required.
  /// </summary>
  public const string IsRequired = "isRequired";

  /// <summary>
  /// Maximum length of a text value.
  /// </summary>
  public const string MaxLength = "maxLength";

  /// <summary>
  /// Minimum value of a number.
  /// </summary>
  public const string MinValue = "minValue";

  /// <summary>
  /// Maximum value of a number.
  /// </summary>
  public const string MaxValue = "maxValue";

  /// <summary>
  /// Image width in pixels. It's stored only, the images aren't checked or resized.
  /// </summary>
  public const string Width = "width";

  /// <summary>
  /// Image height in pixels. It's stored only, the images aren't checked or resized.
  /// </summary>
  public const string Height = "height";

  /// <summary>
  /// Allowed file extensions separated by commas (e.g. "pdf, docx"). Any file is allowed if not set.
  /// </summary>
  public const string Extensions = "extensions";

  /// <summary>
  /// ID of the folder of the file manager the files uploaded to an image or file member are moved to when the object is
  /// saved, the top level if not set. The files are private there if the folder is private (e.g. the CVs the visitors
  /// upload with a form). The files chosen from the file manager stay where they are.
  /// </summary>
  public const string Folder = "folder";

  /// <summary>
  /// Path of the subfolder of <see cref="Folder"/> (of the top level if it isn't set) the uploaded files are moved to,
  /// e.g. "{objectId}" or "{yyyy}-{MM}". "{objectId}" is the object ID, "{yyyy}", "{MM}", and "{dd}" are the date the
  /// object is saved. The missing folders are created (as the private ones in a private folder).
  /// </summary>
  public const string Subfolder = "subfolder";

  /// <summary>
  /// ID of the class of the related objects.
  /// </summary>
  public const string Class = "class";

  /// <summary>
  /// Whether a member can have several values (e.g. tags or images), or only one (e.g. a category). It's for the
  /// members whose types allow it (see <see cref="MemberTypes.CanBeMultiple"/>).
  /// </summary>
  public const string IsMultiple = "isMultiple";

  /// <summary>
  /// Maximum number of the values of a member that can have several ones. Any number is allowed if not set.
  /// </summary>
  public const string MaxCount = "maxCount";

  /// <summary>
  /// Options of a choice member, one per line. They are offered in this order.
  /// </summary>
  public const string Options = "options";

  /// <summary>
  /// <see cref="IsRequired"/> parameter edited with a checkbox.
  /// </summary>
  public static readonly MemberTypeParameter IsRequiredParameter = new MemberTypeParameter(IsRequired, "MemberTypeParameters.IsRequired", MemberTypeParameterEditors.Checkbox);

  /// <summary>
  /// <see cref="MaxLength"/> parameter edited with an integer box.
  /// </summary>
  public static readonly MemberTypeParameter MaxLengthParameter = new MemberTypeParameter(MaxLength, "MemberTypeParameters.MaxLength", MemberTypeParameterEditors.IntegerBox);

  /// <summary>
  /// <see cref="MinValue"/> parameter edited with an integer box.
  /// </summary>
  public static readonly MemberTypeParameter MinValueParameter = new MemberTypeParameter(MinValue, "MemberTypeParameters.MinValue", MemberTypeParameterEditors.IntegerBox);

  /// <summary>
  /// <see cref="MaxValue"/> parameter edited with an integer box.
  /// </summary>
  public static readonly MemberTypeParameter MaxValueParameter = new MemberTypeParameter(MaxValue, "MemberTypeParameters.MaxValue", MemberTypeParameterEditors.IntegerBox);

  /// <summary>
  /// <see cref="MinValue"/> parameter of the decimal numbers, edited with a decimal box.
  /// </summary>
  public static readonly MemberTypeParameter DecimalMinValueParameter = new MemberTypeParameter(MinValue, "MemberTypeParameters.MinValue", MemberTypeParameterEditors.DecimalBox);

  /// <summary>
  /// <see cref="MaxValue"/> parameter of the decimal numbers, edited with a decimal box.
  /// </summary>
  public static readonly MemberTypeParameter DecimalMaxValueParameter = new MemberTypeParameter(MaxValue, "MemberTypeParameters.MaxValue", MemberTypeParameterEditors.DecimalBox);

  /// <summary>
  /// <see cref="Width"/> parameter edited with an integer box.
  /// </summary>
  public static readonly MemberTypeParameter WidthParameter = new MemberTypeParameter(Width, "MemberTypeParameters.Width", MemberTypeParameterEditors.IntegerBox);

  /// <summary>
  /// <see cref="Height"/> parameter edited with an integer box.
  /// </summary>
  public static readonly MemberTypeParameter HeightParameter = new MemberTypeParameter(Height, "MemberTypeParameters.Height", MemberTypeParameterEditors.IntegerBox);

  /// <summary>
  /// <see cref="Extensions"/> parameter edited with a text box.
  /// </summary>
  public static readonly MemberTypeParameter ExtensionsParameter = new MemberTypeParameter(Extensions, "MemberTypeParameters.Extensions", MemberTypeParameterEditors.TextBox);

  /// <summary>
  /// <see cref="Folder"/> parameter edited with a folder select.
  /// </summary>
  public static readonly MemberTypeParameter FolderParameter = new MemberTypeParameter(Folder, "MemberTypeParameters.Folder", MemberTypeParameterEditors.FolderSelect);

  /// <summary>
  /// <see cref="Subfolder"/> parameter edited with a text box.
  /// </summary>
  public static readonly MemberTypeParameter SubfolderParameter = new MemberTypeParameter(Subfolder, "MemberTypeParameters.Subfolder", MemberTypeParameterEditors.TextBox);

  /// <summary>
  /// <see cref="Class"/> parameter edited with a class select.
  /// </summary>
  public static readonly MemberTypeParameter ClassParameter = new MemberTypeParameter(Class, "MemberTypeParameters.Class", MemberTypeParameterEditors.ClassSelect);

  /// <summary>
  /// <see cref="IsMultiple"/> parameter edited with a single or multiple switch.
  /// </summary>
  public static readonly MemberTypeParameter IsMultipleParameter = new MemberTypeParameter(IsMultiple, "MemberTypeParameters.IsMultiple", MemberTypeParameterEditors.SingleOrMultiple);

  /// <summary>
  /// <see cref="MaxCount"/> parameter edited with an integer box.
  /// </summary>
  public static readonly MemberTypeParameter MaxCountParameter = new MemberTypeParameter(MaxCount, "MemberTypeParameters.MaxCount", MemberTypeParameterEditors.IntegerBox);

  /// <summary>
  /// <see cref="Options"/> parameter edited with a text area.
  /// </summary>
  public static readonly MemberTypeParameter OptionsParameter = new MemberTypeParameter(Options, "MemberTypeParameters.Options", MemberTypeParameterEditors.TextArea);

  /// <summary>
  /// Returns the options of a choice member (see <see cref="Options"/>): the trimmed non-empty lines without the
  /// repeated ones.
  /// </summary>
  /// <param name="options">Options, one per line.</param>
  /// <returns>Options in their order.</returns>
  public static string[] ParseOptions(string? options)
  {
    if (string.IsNullOrWhiteSpace(options))
      return [];

    return options!.Split('\n').Select(o => o.Trim()).Where(o => o.Length != 0).Distinct().ToArray();
  }

  /// <summary>
  /// Returns the allowed extensions of the files of a file member (see <see cref="Extensions"/>), without the dots.
  /// </summary>
  /// <param name="extensions">Extensions separated by commas (e.g. "pdf, .docx").</param>
  /// <returns>Extensions in their order.</returns>
  public static string[] ParseExtensions(string? extensions)
  {
    if (string.IsNullOrWhiteSpace(extensions))
      return [];

    return extensions!.Split(',').Select(e => e.Trim().TrimStart('.')).Where(e => e.Length != 0).ToArray();
  }

  /// <summary>
  /// Returns the parameters of the member type (see <see cref="MemberType.Parameters"/>).
  /// </summary>
  /// <param name="memberTypeId">Member type ID.</param>
  /// <returns>Parameters, or an empty list if the type has none.</returns>
  public static IEnumerable<MemberTypeParameter> Get(string? memberTypeId)
  {
    return MemberTypes.Get(memberTypeId)?.Parameters ?? [];
  }
}
