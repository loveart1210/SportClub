using Microsoft.EntityFrameworkCore;
using SportClub.Backend.Data;
using SportClub.Backend.Models;

namespace SportClub.Backend.Services;

public static class PtCommissionEarningSync
{
    public static async Task SyncCommissionByMemberPackageAsync(
        BackendDbContext context,
        int memberPackageId,
        CancellationToken cancellationToken)
    {
        var memberPackage = await context.MemberPackages
            .Include(mp => mp.PaymentHistory)
            .FirstOrDefaultAsync(mp => mp.MemberPackageId == memberPackageId, cancellationToken);
        if (memberPackage is null)
        {
            return;
        }

        var existing = await context.PTCommissionEarnings
            .FirstOrDefaultAsync(e => e.PaymentHistoryId == memberPackage.PaymentHistoryId, cancellationToken);

        if (memberPackage.PaymentHistory.Status != PaymentStatus.Paid)
        {
            if (existing is not null)
            {
                existing.Status = memberPackage.PaymentHistory.Status;
                await context.SaveChangesAsync(cancellationToken);
            }

            return;
        }

        var firstSchedule = await context.ScheduleMembers
            .Where(sm => sm.MemberPackageId == memberPackage.MemberPackageId && sm.AssignedPTId != null)
            .OrderBy(sm => sm.EnrolledAt)
            .FirstOrDefaultAsync(cancellationToken);

        if (firstSchedule is null)
        {
            if (existing is not null)
            {
                context.PTCommissionEarnings.Remove(existing);
                await context.SaveChangesAsync(cancellationToken);
            }

            return;
        }

        if (firstSchedule.AssignedPTId is null)
        {
            return;
        }

        await UpsertEarningForPaidPackageAsync(
            context,
            memberPackage,
            firstSchedule.AssignedPTId.Value,
            firstSchedule.EnrolledAt,
            cancellationToken);
    }

    public static async Task AfterFirstMemberScheduleSavedAsync(
        BackendDbContext context,
        int memberPackageId,
        int assignedPtId,
        DateTime enrolledAt,
        CancellationToken cancellationToken)
    {
        var scheduleCount = await context.ScheduleMembers
            .CountAsync(sm => sm.MemberPackageId == memberPackageId, cancellationToken);
        if (scheduleCount != 1)
        {
            return;
        }

        var memberPackage = await context.MemberPackages
            .Include(mp => mp.PaymentHistory)
            .FirstOrDefaultAsync(mp => mp.MemberPackageId == memberPackageId, cancellationToken);
        if (memberPackage is null)
        {
            return;
        }

        if (memberPackage.PaymentHistory.Status != PaymentStatus.Paid)
        {
            return;
        }

        await UpsertEarningForPaidPackageAsync(
            context,
            memberPackage,
            assignedPtId,
            enrolledAt,
            cancellationToken);
    }

    public static async Task SyncPaymentCommissionAsync(BackendDbContext context, int paymentHistoryId, CancellationToken cancellationToken)
    {
        var payment = await context.PaymentHistories
            .Include(p => p.MemberPackage!)
            .FirstOrDefaultAsync(p => p.PaymentHistoryId == paymentHistoryId, cancellationToken);
        if (payment is null || payment.MemberPackage is null)
        {
            return;
        }

        payment.MemberPackage.PaymentHistory ??= payment;
        await SyncCommissionByMemberPackageAsync(
            context,
            payment.MemberPackage.MemberPackageId,
            cancellationToken);
    }

