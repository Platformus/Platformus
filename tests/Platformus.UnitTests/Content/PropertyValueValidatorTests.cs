// SPDX-FileCopyrightText: Dmitry Sikorsky <dmitry@sikorsky.pro>
// SPDX-License-Identifier: Apache-2.0

using Platformus.Content.Domain.Models;
using Platformus.Content.Shared;

namespace Platformus.UnitTests.Content;

/// <summary>
/// The validation of the property values by the member parameters.
/// </summary>
public class PropertyValueValidatorTests
{
  [Theory]
  // Required values.
  [InlineData("singleLinePlainText", "{\"isRequired\":true}", null, null, "Required")]
  [InlineData("singleLinePlainText", "{\"isRequired\":true}", "   ", null, "Required")]
  [InlineData("singleLinePlainText", "{\"isRequired\":true}", "Mars", null, null)]
  [InlineData("singleLinePlainText", null, null, null, null)]
  [InlineData("integerNumber", "{\"isRequired\":true}", null, null, "Required")]
  [InlineData("date", "{\"isRequired\":true}", null, null, "Required")]
  [InlineData("image", "{\"isRequired\":true}", null, null, "Required")]
  [InlineData("choice", "{\"isRequired\":true,\"options\":\"mars\\nvenus\"}", "", null, "Required")]
  // The length.
  [InlineData("singleLinePlainText", "{\"maxLength\":3}", "Sun", null, null)]
  [InlineData("singleLinePlainText", "{\"maxLength\":3}", "Moon", null, "MaxLength")]
  [InlineData("html", "{\"maxLength\":3}", "Moon", null, "MaxLength")]
  // The numbers.
  [InlineData("integerNumber", null, null, "1.5", "Integer")]
  [InlineData("integerNumber", null, null, "2", null)]
  [InlineData("decimalNumber", null, null, "1.5", null)]
  [InlineData("decimalNumber", "{\"minValue\":0}", null, "0", null)]
  [InlineData("decimalNumber", "{\"minValue\":0}", null, "-0.01", "MinValue")]
  [InlineData("decimalNumber", "{\"minValue\":0.5,\"maxValue\":2.5}", null, "0.5", null)]
  [InlineData("decimalNumber", "{\"minValue\":0.5,\"maxValue\":2.5}", null, "0.49", "MinValue")]
  [InlineData("decimalNumber", "{\"minValue\":0.5,\"maxValue\":2.5}", null, "2.51", "MaxValue")]
  [InlineData("integerNumber", "{\"maxValue\":10}", null, "10", null)]
  [InlineData("integerNumber", "{\"maxValue\":10}", null, "11", "MaxValue")]
  // The files.
  [InlineData("file", "{\"extensions\":\"pdf, .docx\"}", "/briefings/safety.PDF", null, null)]
  [InlineData("file", "{\"extensions\":\"pdf, .docx\"}", "/briefings/safety.docx", null, null)]
  [InlineData("file", "{\"extensions\":\"pdf\"}", "/briefings/safety.exe", null, "Extensions")]
  [InlineData("file", "{\"extensions\":\"pdf\"}", "/briefings.pdf/safety", null, "Extensions")]
  [InlineData("file", null, "/briefings/safety.exe", null, null)]
  // The choices.
  [InlineData("choice", "{\"options\":\"red\\ngreen\"}", "green", null, null)]
  [InlineData("choice", "{\"options\":\"red\\ngreen\"}", "blue", null, "Option")]
  [InlineData("choice", "{\"options\":\" red \\n\\ngreen\"}", "red", null, null)]
  // The URLs.
  [InlineData("url", "{\"isRequired\":true}", "", null, "Required")]
  [InlineData("url", null, null, null, null)]
  [InlineData("url", null, "/", null, null)]
  [InlineData("url", null, "/blog/first-flight", null, null)]
  [InlineData("url", null, "/uk/про-нас", null, null)]
  [InlineData("url", null, "blog", null, "Url")]
  [InlineData("url", null, "/blog/", null, "Url")]
  [InlineData("url", null, "/blog//first-flight", null, "Url")]
  [InlineData("url", null, "/first flight", null, "Url")]
  [InlineData("url", null, "/blog?page=2", null, "Url")]
  [InlineData("url", null, "/blog#comments", null, "Url")]
  [InlineData("url", null, "\\blog", null, "Url")]
  public void Validate_ReturnsExpectedError(string memberTypeId, string? parameters, string? stringValue, string? decimalValue, string? expectedError)
  {
    decimal? number = decimalValue == null ? null : decimal.Parse(decimalValue, System.Globalization.CultureInfo.InvariantCulture);
    PropertyValueError? error = PropertyValueValidator.Validate(memberTypeId, parameters, stringValue, number, null);

    Assert.Equal(expectedError, error?.Code);
  }

  [Theory]
  [InlineData(null, 0, null)]
  [InlineData("{\"isRequired\":true}", 0, "Required")]
  [InlineData(null, 1, null)]
  [InlineData(null, 2, "Multiple")]
  [InlineData("{\"isMultiple\":true}", 5, null)]
  [InlineData("{\"isMultiple\":true,\"maxCount\":3}", 3, null)]
  [InlineData("{\"isMultiple\":true,\"maxCount\":3}", 4, "MaxCount")]
  public void ValidateCount_ReturnsExpectedError(string? parameters, int count, string? expectedError)
  {
    Assert.Equal(expectedError, PropertyValueValidator.ValidateCount(parameters, count)?.Code);
  }
}
