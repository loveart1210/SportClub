using Microsoft.EntityFrameworkCore;
using SportClub.UI.Database;
using SportClub.UI.Models;

namespace SportClub.UI.Data
{
    public class AppDbContext : DbContext
    {
        public DbSet<Account> Accounts => Set<Account>();
        public DbSet<Member> Members => Set<Member>();
        public DbSet<PT> PTs => Set<PT>();
        public DbSet<Package> Packages => Set<Package>();
        public DbSet<Schedule> AttendanceSessions => Set<Schedule>();
        public DbSet<ScheduleMember> ScheduleMembers => Set<ScheduleMember>();
        public DbSet<PaymentHistory> PaymentHistories => Set<PaymentHistory>();
        public DbSet<MemberPackage> MemberPackages => Set<MemberPackage>();

        protected override void OnConfiguring(DbContextOptionsBuilder optionsBuilder)
        {
            if (!optionsBuilder.IsConfigured)
            {
                optionsBuilder.UseMySql(
                    DatabaseConfig.ConnectionString,
                    ServerVersion.AutoDetect(DatabaseConfig.ConnectionString));
            }
        }

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            base.OnModelCreating(modelBuilder);

            modelBuilder.Entity<Schedule>(entity =>
            {
                entity.ToTable("AttendanceSessions");
                entity.HasKey(s => s.AttendanceSessionId);
                entity.Property(s => s.AttendanceSessionId).HasColumnName("AttendanceSessionId");
            });

            modelBuilder.Entity<Account>().HasData(
                new Account
                {
                    AccountId = 1,
                    Username = "admin",
                    PasswordHash = "JAvlGPq9JyTdtvBO6x2llnRI1+gxwIyPqCKAn3THIKk=", //admin123
                    FullName = "Admin",
                    Role = UserRole.Admin,
                    IsActive = true,
                    CreatedAt = DateTime.Now
                },
                new Account
                {
                    AccountId = 2,
                    Username = "reception",
                    PasswordHash = "VUVSgELWG00y16cT2l0JF/E68tcc8v/l+OPGsRt4/9A=", //recept123
                    FullName = "Receptionist",
                    Role = UserRole.Receptionist,
                    IsActive = true,
                    CreatedAt = DateTime.Now
                }
            );

            modelBuilder.Entity<ScheduleMember>()
                .ToTable("ScheduleMembers")
                .HasOne(sm => sm.Schedule)
                .WithMany(s => s.ScheduleMembers)
                .HasForeignKey(sm => sm.AttendanceSessionId);

            modelBuilder.Entity<ScheduleMember>()
                .HasIndex(sm => new { sm.AttendanceSessionId, sm.MemberId })
                .IsUnique();

            modelBuilder.Entity<Package>(entity =>
            {
                entity.Property(p => p.PackagePrice).HasPrecision(18, 2);
                entity.Property(p => p.TrainingDays);
            });

            modelBuilder.Entity<PaymentHistory>(entity =>
            {
                entity.Property(p => p.OrderAmount).HasPrecision(18, 2);
                entity.Property(p => p.FinalAmount).HasPrecision(18, 2);
            });

            modelBuilder.Entity<MemberPackage>(entity =>
            {
                entity.Property(p => p.PackagePriceSnapshot).HasPrecision(18, 2);
                entity.HasIndex(p => p.PaymentHistoryId).IsUnique();
            });
        }
    }
}

