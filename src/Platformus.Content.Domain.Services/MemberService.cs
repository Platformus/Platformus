// SPDX-FileCopyrightText: Dmitry Sikorsky <dmitry@sikorsky.pro>
// SPDX-License-Identifier: Apache-2.0

using FluentValidation;
using FluentValidation.Results;
using Magicalizer.Domain.Services.Abstractions;
using Microsoft.EntityFrameworkCore;
using Platformus.Content.Domain.Models;
using Platformus.Content.Filters;
using Platformus.Core.Data.Extensions;
using Platformus.Core.Domain.Services.Abstractions.Events;
using Platformus.Core.Domain.Services.Events;
using MemberTypes = Platformus.Content.Shared.MemberTypes;

namespace Platformus.Content.Domain.Services;

/// <summary>
/// Member service. Keeps one title member per class and clears the class cache on changes.
/// </summary>
public class MemberService : EventPublishingService<int, Data.Entities.Member, Member, MemberFilter>
{
  private readonly ClassCache classCache;

  /// <summary>
  /// Creates the service.
  /// </summary>
  public MemberService(DbContext dbContext, IEventPublisher eventPublisher, ClassCache classCache, IEnumerable<IQueryPrefilter<Data.Entities.Member, MemberFilter>>? queryPrefilters = null, IValidator<Member>? validator = null) : base(dbContext, eventPublisher, queryPrefilters, validator)
  {
    this.classCache = classCache;
  }

  /// <inheritdoc/>
  /// <remarks>
  /// Assigns the next position within the class if it isn't set. If the member is the title, the other class members
  /// stop being titles.
  /// </remarks>
  /// <exception cref="ValidationException">The member can't be localizable.</exception>
  public override async Task<Member> CreateAsync(Member member, CancellationToken cancellationToken = default)
  {
    ValidateIsLocalizable(member);

    int classId = member.Class?.Id ?? 0;

    member.Position ??= await this.dbContext.GetNextPositionAsync<Data.Entities.Member>(m => m.ClassId == classId, m => m.Position, cancellationToken);

    Member? createdMember = null;

    await this.dbContext.InTransactionAsync(async () => {
      createdMember = await base.CreateAsync(member, cancellationToken);

      if (createdMember.IsTitle)
        await this.ResetOtherTitlesAsync(classId, createdMember.Id, cancellationToken);
    }, cancellationToken);

    await this.classCache.ClearAsync();
    return createdMember!;
  }

  /// <inheritdoc/>
  /// <remarks>
  /// The type can't be changed. If the member is the title, the other class members stop being titles.
  /// </remarks>
  /// <exception cref="ValidationException">The type is changed, or the member can't be localizable.</exception>
  public override async Task EditAsync(Member member, CancellationToken cancellationToken = default)
  {
    ValidateIsLocalizable(member);

    var existingMember = await this.dbContext.Set<Data.Entities.Member>().Where(m => m.Id == member.Id).Select(m => new { m.ClassId, m.MemberTypeId }).FirstOrDefaultAsync(cancellationToken);

    // The values are stored by the type (e.g. a number apart from a text), so they would be lost with another one.
    if (existingMember != null && existingMember.MemberTypeId != member.MemberTypeId)
      throw new ValidationException([new ValidationFailure(nameof(Member.MemberTypeId), "The type of a member can't be changed.")]);

    await this.dbContext.InTransactionAsync(async () => {
      await base.EditAsync(member, cancellationToken);

      if (member.IsTitle && existingMember != null)
        await this.ResetOtherTitlesAsync(existingMember.ClassId, member.Id, cancellationToken);
    }, cancellationToken);

    await this.classCache.ClearAsync();
  }

  /// <inheritdoc/>
  /// <remarks>
  /// Deletes the member values (properties) too.
  /// </remarks>
  public override async Task DeleteAsync(int id, CancellationToken cancellationToken = default)
  {
    // The member is deleted without the base method, so the event is published here.
    Member? member = await this.GetByIdAsync(id, this.EventInclusions, cancellationToken);

    await this.dbContext.InTransactionAsync(async () => {
      await this.dbContext.Set<Data.Entities.Property>().Where(p => p.MemberId == id).ExecuteDeleteAsync(cancellationToken);

      // Nothing is deleted if the member doesn't exist (the transaction is rolled back).
      if (await this.dbContext.Set<Data.Entities.Member>().Where(m => m.Id == id).ExecuteDeleteAsync(cancellationToken) == 0)
        throw new ModelNotFoundException(typeof(Member), [id]);
    }, cancellationToken);

    await this.classCache.ClearAsync();

    if (member != null)
      await this.eventPublisher.PublishAsync(ModelEvent.Deleted(member));
  }

  // A class has one title member at most, so the others stop being titles.
  private async Task ResetOtherTitlesAsync(int classId, int memberId, CancellationToken cancellationToken)
  {
    await this.dbContext.Set<Data.Entities.Member>()
      .Where(m => m.ClassId == classId && m.Id != memberId && m.IsTitle)
      .ExecuteUpdateAsync(s => s.SetProperty(m => m.IsTitle, false), cancellationToken);
  }

  // Only the members of the types with the localizations of their own (see MemberType.CanBeLocalizable) can be
  // localizable (e.g. the text ones), so everyone reads the values just by the flag.
  private static void ValidateIsLocalizable(Member member)
  {
    if (member.IsLocalizable && !MemberTypes.CanBeLocalizable(member.MemberTypeId))
      throw new ValidationException([new ValidationFailure(nameof(Member.IsLocalizable), "The member type can't be localizable.")]);
  }
}
