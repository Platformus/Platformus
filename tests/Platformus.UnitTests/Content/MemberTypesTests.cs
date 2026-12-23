// SPDX-FileCopyrightText: Dmitry Sikorsky <dmitry@sikorsky.pro>
// SPDX-License-Identifier: Apache-2.0

using Platformus.Content.Shared;

namespace Platformus.UnitTests.Content;

/// <summary>
/// The member types and their parameters.
/// </summary>
public class MemberTypesTests
{
  // The capabilities of each type: a new type (or a changed one) must be added here deliberately, so its support in
  // the filters, the sorting, the localization etc. isn't forgotten. The letters: S - string, L - can be localizable,
  // M - can be multiple, T - can be a title, D - decimal, A - date and time, F - file, R - relation, O - sortable,
  // I - filterable.
  [Theory]
  [InlineData("booleanFlag", "DOI")]
  [InlineData("integerNumber", "DOI")]
  [InlineData("decimalNumber", "DOI")]
  [InlineData("singleLinePlainText", "SLTOI")]
  [InlineData("multilinePlainText", "SLTOI")]
  [InlineData("html", "SL")]
  [InlineData("url", "STOI")]
  [InlineData("choice", "SMOI")]
  [InlineData("date", "AOI")]
  [InlineData("dateTime", "AOI")]
  [InlineData("file", "MF")]
  [InlineData("image", "MF")]
  [InlineData("relation", "MRI")]
  [InlineData("unknown", "")]
  public void Predicates_MatchTheCapabilitiesOfTheType(string memberTypeId, string capabilities)
  {
    string actual = string.Concat(
      MemberTypes.IsString(memberTypeId) ? "S" : string.Empty,
      MemberTypes.CanBeLocalizable(memberTypeId) ? "L" : string.Empty,
      MemberTypes.CanBeMultiple(memberTypeId) ? "M" : string.Empty,
      MemberTypes.CanBeTitle(memberTypeId) ? "T" : string.Empty,
      MemberTypes.IsDecimal(memberTypeId) ? "D" : string.Empty,
      MemberTypes.IsDateTime(memberTypeId) ? "A" : string.Empty,
      MemberTypes.IsFile(memberTypeId) ? "F" : string.Empty,
      MemberTypes.IsRelation(memberTypeId) ? "R" : string.Empty,
      MemberTypes.IsSortable(memberTypeId) ? "O" : string.Empty,
      MemberTypes.IsFilterable(memberTypeId) ? "I" : string.Empty
    );

    Assert.Equal(capabilities, actual);
  }

  [Theory]
  [InlineData("booleanFlag", MemberValueKind.Boolean)]
  [InlineData("integerNumber", MemberValueKind.Integer)]
  [InlineData("decimalNumber", MemberValueKind.Decimal)]
  [InlineData("singleLinePlainText", MemberValueKind.Text)]
  [InlineData("multilinePlainText", MemberValueKind.Text)]
  [InlineData("html", MemberValueKind.Text)]
  [InlineData("url", MemberValueKind.Text)]
  [InlineData("choice", MemberValueKind.Text)]
  [InlineData("date", MemberValueKind.DateTime)]
  [InlineData("dateTime", MemberValueKind.DateTime)]
  [InlineData("file", MemberValueKind.File)]
  [InlineData("image", MemberValueKind.File)]
  [InlineData("relation", MemberValueKind.Relation)]
  public void GetValueKind_KnownType_ReturnsKindOfItsValues(string memberTypeId, MemberValueKind valueKind)
  {
    Assert.Equal(valueKind, MemberTypes.GetValueKind(memberTypeId));
  }

  [Theory]
  [InlineData(null)]
  [InlineData("")]
  [InlineData("unknown")]
  public void Get_UnknownType_ReturnsNullAndNoParameters(string? memberTypeId)
  {
    Assert.Null(MemberTypes.Get(memberTypeId));
    Assert.Null(MemberTypes.GetValueKind(memberTypeId));
    Assert.Empty(MemberTypeParameters.Get(memberTypeId));
  }

