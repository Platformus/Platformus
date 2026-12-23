// SPDX-FileCopyrightText: Dmitry Sikorsky <dmitry@sikorsky.pro>
// SPDX-License-Identifier: Apache-2.0

using Platformus.Content.Shared;

namespace Platformus.UnitTests.Content;

/// <summary>
/// The parsing of the member parameters.
/// </summary>
public class MemberTypeParametersTests
{
  [Theory]
  [InlineData("pdf, .docx ,PNG", "pdf,docx,PNG")]
  [InlineData(" , ,", "")]
  [InlineData(null, "")]
  public void ParseExtensions_ReturnsCleanExtensions(string? extensions, string expected)
  {
    Assert.Equal(expected.Split(',', StringSplitOptions.RemoveEmptyEntries), MemberTypeParameters.ParseExtensions(extensions));
  }
}
