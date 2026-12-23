// SPDX-FileCopyrightText: Dmitry Sikorsky <dmitry@sikorsky.pro>
// SPDX-License-Identifier: Apache-2.0

namespace Platformus.Content.Shared;

/// <summary>
/// Member type IDs and the types themselves (see <see cref="All"/>): how their values are stored, filtered, and sorted,
/// what their members can be, and their parameters. The checks are answered by the types.
/// </summary>
public class MemberTypes
{
  /// <summary>
  /// Yes or no, stored as 0 or 1.
  /// </summary>
  public const string BooleanFlag = "booleanFlag";

  /// <summary>
  /// Integer.
  /// </summary>
  public const string IntegerNumber = "integerNumber";

  /// <summary>
  /// Decimal number.
  /// </summary>
  public const string DecimalNumber = "decimalNumber";

  /// <summary>
  /// Single-line text.
  /// </summary>
  public const string SingleLinePlainText = "singleLinePlainText";

  /// <summary>
  /// Multiline text.
  /// </summary>
  public const string MultilinePlainText = "multilinePlainText";

  /// <summary>
  /// HTML edited with TinyMCE. It's saved sanitized (e.g. without the scripts), so it's safe to show as it is.
  /// </summary>
  public const string Html = "html";

  /// <summary>
  /// URL of the object (e.g. "/about" or "/blog/first-flight"), unique among all the objects, stored in
  /// <c>StringValue</c>. The websites find the objects by it.
  /// </summary>
  public const string Url = "url";

  /// <summary>
  /// One of the options of the member (or several of them), stored in <c>StringValue</c>.
  /// </summary>
  public const string Choice = "choice";

  /// <summary>
  /// Date.
  /// </summary>
  public const string Date = "date";

  /// <summary>
  /// Date and time.
  /// </summary>
  public const string DateTime = "dateTime";

  /// <summary>
  /// File of the file manager, its ID is stored in <c>FileValueId</c>.
  /// </summary>
  public const string File = "file";

  /// <summary>
  /// Image: a file of the file manager, its ID is stored in <c>FileValueId</c>.
  /// </summary>
  public const string Image = "image";

  /// <summary>
  /// Relation to the objects of another class (or the same one): a property per related object, with its ID in
  /// <c>ObjectValueId</c> and its position in <c>DecimalValue</c>.
  /// </summary>
  public const string Relation = "relation";

  private static readonly Lock AddLock = new Lock();

