// SPDX-FileCopyrightText: Dmitry Sikorsky <dmitry@sikorsky.pro>
// SPDX-License-Identifier: Apache-2.0

using Platformus.Core.Shared.Extensions;

namespace Platformus.UnitTests.Core;

/// <summary>
/// The codes and the slugs made from the names (e.g. by the admin panel when a class is created), and the kebab case.
/// </summary>
public class StringExtensionsTests
{
  [Theory]
  [InlineData("News article", "NewsArticle")]
  [InlineData("news-article", "NewsArticle")]
  [InlineData("SEO page", "SEOPage")]
  [InlineData("Today's news", "TodaysNews")]
  [InlineData("2026 report", "Report")]
  [InlineData("2026", "")]
  [InlineData("SEO сторінка", "")]
  [InlineData("Café menu", "")]
  [InlineData("Новина дня", "")]
  public void ToCode_Name_ReturnsCode(string name, string code)
  {
    Assert.Equal(code, name.ToCode());
  }

  [Theory]
  [InlineData("News articles", "news-articles")]
  [InlineData("NewsArticles", "news-articles")]
  [InlineData("SEO pages", "seo-pages")]
  [InlineData("FAQ: questions & answers", "faq-questions-answers")]
  [InlineData("Top 10 places", "top-10-places")]
  [InlineData("10 places", "10-places")]
  [InlineData("Новини", "")]
  public void ToSlug_Name_ReturnsSlug(string name, string slug)
  {
    Assert.Equal(slug, name.ToSlug());
  }

  [Theory]
  [InlineData("NewsArticle", "news-article")]
  [InlineData("SEOTitle", "seo-title")]
  [InlineData("Top10Places", "top10-places")]
  [InlineData("news", "news")]
  public void ToKebabCase_Code_ReturnsKebabCase(string code, string kebabCase)
  {
    Assert.Equal(kebabCase, code.ToKebabCase());
  }
}
