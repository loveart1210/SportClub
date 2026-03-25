using Microsoft.EntityFrameworkCore;
using SportClub.Backend.Models;

namespace SportClub.Backend.Data;

public class BackendDbContext(DbContextOptions<BackendDbContext> options) : DbContext(options)
{
    public DbSet<Member> Members => Set<Member>();
    public DbSet<Pt> Pts => Set<Pt>();
    public DbSet<Account> Accounts => Set<Account>();
    public DbSet<ClubPackage> Packages => Set<ClubPackage>();
    public DbSet<TrainingSchedule> AttendanceSessions => Set<TrainingSchedule>();
    public DbSet<ScheduleMemberRow> ScheduleMembers => Set<ScheduleMemberRow>();
    public DbSet<PaymentHistoryRecord> PaymentHistories => Set<PaymentHistoryRecord>();
    public DbSet<MemberPackageRecord> MemberPackages => Set<MemberPackageRecord>();
    public DbSet<PaymentTransactionRecord> PaymentTransactions => Set<PaymentTransactionRecord>();
    public DbSet<PTDailyBaseRate> PTDailyBaseRates => Set<PTDailyBaseRate>();
    public DbSet<PackagePTCommissionPolicy> PackagePTCommissionPolicies => Set<PackagePTCommissionPolicy>();
    public DbSet<PTCommissionEarning> PTCommissionEarnings => Set<PTCommissionEarning>();
    public DbSet<PTPayroll> PTPayrolls => Set<PTPayroll>();
    public DbSet<MemberPackagePTAssignment> MemberPackagePTAssignments => Set<MemberPackagePTAssignment>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        modelBuilder.Entity<Pt>(entity =>
        {
            entity.ToTable("PTs");
            entity.HasKey(e => e.PtId);
            entity.Property(e => e.PtId).HasColumnName("PTId");
        });

        modelBuilder.Entity<Member>(entity =>
        {
            entity.ToTable("Members");
        });

        modelBuilder.Entity<Account>(entity =>
        {
            entity.ToTable("Accounts");
        });

        modelBuilder.Entity<ClubPackage>(entity =>
        {
            entity.ToTable("Packages");
            entity.HasKey(e => e.PackageId);
            entity.Property(p => p.PTId).HasColumnName("PTId");
            entity.Property(p => p.PackagePrice)
                .HasPrecision(18, 2);
            entity.Property(p => p.TrainingDays);
            entity.HasOne(p => p.PT)
                .WithMany()
                .HasForeignKey(p => p.PTId)
                .OnDelete(DeleteBehavior.SetNull);
        });