  // The lists are replaced (not changed) when the types of a module are added, so they are read without a lock.
  private static IReadOnlyList<MemberType> types = [
    new BooleanMemberType {
      Id = BooleanFlag,
      Name = "MemberTypes.BooleanFlag",
      Position = 1,
      EditorId = MemberValueEditors.Checkbox,
      ViewerId = MemberValueViewers.Text,
      PreviewerId = MemberValuePreviewers.Text
    },
    new IntegerMemberType {
      Id = IntegerNumber,
      Name = "MemberTypes.IntegerNumber",
      Position = 2,
      EditorId = MemberValueEditors.Number,
      ViewerId = MemberValueViewers.Text,
      PreviewerId = MemberValuePreviewers.Text,
      Parameters = [
        MemberTypeParameters.IsRequiredParameter,
        MemberTypeParameters.MinValueParameter,
        MemberTypeParameters.MaxValueParameter
      ]
    },
    new DecimalMemberType {
      Id = DecimalNumber,
      Name = "MemberTypes.DecimalNumber",
      Position = 3,
      EditorId = MemberValueEditors.Number,
      ViewerId = MemberValueViewers.Text,
      PreviewerId = MemberValuePreviewers.Text,
      Parameters = [
        MemberTypeParameters.IsRequiredParameter,
        MemberTypeParameters.DecimalMinValueParameter,
        MemberTypeParameters.DecimalMaxValueParameter
      ]
    },
    new TextMemberType {
      Id = SingleLinePlainText,
      Name = "MemberTypes.SingleLinePlainText",
      Position = 4,
      EditorId = MemberValueEditors.TextBox,
      ViewerId = MemberValueViewers.Text,
      PreviewerId = MemberValuePreviewers.Text,
      Parameters = [MemberTypeParameters.IsRequiredParameter, MemberTypeParameters.MaxLengthParameter]
    },
    new TextMemberType {
      Id = MultilinePlainText,
      Name = "MemberTypes.MultilinePlainText",
      Position = 5,
      EditorId = MemberValueEditors.TextArea,
      ViewerId = MemberValueViewers.Text,
      PreviewerId = MemberValuePreviewers.Text,
      Parameters = [MemberTypeParameters.IsRequiredParameter, MemberTypeParameters.MaxLengthParameter]
    },
    new HtmlMemberType {
      Id = Html,
      Name = "MemberTypes.Html",
      Position = 6,
      EditorId = MemberValueEditors.Html,
      ViewerId = MemberValueViewers.Html,
      PreviewerId = MemberValuePreviewers.Text
    },
    new UrlMemberType {
      Id = Url,
      Name = "MemberTypes.Url",
      Position = 7,
      EditorId = MemberValueEditors.TextBox,
      ViewerId = MemberValueViewers.Text,
      PreviewerId = MemberValuePreviewers.Text,
      Parameters = [MemberTypeParameters.IsRequiredParameter]
    },
    new ChoiceMemberType {
      Id = Choice,
      Name = "MemberTypes.Choice",
      Position = 8,
      EditorId = MemberValueEditors.Choice,
      ViewerId = MemberValueViewers.Text,
      PreviewerId = MemberValuePreviewers.Text,
      Parameters = [
        MemberTypeParameters.IsMultipleParameter,
        MemberTypeParameters.IsRequiredParameter,
        MemberTypeParameters.MaxCountParameter,
        MemberTypeParameters.OptionsParameter
      ]
    },
    new DateMemberType {
      Id = Date,
      Name = "MemberTypes.Date",
      Position = 9,
      EditorId = MemberValueEditors.Date,
      ViewerId = MemberValueViewers.Text,
      PreviewerId = MemberValuePreviewers.Text,
      Parameters = [MemberTypeParameters.IsRequiredParameter]
    },
    new DateTimeMemberType {
      Id = DateTime,
      Name = "MemberTypes.DateTime",
      Position = 10,
      EditorId = MemberValueEditors.DateTime,
      ViewerId = MemberValueViewers.Text,
      PreviewerId = MemberValuePreviewers.Text,
      Parameters = [MemberTypeParameters.IsRequiredParameter]
    },
    new FileMemberType {
      Id = File,
      Name = "MemberTypes.File",
      Position = 11,
      EditorId = MemberValueEditors.File,
      ViewerId = MemberValueViewers.File,
      PreviewerId = MemberValuePreviewers.Text,
      Parameters = [
        MemberTypeParameters.IsMultipleParameter,
        MemberTypeParameters.IsRequiredParameter,
        MemberTypeParameters.MaxCountParameter,
        MemberTypeParameters.ExtensionsParameter,
        MemberTypeParameters.FolderParameter,
        MemberTypeParameters.SubfolderParameter
      ]
    },
    new FileMemberType {
      Id = Image,
      Name = "MemberTypes.Image",
      Position = 12,
      EditorId = MemberValueEditors.Image,
      ViewerId = MemberValueViewers.Image,
      PreviewerId = MemberValuePreviewers.Text,
      Parameters = [
        MemberTypeParameters.IsMultipleParameter,
        MemberTypeParameters.IsRequiredParameter,
        MemberTypeParameters.MaxCountParameter,
        MemberTypeParameters.WidthParameter,
        MemberTypeParameters.HeightParameter,
        MemberTypeParameters.FolderParameter,
        MemberTypeParameters.SubfolderParameter
      ]
    },
    new RelationMemberType {
      Id = Relation,
      Name = "MemberTypes.Relation",
      Position = 13,
      EditorId = MemberValueEditors.Relation,
      ViewerId = MemberValueViewers.Relation,
      PreviewerId = MemberValuePreviewers.Relation,
      Parameters = [
        MemberTypeParameters.IsMultipleParameter,
        MemberTypeParameters.IsRequiredParameter,
        MemberTypeParameters.MaxCountParameter,
        MemberTypeParameters.ClassParameter
      ]
    }
  ];

  private static IReadOnlyDictionary<string, MemberType> byId = types.ToDictionary(t => t.Id);

  /// <summary>
  /// All the member types: the built-in ones in the order of their positions, then the ones of the modules (see
  /// <see cref="Add"/>).
  /// </summary>
  public static IReadOnlyList<MemberType> All => types;

  /// <summary>
  /// Returns the member type.
  /// </summary>
  /// <param name="memberTypeId">Member type ID.</param>
  /// <returns>Member type, or <c>null</c> if there is no such type.</returns>
  public static MemberType? Get(string? memberTypeId) => memberTypeId != null && byId.TryGetValue(memberTypeId, out MemberType? memberType) ? memberType : null;

  /// <summary>
  /// Returns the kind of the values of the member type.
  /// </summary>
  /// <param name="memberTypeId">Member type ID.</param>
  /// <returns>Kind of the values, or <c>null</c> if there is no such type.</returns>
  public static MemberValueKind? GetValueKind(string? memberTypeId) => Get(memberTypeId)?.ValueKind;

  /// <summary>
  /// Checks whether the values are stored in <c>StringValue</c>.
  /// </summary>
  /// <param name="memberTypeId">Member type ID.</param>
  /// <returns><c>true</c> for the text values (e.g. text, HTML, URL, and choice members).</returns>
  public static bool IsString(string? memberTypeId) => GetValueKind(memberTypeId) == MemberValueKind.Text;

