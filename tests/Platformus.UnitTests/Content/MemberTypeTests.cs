// SPDX-FileCopyrightText: Dmitry Sikorsky <dmitry@sikorsky.pro>
// SPDX-License-Identifier: Apache-2.0

using System.Text.Json;
using Platformus.Content.Shared;

namespace Platformus.UnitTests.Content;

/// <summary>
/// The parsing, reading, and writing of the values by the member types. The values are compared as JSON.
/// </summary>
public class MemberTypeTests
{
  [Theory]
  [InlineData("booleanFlag", "true", "true")]
  [InlineData("booleanFlag", "on", "false")]
  [InlineData("integerNumber", "3", "3")]
  [InlineData("decimalNumber", "384,400.5", "384400.5")]
  [InlineData("decimalNumber", "-273.150", "-273.150")]
  [InlineData("singleLinePlainText", "Mars", "\"Mars\"")]
  [InlineData("date", "1969-07-20", "\"1969-07-20\"")]
  [InlineData("relation", "11", "11")]
  public void TryParse_ValidText_ReturnsValueOfApi(string memberTypeId, string text, string expected)
  {
    Assert.True(MemberTypes.Get(memberTypeId)!.TryParse(text, out object? value));
    Assert.Equal(expected, JsonSerializer.Serialize(value));
  }

  [Theory]
  [InlineData("integerNumber", "")]
  [InlineData("decimalNumber", "far")]
  [InlineData("decimalNumber", "384.400,5")]
  [InlineData("relation", "-3")]
  [InlineData("relation", " 11")]
  public void TryParse_InvalidText_ReturnsFalse(string memberTypeId, string text)
  {
    Assert.False(MemberTypes.Get(memberTypeId)!.TryParse(text, out _));
  }

  [Theory]
  [InlineData("booleanFlag", "true", "1")]
  [InlineData("booleanFlag", "false", "0")]
  [InlineData("integerNumber", "3", "3")]
  [InlineData("decimalNumber", "1.62", "1.62")]
  [InlineData("html", "\"Red planet\"", "\"Red planet\"")]
  [InlineData("date", "\"1969-07-20\"", "\"1969-07-20T00:00:00\"")]
  [InlineData("date", "\"1969-07-20T00:00:00\"", "\"1969-07-20T00:00:00\"")]
  [InlineData("dateTime", "\"1969-07-20T20:17:40Z\"", "\"1969-07-20T20:17:40\"")]
  [InlineData("dateTime", "\"1969-07-20T22:17:40+02:00\"", "\"1969-07-20T20:17:40\"")]
  [InlineData("file", "\"k3f9x2qa\"", "\"k3f9x2qa\"")]
  [InlineData("image", "{\"Id\":\"m4rs0001\",\"url\":\"https://example.com/files/m4rs0001/mars.jpg\"}", "\"m4rs0001\"")]
  [InlineData("relation", "3", "3")]
  [InlineData("choice", "null", "null")]
  public void TryRead_ValidJson_ReturnsStoredValue(string memberTypeId, string json, string expected)
  {
    Assert.True(MemberTypes.Get(memberTypeId)!.TryRead(JsonDocument.Parse(json).RootElement, out object? value));
    Assert.Equal(expected, JsonSerializer.Serialize(value));
  }

  [Theory]
  [InlineData("booleanFlag", "1")]
  [InlineData("decimalNumber", "\"1.62\"")]
  [InlineData("singleLinePlainText", "3")]
  [InlineData("dateTime", "\"next launch\"")]
  [InlineData("dateTime", "\"1969-07-20T20:17:40\"")]
  [InlineData("date", "\"1969-07-20T20:17:40\"")]
  [InlineData("date", "\"1969-07-20T00:00:00Z\"")]
  [InlineData("file", "{\"name\":\"flight-plan.pdf\"}")]
  [InlineData("file", "5")]
  [InlineData("relation", "1.5")]
  [InlineData("relation", "\"3\"")]
  public void TryRead_InvalidJson_ReturnsFalse(string memberTypeId, string json)
  {
    Assert.False(MemberTypes.Get(memberTypeId)!.TryRead(JsonDocument.Parse(json).RootElement, out _));
  }

  [Theory]
  [InlineData("booleanFlag", "true")]
  [InlineData("booleanFlag", "false")]
  [InlineData("integerNumber", "3")]
  [InlineData("decimalNumber", "1.62")]
  [InlineData("multilinePlainText", "\"The red planet.\\nThe fourth from the Sun.\"")]
  [InlineData("url", "\"/blog/first-flight\"")]
  [InlineData("date", "\"1969-07-20T00:00:00\"")]
  [InlineData("dateTime", "\"1969-07-20T20:17:40Z\"")]
  [InlineData("relation", "3")]
  public void Write_ReadValue_ReturnsTheSameValue(string memberTypeId, string json)
  {
    MemberType memberType = MemberTypes.Get(memberTypeId)!;

    Assert.True(memberType.TryRead(JsonDocument.Parse(json).RootElement, out object? value));
    Assert.Equal(json, JsonSerializer.Serialize(memberType.Write(value)));
  }

  [Fact]
  public void Write_NoBooleanValue_ReturnsFalse()
  {
    Assert.Equal(false, MemberTypes.Get(MemberTypes.BooleanFlag)!.Write(null));
  }
}
