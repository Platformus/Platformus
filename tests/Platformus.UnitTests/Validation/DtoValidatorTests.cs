// SPDX-FileCopyrightText: Dmitry Sikorsky <dmitry@sikorsky.pro>
// SPDX-License-Identifier: Apache-2.0

using FluentValidation;
using FluentValidation.Results;
using Magicalizer.Validators.Abstractions;
using Platformus.Content.Api.Dto;
using Platformus.Content.Api.Dto.Validators;
using Platformus.Core.Api.Dto;
using Platformus.Core.Api.Dto.Validators;

namespace Platformus.UnitTests.Validation;

/// <summary>
/// The key rules of the DTO validators: the ones that protect the data and the URLs.
/// </summary>
public class DtoValidatorTests
{
  [Theory]
  [InlineData("Password1", "Password1", true)]
  [InlineData("short", "short", false)]
  [InlineData("Password1", "Password2", false)]
  [InlineData("12345678901234567890123456789012345678901234567890123456789012345", "12345678901234567890123456789012345678901234567890123456789012345", false)]
  public void PasswordChange_NewPassword(string newPassword, string confirmation, bool isValid)
  {
    PasswordChange passwordChange = new PasswordChange { CurrentPassword = "old", NewPassword = newPassword, NewPasswordConfirmation = confirmation };

    Assert.Equal(isValid, new PasswordChangeValidator().Validate(passwordChange).IsValid);
  }

  [Theory]
  [InlineData("News", "news", true)]
  [InlineData("NewsArticle2", "news-articles", true)]
  [InlineData("2News", "news", false)]
  [InlineData("News-Article", "news", false)]
  [InlineData("News", "News", false)]
  [InlineData("News", "news_articles", false)]
  [InlineData("News", "news/../files", false)]
  [InlineData("News", "-news", false)]
  public void Class_CodeAndSlug(string code, string slug, bool isValid)
  {
    Class @class = new Class { Name = "News", PluralName = "News", Code = code, Slug = slug };

    Assert.Equal(isValid, Validate(new ClassValidator(), @class, RuleSetName.DefaultCreate).IsValid);
  }

  [Fact]
  public void Class_SingletonHiddenFromMenu_IsInvalid()
  {
    Class @class = new Class { IsSingleton = true, Name = "Home", Code = "Home", Slug = "home", IsShownInMenu = false };

    Assert.False(Validate(new ClassValidator(), @class, RuleSetName.DefaultCreate).IsValid);
  }

  // A singleton has no list, so only the other classes need the plural name.
  [Theory]
  [InlineData(true, null, true)]
  [InlineData(false, null, false)]
  [InlineData(false, "News", true)]
  public void Class_PluralName_IsRequiredForNonSingletons(bool isSingleton, string? pluralName, bool isValid)
  {
    Class @class = new Class { IsSingleton = isSingleton, Name = "News", PluralName = pluralName, Code = "News", Slug = "news" };

    Assert.Equal(isValid, Validate(new ClassValidator(), @class, RuleSetName.DefaultCreate).IsValid);
  }

  [Theory]
  [InlineData("title", "singleLinePlainText", false, true)]
  [InlineData("Title2", "singleLinePlainText", true, true)]
  [InlineData("id", "singleLinePlainText", false, false)]
  [InlineData("IsPublished", "singleLinePlainText", false, false)]
  [InlineData("title-2", "singleLinePlainText", false, false)]
  [InlineData("title_2", "singleLinePlainText", false, false)]
  [InlineData("price", "decimalNumber", true, false)]
  public void Member_CodeAndLocalization(string code, string memberTypeId, bool isLocalizable, bool isValid)
  {
    Member member = new Member {
      Class = new Class { Id = 1 },
      Name = "Name",
      Code = code,
      MemberTypeId = memberTypeId,
      IsLocalizable = isLocalizable
    };

    Assert.Equal(isValid, Validate(new MemberValidator(), member, RuleSetName.DefaultCreate).IsValid);
  }