  /// <summary>
  /// Checks whether the values can differ per culture (they are stored in the localized properties then).
  /// The files have the localized alternative texts themselves.
  /// </summary>
  /// <param name="memberTypeId">Member type ID.</param>
  /// <returns><c>true</c> if the type allows it (e.g. text and HTML members).</returns>
  public static bool CanBeLocalizable(string? memberTypeId) => Get(memberTypeId)?.CanBeLocalizable == true;

  /// <summary>
  /// Checks whether a member can have several values (see <see cref="MemberTypeParameters.IsMultiple"/>). Such members
  /// have a property per value, with its position in <c>DecimalValue</c>.
  /// </summary>
  /// <param name="memberTypeId">Member type ID.</param>
  /// <returns><c>true</c> if the type allows it (e.g. choices, files, images, and relations).</returns>
  public static bool CanBeMultiple(string? memberTypeId) => Get(memberTypeId)?.CanBeMultiple == true;

  /// <summary>
  /// Checks whether the values can be the object titles (e.g. in the related object selectors).
  /// </summary>
  /// <param name="memberTypeId">Member type ID.</param>
  /// <returns><c>true</c> if the type allows it (e.g. plain text and URL members).</returns>
  public static bool CanBeTitle(string? memberTypeId) => Get(memberTypeId)?.CanBeTitle == true;

  /// <summary>
  /// Checks whether the values are stored in <c>DecimalValue</c> (Boolean flags as 0 and 1).
  /// </summary>
  /// <param name="memberTypeId">Member type ID.</param>
  /// <returns><c>true</c> for the flags and numbers.</returns>
  public static bool IsDecimal(string? memberTypeId) => GetValueKind(memberTypeId) is MemberValueKind.Boolean or MemberValueKind.Integer or MemberValueKind.Decimal;

  /// <summary>
  /// Checks whether the values are stored in <c>DateTimeValue</c>.
  /// </summary>
  /// <param name="memberTypeId">Member type ID.</param>
  /// <returns><c>true</c> for the dates.</returns>
  public static bool IsDateTime(string? memberTypeId) => GetValueKind(memberTypeId) == MemberValueKind.DateTime;

  /// <summary>
  /// Checks whether the values are the files of the file manager (their IDs are stored in <c>FileValueId</c>).
  /// </summary>
  /// <param name="memberTypeId">Member type ID.</param>
  /// <returns><c>true</c> for the files and images.</returns>
  public static bool IsFile(string? memberTypeId) => GetValueKind(memberTypeId) == MemberValueKind.File;

  /// <summary>
  /// Checks whether the values are related objects. A member can have several properties then.
  /// </summary>
  /// <param name="memberTypeId">Member type ID.</param>
  /// <returns><c>true</c> for the relations.</returns>
  public static bool IsRelation(string? memberTypeId) => GetValueKind(memberTypeId) == MemberValueKind.Relation;

  /// <summary>
  /// Checks whether the objects can be filtered by the values.
  /// </summary>
  /// <param name="memberTypeId">Member type ID.</param>
  /// <returns>
  /// <c>true</c> if the type allows it (e.g. the sortable members and relations, but not HTML, files, and images).
  /// </returns>
  public static bool IsFilterable(string? memberTypeId) => Get(memberTypeId)?.IsFilterable == true;

  /// <summary>
  /// Checks whether the objects can be sorted by the values (unless a member has several values).
  /// </summary>
  /// <param name="memberTypeId">Member type ID.</param>
  /// <returns><c>true</c> if the type allows it (e.g. flags, numbers, plain texts, URLs, choices, and dates).</returns>
  public static bool IsSortable(string? memberTypeId) => Get(memberTypeId)?.IsSortable == true;

  /// <summary>
  /// Adds the member types of a module (see <c>PlatformusContentModule.MemberTypes</c>). A type that is added already
  /// is skipped (e.g. when the application is started again in the same process, as the tests do), and another type
  /// with the same ID isn't allowed.
  /// </summary>
  /// <param name="memberTypes">Member types to add.</param>
  public static void Add(IEnumerable<MemberType> memberTypes)
  {
    lock (AddLock)
    {
      List<MemberType> newTypes = [.. types];
      Dictionary<string, MemberType> newById = new Dictionary<string, MemberType>(byId);

      foreach (MemberType memberType in memberTypes)
      {
        if (newById.TryGetValue(memberType.Id, out MemberType? addedMemberType))
        {
          if (addedMemberType.GetType() == memberType.GetType())
            continue;

          throw new InvalidOperationException($"There is another member type with the ID \"{memberType.Id}\".");
        }

        newTypes.Add(memberType);
        newById.Add(memberType.Id, memberType);
      }

      byId = newById;
      types = newTypes;
    }
  }
}