        modelBuilder.Entity<TrainingSchedule>(entity =>
        {
            entity.ToTable("AttendanceSessions");
            entity.HasKey(e => e.AttendanceSessionId);
            entity.Property(e => e.AttendanceSessionId).HasColumnName("AttendanceSessionId");
            entity.HasIndex(e => new { e.PTId, e.SessionDate }).IsUnique();
            entity.Property(e => e.PTId).HasColumnName("PTId");
            entity.HasOne(s => s.PT)
                .WithMany()
                .HasForeignKey(s => s.PTId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<ScheduleMemberRow>(entity =>
        {
            entity.ToTable("MemberTrainingSchedules");
            entity.HasKey(e => e.ScheduleMemberId);
            entity.HasIndex(e => new { e.AttendanceSessionId, e.MemberId }).IsUnique();
            entity.HasOne(e => e.Schedule)
                .WithMany(s => s.ScheduleMembers)
                .HasForeignKey(e => e.AttendanceSessionId)
                .OnDelete(DeleteBehavior.Cascade);
            entity.HasOne(e => e.Member)
                .WithMany()
                .HasForeignKey(e => e.MemberId)
                .OnDelete(DeleteBehavior.Cascade);
            entity.HasOne(e => e.MemberPackage)
                .WithMany()
                .HasForeignKey(e => e.MemberPackageId)
                .OnDelete(DeleteBehavior.Restrict);
            entity.HasOne(e => e.AssignedPT)
                .WithMany()
                .HasForeignKey(e => e.AssignedPTId)
                .OnDelete(DeleteBehavior.Restrict);
            entity.HasOne(e => e.CheckInReceptionist)
                .WithMany()
                .HasForeignKey(e => e.ReceptionistCheckInBy)
                .OnDelete(DeleteBehavior.Restrict);
            entity.HasOne(e => e.CheckOutReceptionist)
                .WithMany()
                .HasForeignKey(e => e.ReceptionistCheckOutBy)
                .OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<PaymentHistoryRecord>(entity =>
        {
            entity.ToTable("PaymentHistories");
            entity.HasKey(e => e.PaymentHistoryId);
            entity.HasIndex(e => e.PaymentCode).IsUnique();
            entity.Property(p => p.OrderAmount).HasPrecision(18, 2);
            entity.Property(p => p.FinalAmount).HasPrecision(18, 2);
            entity.HasOne(p => p.Member)
                .WithMany()
                .HasForeignKey(p => p.MemberId)
                .OnDelete(DeleteBehavior.Cascade);
            entity.HasOne(p => p.Package)
                .WithMany()
                .HasForeignKey(p => p.PackageId)
                .OnDelete(DeleteBehavior.Cascade);
            entity.HasOne(p => p.ProcessedBy)
                .WithMany()
                .HasForeignKey(p => p.ProcessedByAccountId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<MemberPackageRecord>(entity =>
        {
            entity.ToTable("MemberPackages");
            entity.HasKey(e => e.MemberPackageId);
            entity.HasIndex(e => e.PaymentHistoryId).IsUnique();
            entity.Property(p => p.PackagePriceSnapshot).HasPrecision(18, 2);
            entity.HasOne(p => p.Member)
                .WithMany()
                .HasForeignKey(p => p.MemberId)
                .OnDelete(DeleteBehavior.Cascade);
            entity.HasOne(p => p.Package)
                .WithMany()
                .HasForeignKey(p => p.PackageId)
                .OnDelete(DeleteBehavior.Cascade);
            entity.HasOne(p => p.PaymentHistory)
                .WithOne(p => p.MemberPackage)
                .HasForeignKey<MemberPackageRecord>(p => p.PaymentHistoryId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<PaymentTransactionRecord>(entity =>
        {
            entity.ToTable("PaymentTransactions");
            entity.HasKey(e => e.PaymentTransactionId);
            entity.Property(p => p.Amount).HasPrecision(18, 2);
            entity.HasOne(p => p.PaymentHistory)
                .WithMany(p => p.Transactions)
                .HasForeignKey(p => p.PaymentHistoryId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<PTDailyBaseRate>(entity =>
        {
            entity.ToTable("PTDailyBaseRates");
            entity.HasKey(e => e.PTDailyBaseRateId);
            entity.Property(p => p.BaseSalaryPerDay).HasPrecision(18, 2);
            entity.HasOne(p => p.Pt)
                .WithMany()
                .HasForeignKey(p => p.PtId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<PackagePTCommissionPolicy>(entity =>
        {
            entity.ToTable("PackagePTCommissionPolicies");
            entity.HasKey(e => e.PackagePTCommissionPolicyId);
            entity.Property(p => p.CommissionPercent).HasPrecision(5, 2);
            entity.HasOne(p => p.Package)
                .WithMany()
                .HasForeignKey(p => p.PackageId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<PTCommissionEarning>(entity =>
        {
            entity.ToTable("PTCommissionEarnings");
            entity.HasKey(e => e.PTCommissionEarningId);
            entity.HasIndex(e => e.PaymentHistoryId).IsUnique();
            entity.Property(p => p.CommissionPercentSnapshot).HasPrecision(5, 2);
            entity.Property(p => p.PaymentAmountSnapshot).HasPrecision(18, 2);
            entity.Property(p => p.CommissionAmount).HasPrecision(18, 2);
            entity.Property(p => p.CommissionMonth).HasMaxLength(7);
            entity.Property(p => p.CommissionEarnedAt);
            entity.HasOne(p => p.Pt).WithMany().HasForeignKey(p => p.PtId).OnDelete(DeleteBehavior.Restrict);
            entity.HasOne(p => p.Member).WithMany().HasForeignKey(p => p.MemberId).OnDelete(DeleteBehavior.Restrict);
            entity.HasOne(p => p.Package).WithMany().HasForeignKey(p => p.PackageId).OnDelete(DeleteBehavior.Restrict);
            entity.HasOne(p => p.PaymentHistory).WithMany().HasForeignKey(p => p.PaymentHistoryId).OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<PTPayroll>(entity =>
        {
            entity.ToTable("PTPayrolls");
            entity.HasKey(e => e.PTPayrollId);
            entity.HasIndex(e => new { e.PtId, e.PayrollMonth }).IsUnique();
            entity.Property(p => p.PayrollMonth).HasMaxLength(7);
            entity.Property(p => p.CommissionPaidPackageCount);
            entity.Property(p => p.BaseSalaryPerDaySnapshot).HasPrecision(18, 2);
            entity.Property(p => p.BaseSalaryAmount).HasPrecision(18, 2);
            entity.Property(p => p.CommissionAmount).HasPrecision(18, 2);
            entity.Property(p => p.TotalSalary).HasPrecision(18, 2);
            entity.HasOne(p => p.Pt).WithMany().HasForeignKey(p => p.PtId).OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<MemberPackagePTAssignment>(entity =>
        {
            entity.ToTable("MemberPackagePTAssignments");
            entity.HasKey(e => e.MemberPackagePTAssignmentId);
            entity.HasIndex(e => e.MemberPackageId).IsUnique();
            entity.HasOne(p => p.MemberPackage)
                .WithMany()
                .HasForeignKey(p => p.MemberPackageId)
                .OnDelete(DeleteBehavior.Cascade);
            entity.HasOne(p => p.Pt)
                .WithMany()
                .HasForeignKey(p => p.PtId)
                .OnDelete(DeleteBehavior.Restrict);
        });
    }
}
