// SPDX-FileCopyrightText: Dmitry Sikorsky <dmitry@sikorsky.pro>
// SPDX-License-Identifier: Apache-2.0

using System.Globalization;

namespace Platformus.Content.Shared;

/// <summary>
/// Error of a property value (e.g. a value longer than the maximum length of its member).
/// </summary>
public class PropertyValueError
{
  /// <summary>
  /// Value is required but empty.
  /// </summary>
  public const string Required = "Required";

  /// <summary>
  /// Value is longer than the maximum length.
  /// </summary>
  public const string MaxLength = "MaxLength";

  /// <summary>
  /// Value of an integer number member is not an integer.
  /// </summary>
  public const string Integer = "Integer";

  /// <summary>
  /// Value is less than the minimum.
  /// </summary>
  public const string MinValue = "MinValue";

  /// <summary>
  /// Value is greater than the maximum.
  /// </summary>
  public const string MaxValue = "MaxValue";

  /// <summary>
  /// File extension is not allowed.
  /// </summary>
  public const string Extensions = "Extensions";

  /// <summary>
  /// Value of a choice member isn't one of its options.
  /// </summary>
  public const string Option = "Option";

  /// <summary>
  /// Value of a URL member isn't a valid URL of an object (e.g. it doesn't start with a slash).
  /// </summary>
  public const string Url = "Url";

  /// <summary>
  /// Several values are set (e.g. related objects), but the member allows only one.
  /// </summary>
  public const string Multiple = "Multiple";

  /// <summary>
  /// More values are set than the maximum number.
  /// </summary>
  public const string MaxCount = "MaxCount";

  // Relation errors (checked by the server, as they need the related objects).

  /// <summary>
  /// Some related objects no longer exist or belong to another class.
  /// </summary>
  public const string Class = "Class";

  /// <summary>
  /// The file of an image or file member no longer exists (checked by the server).
  /// </summary>
  public const string MissingFile = "MissingFile";

  /// <summary>
  /// The URL is already used by another object (checked by the server).
  /// </summary>
  public const string UniqueUrl = "UniqueUrl";

  /// <summary>
  /// Error code, one of the constants of this class (e.g. <see cref="Required"/>).
  /// </summary>
  public string Code { get; }

  /// <summary>
  /// Parameter value the error refers to (e.g. maximum length).
  /// </summary>
  public object? Argument { get; }

  /// <summary>
  /// Creates an error with the given code and argument.
  /// </summary>
  public PropertyValueError(string code, object? argument = null)
  {
    this.Code = code;
    this.Argument = argument;
  }

  /// <summary>
  /// Returns the error message for API clients (the admin panel shows its own localized messages). The numbers are in
  /// the invariant culture (e.g. "0.5").
  /// </summary>
  public string GetMessage()
  {
    string? argument = Convert.ToString(this.Argument, CultureInfo.InvariantCulture);

    return this.Code switch {
      Required => "The value is required.",
      MaxLength => $"The value can't be longer than {argument} characters.",
      Integer => "The value must be an integer.",
      MinValue => $"The value can't be less than {argument}.",
      MaxValue => $"The value can't be greater than {argument}.",
      Extensions => $"Allowed file types: {argument}.",
      Option => "The value isn't one of the options.",
      Multiple => "Only one value can be set.",
      MaxCount => $"There can't be more than {argument} values.",
      Class => "Some of the related objects no longer exist or belong to another class.",
      MissingFile => "The file no longer exists.",
      Url => "The URL must start with a slash and can't end with one or contain spaces, \"?\" and \"#\".",
      UniqueUrl => "The URL is already used by another object.",
      _ => this.Code
    };
  }
}
