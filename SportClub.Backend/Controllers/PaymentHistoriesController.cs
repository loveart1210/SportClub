using System.Globalization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SportClub.Backend.Data;
using SportClub.Backend.Dtos;
using SportClub.Backend.Models;
using SportClub.Backend.Services;

namespace SportClub.Backend.Controllers;

[ApiController]
[Route("api/[controller]")]
public class PaymentHistoriesController(BackendDbContext context) : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<List<PaymentHistoryListResponse>>> GetList(
        [FromQuery] string? searchTerm,
        [FromQuery] int? memberId,
        [FromQuery] int? packageId,
        [FromQuery] PaymentStatus? status,
        [FromQuery] string? fromDate,
        [FromQuery] string? toDate,
        CancellationToken cancellationToken = default)
    {
        var query = context.PaymentHistories
            .AsNoTracking()
            .Include(p => p.Member)
            .Include(p => p.Package)
            .Include(p => p.ProcessedBy)
            .Where(p => p.Member.IsActive && p.ProcessedBy.IsActive)
            .AsQueryable();

        var term = searchTerm?.Trim();
        if (!string.IsNullOrWhiteSpace(term))
        {
            query = query.Where(p =>
                p.Member.FullName.Contains(term) ||
                (p.Member.PhoneNumber != null && p.Member.PhoneNumber.Contains(term)));
        }

        if (memberId is > 0)
        {
            query = query.Where(p => p.MemberId == memberId);
        }

        if (packageId is > 0)
        {
            query = query.Where(p => p.PackageId == packageId);
        }

        if (status is not null)
        {
            query = query.Where(p => p.Status == status);
        }

        if (TryParseReportDate(fromDate, out var fromDay))
        {
            query = query.Where(p => p.PaymentDate >= fromDay);
        }

        if (TryParseReportDate(toDate, out var toDay))
        {
            var endExclusive = toDay.AddDays(1);
            query = query.Where(p => p.PaymentDate < endExclusive);
        }

        var list = await query
            .OrderByDescending(p => p.PaymentHistoryId)
            .Select(p => new PaymentHistoryListResponse
            {
                PaymentId = p.PaymentHistoryId,
                PaymentCode = p.PaymentCode,
                PaymentDate = p.PaymentDate,
                MemberName = p.Member.FullName,
                PackageName = p.Package.PackageName,
                OrderAmount = p.OrderAmount,
                FinalAmount = p.FinalAmount,
                PaymentMethod = p.PaymentMethod,
                PaymentMethodText = FormatPaymentMethod(p.PaymentMethod),
                ProcessedByAccountId = p.ProcessedByAccountId,
                ProcessedBy = p.ProcessedBy.FullName,
                StatusEnum = p.Status,
                Status = FormatPaymentStatus(p.Status)
            })
            .ToListAsync(cancellationToken);

        return Ok(list);
    }

    [HttpGet("{paymentHistoryId:int}")]
    public async Task<ActionResult<PaymentHistoryDetailResponse>> GetDetail(int paymentHistoryId, CancellationToken cancellationToken)
    {
        var row = await context.PaymentHistories
            .AsNoTracking()
            .Include(p => p.Member)
            .Include(p => p.Package)
            .Include(p => p.ProcessedBy)
            .Where(p => p.PaymentHistoryId == paymentHistoryId)
            .Where(p => p.Member.IsActive && p.ProcessedBy.IsActive)
            .Select(p => new PaymentHistoryDetailResponse
            {
                PaymentHistoryId = p.PaymentHistoryId,
                PaymentCode = p.PaymentCode,
                MemberId = p.MemberId,
                MemberName = p.Member.FullName,
                PackageId = p.PackageId,
                PackageName = p.Package.PackageName,
                PaymentDate = p.PaymentDate,
                OrderAmount = p.OrderAmount,
                FinalAmount = p.FinalAmount,
                PaymentMethod = p.PaymentMethod,
                PaymentMethodText = FormatPaymentMethod(p.PaymentMethod),
                ProcessedByAccountId = p.ProcessedByAccountId,
                ProcessedBy = p.ProcessedBy.FullName,
                StatusEnum = p.Status,
                Status = FormatPaymentStatus(p.Status),
                CreatedAt = p.CreatedAt,
                UpdatedAt = p.UpdatedAt
            })
            .FirstOrDefaultAsync(cancellationToken);

        if (row is null)
        {
            return NotFound("Không tìm thấy thanh toán.");
        }

        return Ok(row);
    }

    
    [HttpPost]
    public async Task<ActionResult<PaymentHistoryListResponse>> Create([FromBody] CreatePaymentHistoryRequest request, CancellationToken cancellationToken)
    {
        var memberOk = await context.Members.AnyAsync(m => m.MemberId == request.MemberId && m.IsActive, cancellationToken);
        if (!memberOk)
        {
            return BadRequest("Member không tồn tại hoặc đã ngừng hoạt động.");
        }

        var package = await context.Packages.FirstOrDefaultAsync(p => p.PackageId == request.PackageId, cancellationToken);
        if (package is null)
        {
            return BadRequest("Gói tập không tồn tại.");
        }

        var accountOk = await context.Accounts.AnyAsync(
            a => a.AccountId == request.ProcessedByAccountId && a.IsActive,
            cancellationToken);
        if (!accountOk)
        {
            return BadRequest("Tài khoản xử lý không tồn tại hoặc đã bị vô hiệu hóa.");
        }

        var startDate = DateOnly.FromDateTime(DateTime.Now);
        var endDate = startDate.AddDays(package.TrainingDays);
        var orderAmount = package.PackagePrice;
        var finalAmount = package.PackagePrice;

        var status = request.Status;
        if (status == PaymentStatus.Processing)
        {
            status = PaymentStatus.Pending;
        }

        var entity = new PaymentHistoryRecord
        {
            PaymentCode = $"PAY-{DateTime.Now:yyyyMMddHHmmss}-{Guid.NewGuid().ToString("N")[..6].ToUpperInvariant()}",
            MemberId = request.MemberId,
            PackageId = request.PackageId,
            PaymentDate = DateTime.Now,
            OrderAmount = orderAmount,
            FinalAmount = finalAmount,
            PaymentMethod = request.PaymentMethod,
            ProcessedByAccountId = request.ProcessedByAccountId,
            Status = status,
            CreatedAt = DateTime.Now,
            UpdatedAt = DateTime.Now
        };

        context.PaymentHistories.Add(entity);
        await context.SaveChangesAsync(cancellationToken);

        context.PaymentTransactions.Add(new PaymentTransactionRecord
        {
            PaymentHistoryId = entity.PaymentHistoryId,
            Direction = PaymentTransactionDirection.In,
            Amount = finalAmount,
            Method = entity.PaymentMethod,
            Status = entity.Status == PaymentStatus.Paid
                ? PaymentTransactionStatus.Success
                : PaymentTransactionStatus.Initiated,
            TransactionTime = DateTime.Now,
            CreatedAt = DateTime.Now
        });

        if (entity.Status == PaymentStatus.Paid)
        {
            var totalSessions = package.TrainingDays;

            context.MemberPackages.Add(new MemberPackageRecord
            {
                MemberId = entity.MemberId,
                PackageId = entity.PackageId,
                PaymentHistoryId = entity.PaymentHistoryId,
                PackagePriceSnapshot = package.PackagePrice,
                StartDate = startDate,
                EndDate = endDate,
                UsedSessions = 0,
                TotalSessions = totalSessions,
                RemainingSessions = totalSessions,
                Status = DateOnly.FromDateTime(DateTime.Now) < startDate
                    ? MemberPackageStatus.PendingActivation
                    : MemberPackageStatus.Active,
                CreatedAt = DateTime.Now,
                UpdatedAt = DateTime.Now
            });
        }

        await context.SaveChangesAsync(cancellationToken);
        await SyncCommissionForPaymentAsync(entity.PaymentHistoryId, cancellationToken);

        var row = await context.PaymentHistories
            .AsNoTracking()
            .Include(p => p.Member)
            .Include(p => p.Package)
            .Include(p => p.ProcessedBy)
            .Where(p => p.PaymentHistoryId == entity.PaymentHistoryId)
            .Select(p => new PaymentHistoryListResponse
            {
                PaymentId = p.PaymentHistoryId,
                PaymentCode = p.PaymentCode,
                PaymentDate = p.PaymentDate,
                MemberName = p.Member.FullName,
                PackageName = p.Package.PackageName,
                OrderAmount = p.OrderAmount,
                FinalAmount = p.FinalAmount,
                PaymentMethod = p.PaymentMethod,
                PaymentMethodText = FormatPaymentMethod(p.PaymentMethod),
                ProcessedByAccountId = p.ProcessedByAccountId,
                ProcessedBy = p.ProcessedBy.FullName,
                StatusEnum = p.Status,
                Status = FormatPaymentStatus(p.Status)
            })
            .FirstAsync(cancellationToken);

        return StatusCode(StatusCodes.Status201Created, row);
    }

    [HttpPut("{paymentHistoryId:int}/status")]
    public async Task<ActionResult<PaymentHistoryDetailResponse>> UpdateStatus(
        int paymentHistoryId,
        [FromBody] UpdatePaymentHistoryStatusRequest request,
        CancellationToken cancellationToken)
    {
        if (request.Status is not PaymentStatus.Paid and not PaymentStatus.Failed)
        {
            return BadRequest("Chỉ hỗ trợ cập nhật sang Đã thanh toán hoặc Chưa hoàn tất.");
        }

        var payment = await context.PaymentHistories
            .Include(p => p.Package)
            .Include(p => p.MemberPackage)
            .FirstOrDefaultAsync(p => p.PaymentHistoryId == paymentHistoryId, cancellationToken);
        if (payment is null)
        {
            return NotFound("Không tìm thấy thanh toán.");
        }

        payment.Status = request.Status;
        payment.UpdatedAt = DateTime.Now;

        var latestInTransaction = await context.PaymentTransactions
            .Where(t => t.PaymentHistoryId == payment.PaymentHistoryId && t.Direction == PaymentTransactionDirection.In)
            .OrderByDescending(t => t.PaymentTransactionId)
            .FirstOrDefaultAsync(cancellationToken);

        if (latestInTransaction is null)
        {
            context.PaymentTransactions.Add(new PaymentTransactionRecord
            {
                PaymentHistoryId = payment.PaymentHistoryId,
                Direction = PaymentTransactionDirection.In,
                Amount = payment.FinalAmount,
                Method = payment.PaymentMethod,
                Status = request.Status == PaymentStatus.Paid ? PaymentTransactionStatus.Success : PaymentTransactionStatus.Failed,
                TransactionTime = DateTime.Now,
                CreatedAt = DateTime.Now
            });
        }
        else
        {
            latestInTransaction.Status = request.Status == PaymentStatus.Paid ? PaymentTransactionStatus.Success : PaymentTransactionStatus.Failed;
            latestInTransaction.TransactionTime = DateTime.Now;
        }

        if (request.Status == PaymentStatus.Paid && payment.MemberPackage is null)
        {
            var startDate = DateOnly.FromDateTime(DateTime.Now);
            var totalSessions = payment.Package.TrainingDays;
            context.MemberPackages.Add(new MemberPackageRecord
            {
                MemberId = payment.MemberId,
                PackageId = payment.PackageId,
                PaymentHistoryId = payment.PaymentHistoryId,
                PackagePriceSnapshot = payment.Package.PackagePrice,
                StartDate = startDate,
                EndDate = startDate.AddDays(totalSessions),
                UsedSessions = 0,
                TotalSessions = totalSessions,
                RemainingSessions = totalSessions,
                Status = MemberPackageStatus.Active,
                CreatedAt = DateTime.Now,
                UpdatedAt = DateTime.Now
            });
        }
        else if (request.Status == PaymentStatus.Failed && payment.MemberPackage is not null)
        {
            context.MemberPackages.Remove(payment.MemberPackage);
        }

        await context.SaveChangesAsync(cancellationToken);
        await SyncCommissionForPaymentAsync(payment.PaymentHistoryId, cancellationToken);

        var row = await context.PaymentHistories
            .AsNoTracking()
            .Include(p => p.Member)
            .Include(p => p.Package)
            .Include(p => p.ProcessedBy)
            .Where(p => p.PaymentHistoryId == paymentHistoryId)
            .Select(p => new PaymentHistoryDetailResponse
            {
                PaymentHistoryId = p.PaymentHistoryId,
                PaymentCode = p.PaymentCode,
                MemberId = p.MemberId,
                MemberName = p.Member.FullName,
                PackageId = p.PackageId,
                PackageName = p.Package.PackageName,
                PaymentDate = p.PaymentDate,
                OrderAmount = p.OrderAmount,
                FinalAmount = p.FinalAmount,
                PaymentMethod = p.PaymentMethod,
                PaymentMethodText = FormatPaymentMethod(p.PaymentMethod),
                ProcessedByAccountId = p.ProcessedByAccountId,
                ProcessedBy = p.ProcessedBy.FullName,
                StatusEnum = p.Status,
                Status = FormatPaymentStatus(p.Status),
                CreatedAt = p.CreatedAt,
                UpdatedAt = p.UpdatedAt
            })
            .FirstAsync(cancellationToken);

        return Ok(row);
    }

    [HttpPut("{paymentHistoryId:int}")]
    public async Task<ActionResult<PaymentHistoryDetailResponse>> UpdateDetail(
        int paymentHistoryId,
        [FromBody] UpdatePaymentHistoryDetailRequest request,
        CancellationToken cancellationToken)
    {
        if (request.MemberId <= 0)
        {
            return BadRequest("Member không hợp lệ.");
        }

        if (request.PackageId <= 0)
        {
            return BadRequest("Gói tập không hợp lệ.");
        }

        var memberOk = await context.Members.AnyAsync(m => m.MemberId == request.MemberId && m.IsActive, cancellationToken);
        if (!memberOk)
        {
            return BadRequest("Member không tồn tại hoặc đã ngừng hoạt động.");
        }

        var package = await context.Packages.FirstOrDefaultAsync(p => p.PackageId == request.PackageId, cancellationToken);
        if (package is null)
        {
            return BadRequest("Gói tập không tồn tại.");
        }

        var payment = await context.PaymentHistories
            .Include(p => p.MemberPackage)
            .FirstOrDefaultAsync(p => p.PaymentHistoryId == paymentHistoryId, cancellationToken);
        if (payment is null)
        {
            return NotFound("Không tìm thấy thanh toán.");
        }

        payment.MemberId = request.MemberId;
        payment.PackageId = request.PackageId;
        payment.PaymentMethod = request.PaymentMethod;
        payment.OrderAmount = package.PackagePrice;
        payment.FinalAmount = package.PackagePrice;
        payment.UpdatedAt = DateTime.Now;

        if (payment.MemberPackage is not null)
        {
            payment.MemberPackage.MemberId = request.MemberId;
            payment.MemberPackage.PackageId = request.PackageId;
            payment.MemberPackage.PackagePriceSnapshot = package.PackagePrice;
            payment.MemberPackage.TotalSessions = package.TrainingDays;
            payment.MemberPackage.RemainingSessions = Math.Max(0, package.TrainingDays - payment.MemberPackage.UsedSessions);
            payment.MemberPackage.EndDate = payment.MemberPackage.StartDate.AddDays(package.TrainingDays);
            payment.MemberPackage.UpdatedAt = DateTime.Now;
        }

        var latestInTransaction = await context.PaymentTransactions
            .Where(t => t.PaymentHistoryId == payment.PaymentHistoryId && t.Direction == PaymentTransactionDirection.In)
            .OrderByDescending(t => t.PaymentTransactionId)
            .FirstOrDefaultAsync(cancellationToken);
        if (latestInTransaction is not null)
        {
            latestInTransaction.Method = request.PaymentMethod;
            latestInTransaction.Amount = payment.FinalAmount;
            latestInTransaction.TransactionTime = DateTime.Now;
        }

        await context.SaveChangesAsync(cancellationToken);
        await SyncCommissionForPaymentAsync(payment.PaymentHistoryId, cancellationToken);

        var row = await context.PaymentHistories
            .AsNoTracking()
            .Include(p => p.Member)
            .Include(p => p.Package)
            .Include(p => p.ProcessedBy)
            .Where(p => p.PaymentHistoryId == paymentHistoryId)
            .Select(p => new PaymentHistoryDetailResponse
            {
                PaymentHistoryId = p.PaymentHistoryId,
                PaymentCode = p.PaymentCode,
                MemberId = p.MemberId,
                MemberName = p.Member.FullName,
                PackageId = p.PackageId,
                PackageName = p.Package.PackageName,
                PaymentDate = p.PaymentDate,
                OrderAmount = p.OrderAmount,
                FinalAmount = p.FinalAmount,
                PaymentMethod = p.PaymentMethod,
                PaymentMethodText = FormatPaymentMethod(p.PaymentMethod),
                ProcessedByAccountId = p.ProcessedByAccountId,
                ProcessedBy = p.ProcessedBy.FullName,
                StatusEnum = p.Status,
                Status = FormatPaymentStatus(p.Status),
                CreatedAt = p.CreatedAt,
                UpdatedAt = p.UpdatedAt
            })
            .FirstAsync(cancellationToken);

        return Ok(row);
    }

    private static string FormatPaymentStatus(PaymentStatus s) => s switch
    {
        PaymentStatus.Pending => "Chờ xác nhận",
        PaymentStatus.Processing => "Chờ xác nhận",
        PaymentStatus.Paid => "Đã thanh toán",
        PaymentStatus.Failed => "Chưa hoàn tất",
        PaymentStatus.Cancelled => "Chưa hoàn tất",
        PaymentStatus.RefundPending => "Chưa hoàn tất",
        PaymentStatus.Refunded => "Chưa hoàn tất",
        _ => s.ToString()
    };

    private static string FormatPaymentMethod(PaymentMethod method) => method switch
    {
        PaymentMethod.Cash => "Tiền mặt",
        PaymentMethod.Transfer => "Chuyển khoản",
        PaymentMethod.Card => "Thẻ",
        PaymentMethod.EWallet => "Ví điện tử",
        _ => method.ToString()
    };

    private static bool TryParseReportDate(string? text, out DateTime dayStart)
    {
        dayStart = default;
        if (string.IsNullOrWhiteSpace(text))
        {
            return false;
        }

        return DateTime.TryParseExact(
            text.Trim(),
            "yyyy-MM-dd",
            CultureInfo.InvariantCulture,
            DateTimeStyles.None,
            out dayStart);
    }

    private Task SyncCommissionForPaymentAsync(int paymentHistoryId, CancellationToken cancellationToken) =>
        PtCommissionEarningSync.SyncPaymentCommissionAsync(context, paymentHistoryId, cancellationToken);
}