  // The rules of the capabilities, so a new type can't promise what its values don't support: only the text can be
  // localizable or a title, the sorting needs a single comparable value (text, number, flag, or date) and allows the
  // filtering, and the files can't be filtered by.
  [Fact]
  public void All_EachType_HasCapabilitiesItsValuesSupport()
  {
    Assert.All(MemberTypes.All, mt => {
      Assert.True(!mt.CanBeLocalizable || mt.ValueKind == MemberValueKind.Text, $"{mt.Id} can't be localizable.");
      Assert.True(!mt.CanBeTitle || mt.ValueKind == MemberValueKind.Text, $"{mt.Id} can't be a title.");
      Assert.True(!mt.IsSortable || mt.ValueKind is MemberValueKind.Text or MemberValueKind.Boolean or MemberValueKind.Integer or MemberValueKind.Decimal or MemberValueKind.DateTime, $"{mt.Id} can't be sorted by.");
      Assert.True(!mt.IsSortable || mt.IsFilterable, $"{mt.Id} is sortable, so it must be filterable.");
      Assert.True(!mt.IsFilterable || mt.ValueKind != MemberValueKind.File, $"{mt.Id} can't be filtered by.");
    });
  }

  // The types are stored by their IDs and listed by their positions, the names are the keys of the resources of the
  // admin panel (e.g. "MemberTypes.SingleLinePlainText").
  [Fact]
  public void All_EachType_HasUniqueIdPositionAndName()
  {
    Assert.Equal(MemberTypes.All.Count, MemberTypes.All.Select(mt => mt.Id).Distinct(StringComparer.OrdinalIgnoreCase).Count());
    Assert.Equal(MemberTypes.All.Select(mt => mt.Position).Order(), MemberTypes.All.Select(mt => mt.Position));
    Assert.Equal(MemberTypes.All.Count, MemberTypes.All.Select(mt => mt.Position).Distinct().Count());
    Assert.All(MemberTypes.All, mt => Assert.Equal($"MemberTypes.{char.ToUpperInvariant(mt.Id[0])}{mt.Id[1..]}", mt.Name));
  }

  [Theory]
  [InlineData(null)]
  [InlineData("")]
  [InlineData("not json")]
  [InlineData("[1,2]")]
  [InlineData("{\"isRequired\":\"yes\",\"maxLength\":\"10\",\"options\":5}")]
  [InlineData("{\"maxLength\":1.5}")]
  [InlineData("{\"other\":true}")]
  public void Get_MissingOrInvalidValue_ReturnsDefaultWithoutException(string? parameters)
  {
    Assert.False(JsonParameters.GetBoolean(parameters, "isRequired"));
    Assert.Null(JsonParameters.GetInteger(parameters, "maxLength"));
    Assert.Null(JsonParameters.GetString(parameters, "options"));
  }

  [Fact]
  public void Get_ValidValues_ReturnsThem()
  {
    const string parameters = "{\"isRequired\":true,\"maxLength\":10,\"options\":\"mars\\nvenus\"}";

    Assert.True(JsonParameters.GetBoolean(parameters, "isRequired"));
    Assert.Equal(10, JsonParameters.GetInteger(parameters, "maxLength"));
    Assert.Equal("mars\nvenus", JsonParameters.GetString(parameters, "options"));
    Assert.True(JsonParameters.GetBoolean("{\"IsRequired\":true}", "isRequired"));
  }

  [Fact]
  public void Create_SkipsEmptyValues()
  {
    Dictionary<string, object?> values = new Dictionary<string, object?> { ["isRequired"] = true, ["isMultiple"] = false, ["folder"] = " ", ["maxLength"] = 10, ["class"] = null };

    Assert.Equal("{\"isRequired\":true,\"maxLength\":10}", JsonParameters.Create(values)!.ToJsonString());
    Assert.Null(JsonParameters.Create(new Dictionary<string, object?> { ["isMultiple"] = false }));
  }

  // The types of a module are added to the built-in ones once (the application can be started again in the same
  // process, as the integration tests do), and another type can't take the ID of an added one. The type keeps the rules
  // of the other tests of the class (they read the same list), so it's checked by them too.
  [Fact]
  public void Add_ModuleType_IsAddedOnce()
  {
    TextMemberType starName = new TextMemberType {
      Id = "starName",
      Name = "MemberTypes.StarName",
      Position = 1000,
      EditorId = MemberValueEditors.TextBox,
      ViewerId = MemberValueViewers.Text,
      PreviewerId = MemberValuePreviewers.Text
    };

    MemberTypes.Add([starName]);
    MemberTypes.Add([starName]);

    Assert.Same(starName, MemberTypes.Get("starName"));
    Assert.Single(MemberTypes.All, mt => mt.Id == "starName");
    Assert.Throws<InvalidOperationException>(() => MemberTypes.Add([
      new BooleanMemberType {
        Id = "starName",
        Name = "MemberTypes.StarName",
        Position = 1001,
        EditorId = MemberValueEditors.Checkbox,
        ViewerId = MemberValueViewers.Text,
        PreviewerId = MemberValuePreviewers.Text
      }
    ]));
  }
}