  // The types live in the code only, so a member can't be of an unknown one (e.g. of a removed module).
  [Theory]
  [InlineData("singleLinePlainText", true)]
  [InlineData("wormhole", false)]
  [InlineData("", false)]
  [InlineData(null, false)]
  public void Member_MemberTypeId_IsKnownType(string? memberTypeId, bool isValid)
  {
    Member member = new Member { Class = new Class { Id = 1 }, Name = "Orbit", Code = "orbit", MemberTypeId = memberTypeId };

    Assert.Equal(isValid, Validate(new MemberValidator(), member, RuleSetName.DefaultCreate).IsValid);
  }

  // A flag the type doesn't support is an error rather than ignored.
  [Theory]
  [InlineData("singleLinePlainText", true, true, true)]
  [InlineData("html", true, false, false)]
  [InlineData("html", false, true, false)]
  [InlineData("decimalNumber", false, true, true)]
  [InlineData("decimalNumber", true, false, false)]
  [InlineData("file", false, true, false)]
  [InlineData("file", false, false, true)]
  public void Member_TitleAndFilterable_OnlyForSupportingTypes(string memberTypeId, bool isTitle, bool isFilterable, bool isValid)
  {
    Member member = new Member {
      Class = new Class { Id = 1 },
      Name = "Orbit",
      Code = "orbit",
      MemberTypeId = memberTypeId,
      IsTitle = isTitle,
      IsFilterable = isFilterable
    };

    Assert.Equal(isValid, Validate(new MemberValidator(), member, RuleSetName.DefaultCreate).IsValid);
  }

  [Theory]
  [InlineData("en", true)]
  [InlineData("eng", false)]
  [InlineData("", false)]
  public void Culture_Id(string id, bool isValid)
  {
    Assert.Equal(isValid, Validate(new CultureValidator(), new Culture { Id = id, Name = "Name" }, RuleSetName.DefaultCreate).IsValid);
  }

  [Theory]
  [InlineData("Smtp", true)]
  [InlineData("FileStorageLimits", true)]
  [InlineData("FileStorage", false)]
  [InlineData("filestorage", false)]
  [InlineData("AccessTokenGenerator", false)]
  [InlineData("Account", false)]
  [InlineData("ConnectionStrings", false)]
  public void Configuration_ProtectedSection(string code, bool isValid)
  {
    Assert.Equal(isValid, Validate(new ConfigurationValidator(), new Configuration { Name = "Name", Code = code }, RuleSetName.DefaultCreate).IsValid);
  }

  [Theory]
  [InlineData("GET", true)]
  [InlineData("POST", true)]
  [InlineData("PATCH", false)]
  [InlineData("get", false)]
  public void ClassApiMethod_Method(string method, bool isValid)
  {
    ClassApiMethod classApiMethod = new ClassApiMethod { Class = new Class { Id = 1 }, Method = method };

    Assert.Equal(isValid, Validate(new ClassApiMethodValidator(), classApiMethod, RuleSetName.DefaultCreate).IsValid);
  }

  [Fact]
  public void RuleSets_EditRequiresIdAndCreateRequiresOwner()
  {
    Role role = new Role { Name = "Editors", Code = "Editors" };
    Credential credential = new Credential { CredentialType = new CredentialType { Id = "emailAndPassword" }, Identifier = "astronaut@platformus.test", Secret = "Password1" };

    Assert.True(Validate(new RoleValidator(), role, RuleSetName.DefaultCreate).IsValid);
    Assert.False(Validate(new RoleValidator(), role, RuleSetName.DefaultEdit).IsValid);
    Assert.False(Validate(new CredentialValidator(), credential, RuleSetName.DefaultCreate).IsValid);
  }

  private static ValidationResult Validate<T>(IValidator<T> validator, T instance, string ruleSets)
  {
    return validator.Validate(instance, options => options.IncludeRuleSets(ruleSets.Split(',')));
  }
}