    private static async Task UpsertEarningForPaidPackageAsync(
        BackendDbContext context,
        MemberPackageRecord memberPackage,
        int ptId,
        DateTime commissionEarnedAt,
        CancellationToken cancellationToken)
    {
        var payment = memberPackage.PaymentHistory;
        if (payment.Status != PaymentStatus.Paid)
        {
            return;
        }

        var earnedDate = DateOnly.FromDateTime(commissionEarnedAt);
        var policy = await context.PackagePTCommissionPolicies
            .Where(p => p.PackageId == payment.PackageId && p.IsActive && (!p.EffectiveTo.HasValue || p.EffectiveTo.Value >= earnedDate))
            .OrderBy(p => p.EffectiveTo.HasValue ? 1 : 0)
            .ThenBy(p => p.EffectiveTo)
            .FirstOrDefaultAsync(cancellationToken);

        var percent = policy?.CommissionPercent ?? PayrollComputationDefaults.DefaultCommissionPercent;
        var amount = Math.Round(payment.FinalAmount * percent / 100m, 2, MidpointRounding.AwayFromZero);
        var month = commissionEarnedAt.ToString("yyyy-MM");

        var existing = await context.PTCommissionEarnings
            .FirstOrDefaultAsync(e => e.PaymentHistoryId == payment.PaymentHistoryId, cancellationToken);

        if (existing is null)
        {
            context.PTCommissionEarnings.Add(new PTCommissionEarning
            {
                PtId = ptId,
                MemberId = payment.MemberId,
                PackageId = payment.PackageId,
                PaymentHistoryId = payment.PaymentHistoryId,
                CommissionPercentSnapshot = percent,
                PaymentAmountSnapshot = payment.FinalAmount,
                CommissionAmount = amount,
                CommissionMonth = month,
                CommissionEarnedAt = commissionEarnedAt,
                Status = payment.Status,
                CreatedAt = DateTime.Now
            });
        }
        else
        {
            existing.PtId = ptId;
            existing.MemberId = payment.MemberId;
            existing.PackageId = payment.PackageId;
            existing.CommissionPercentSnapshot = percent;
            existing.PaymentAmountSnapshot = payment.FinalAmount;
            existing.CommissionAmount = amount;
            existing.CommissionMonth = month;
            existing.CommissionEarnedAt = commissionEarnedAt;
            existing.Status = payment.Status;
        }

        await context.SaveChangesAsync(cancellationToken);
    }

    /// <summary>
    /// Tạo bản ghi hoa hồng còn thiếu cho các gói đã thanh toán đã có ít nhất một lịch tập member.
    /// </summary>
    public static async Task<int> BackfillMissingFromSchedulesAsync(BackendDbContext context, CancellationToken cancellationToken)
    {
        var paymentIdsWithEarning = await context.PTCommissionEarnings
            .Select(e => e.PaymentHistoryId)
            .ToListAsync(cancellationToken);
        var earningSet = paymentIdsWithEarning.ToHashSet();

        var candidates = await context.MemberPackages
            .Include(mp => mp.PaymentHistory)
            .Where(mp => mp.PaymentHistory.Status == PaymentStatus.Paid)
            .ToListAsync(cancellationToken);

        var created = 0;
        foreach (var mp in candidates)
        {
            if (earningSet.Contains(mp.PaymentHistoryId))
            {
                continue;
            }

            // Some legacy rows may contain NULL in FK columns; filter them out to avoid "NULL to Int32".
            var firstSchedule = await context.ScheduleMembers
                .AsNoTracking()
                .Where(sm => sm.MemberPackageId == mp.MemberPackageId)
                .Where(sm => sm.AssignedPTId != null)
                .OrderBy(sm => sm.EnrolledAt)
                .Select(sm => new
                {
                    AssignedPTId = sm.AssignedPTId,
                    EnrolledAt = sm.EnrolledAt
                })
                .FirstOrDefaultAsync(cancellationToken);
            if (firstSchedule is null)
            {
                continue;
            }

            if (firstSchedule.AssignedPTId is null)
            {
                continue;
            }

            await UpsertEarningForPaidPackageAsync(
                context,
                mp,
                firstSchedule.AssignedPTId.Value,
                firstSchedule.EnrolledAt,
                cancellationToken);
            earningSet.Add(mp.PaymentHistoryId);
            created++;
        }

        return created;
    }
}
