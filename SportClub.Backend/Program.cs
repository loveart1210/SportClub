using Microsoft.EntityFrameworkCore;
using SportClub.Backend.Data;
using SportClub.Backend.Services;
using System.Data.Common;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllers();
builder.Services.AddOpenApi();
builder.Services.AddDbContext<BackendDbContext>(options =>
{
    var connectionString = builder.Configuration.GetConnectionString("DefaultConnection")
        ?? throw new InvalidOperationException("Missing connection string: DefaultConnection");
    options.UseMySql(connectionString, ServerVersion.AutoDetect(connectionString));
});

var app = builder.Build();

await EnsureBusinessAnalysis4SchemaAsync(app.Services);

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
}

app.MapControllers();
app.Run();

static async Task EnsureBusinessAnalysis4SchemaAsync(IServiceProvider services)
{
    using var scope = services.CreateScope();
    var dbContext = scope.ServiceProvider.GetRequiredService<BackendDbContext>();
    await using var connection = dbContext.Database.GetDbConnection();
    await connection.OpenAsync();
    await ExecuteNonQueryAsync(connection, "SET time_zone = '+07:00';", swallowErrors: true);

    await AddColumnIfNotExistsAsync(connection, "PaymentHistories", "PaymentCode", "VARCHAR(50) NOT NULL DEFAULT ''");
    await AddColumnIfNotExistsAsync(connection, "PaymentHistories", "OrderAmount", "DECIMAL(18,2) NOT NULL DEFAULT 0");
    await AddColumnIfNotExistsAsync(connection, "PaymentHistories", "FinalAmount", "DECIMAL(18,2) NOT NULL DEFAULT 0");
    await AddColumnIfNotExistsAsync(connection, "PaymentHistories", "PaymentMethod", "INT NOT NULL DEFAULT 0");
    await AddColumnIfNotExistsAsync(connection, "PaymentHistories", "CreatedAt", "DATETIME(6) NOT NULL DEFAULT CURRENT_TIMESTAMP(6)");
    await AddColumnIfNotExistsAsync(connection, "PaymentHistories", "UpdatedAt", "DATETIME(6) NOT NULL DEFAULT CURRENT_TIMESTAMP(6)");

    if (await ColumnExistsAsync(connection, "PaymentHistories", "AmountPaid"))
    {
        await ExecuteNonQueryAsync(
            connection,
            "ALTER TABLE `PaymentHistories` MODIFY COLUMN `AmountPaid` DECIMAL(18,2) NOT NULL DEFAULT 0;");
    }

    if (await ColumnExistsAsync(connection, "PaymentHistories", "AmountPaid"))
    {
        await ExecuteNonQueryAsync(connection, """
            UPDATE `PaymentHistories`
            SET `OrderAmount` = COALESCE(`AmountPaid`, 0),
                `FinalAmount` = COALESCE(`AmountPaid`, 0)
            WHERE `FinalAmount` = 0;
            """);
    }
    else
    {
        await ExecuteNonQueryAsync(connection, """
            UPDATE `PaymentHistories`
            SET `FinalAmount` = `OrderAmount`
            WHERE `FinalAmount` = 0;
            """);
    }

    await ExecuteNonQueryAsync(connection, """
        UPDATE `PaymentHistories`
        SET `PaymentMethod` = 3
        WHERE `PaymentMethod` = 4;
        """);
    await ExecuteNonQueryAsync(connection, """
        UPDATE `PaymentTransactions`
        SET `Method` = 3
        WHERE `Method` = 4;
        """, swallowErrors: true);
    await DropColumnIfExistsAsync(connection, "PaymentHistories", "DiscountAmount");

    await ExecuteNonQueryAsync(connection, """
        UPDATE `PaymentHistories`
        SET `PaymentCode` = CONCAT('PAY-', `PaymentHistoryId`)
        WHERE `PaymentCode` = '' OR `PaymentCode` IS NULL;
        """);
    await ExecuteNonQueryAsync(connection, """
        UPDATE `PaymentHistories`
        SET `Status` = CASE
            WHEN EXISTS (
                SELECT 1
                FROM `PaymentTransactions` pt
                WHERE pt.`PaymentHistoryId` = `PaymentHistories`.`PaymentHistoryId`
                  AND pt.`Direction` = 0
                  AND pt.`Status` = 1
            ) THEN 2
            WHEN `Status` IN (0, 1) THEN 0
            ELSE 3
        END
        WHERE `Status` <> CASE
            WHEN EXISTS (
                SELECT 1
                FROM `PaymentTransactions` pt
                WHERE pt.`PaymentHistoryId` = `PaymentHistories`.`PaymentHistoryId`
                  AND pt.`Direction` = 0
                  AND pt.`Status` = 1
            ) THEN 2
            WHEN `Status` IN (0, 1) THEN 0
            ELSE 3
        END;
        """);
    await DropColumnIfExistsAsync(connection, "PaymentHistories", "PackageStartDate");
    await DropColumnIfExistsAsync(connection, "PaymentHistories", "PackageEndDate");

    await ExecuteNonQueryAsync(connection, "ALTER TABLE `PaymentHistories` DROP INDEX `IX_PaymentHistories_PaymentCode`;", swallowErrors: true);
    await ExecuteNonQueryAsync(connection, "CREATE UNIQUE INDEX `IX_PaymentHistories_PaymentCode` ON `PaymentHistories`(`PaymentCode`);", swallowErrors: true);

    if (!await TableExistsAsync(connection, "MemberPackages"))
    {
        await ExecuteNonQueryAsync(connection, """
            CREATE TABLE `MemberPackages` (
                `MemberPackageId` int NOT NULL AUTO_INCREMENT,
                `MemberId` int NOT NULL,
                `PackageId` int NOT NULL,
                `PaymentHistoryId` int NOT NULL,
                `PackagePriceSnapshot` decimal(18,2) NOT NULL,
                `StartDate` date NOT NULL,
                `EndDate` date NOT NULL,
                `UsedSessions` int NOT NULL DEFAULT 0,
                `TotalSessions` int NOT NULL DEFAULT 0,
                `RemainingSessions` int NOT NULL DEFAULT 0,
                `Status` int NOT NULL DEFAULT 1,
                `CreatedAt` datetime(6) NOT NULL DEFAULT CURRENT_TIMESTAMP(6),
                `UpdatedAt` datetime(6) NOT NULL DEFAULT CURRENT_TIMESTAMP(6),
                CONSTRAINT `PK_MemberPackages` PRIMARY KEY (`MemberPackageId`),
                CONSTRAINT `FK_MemberPackages_Members_MemberId` FOREIGN KEY (`MemberId`) REFERENCES `Members` (`MemberId`) ON DELETE CASCADE,
                CONSTRAINT `FK_MemberPackages_Packages_PackageId` FOREIGN KEY (`PackageId`) REFERENCES `Packages` (`PackageId`) ON DELETE CASCADE,
                CONSTRAINT `FK_MemberPackages_PaymentHistories_PaymentHistoryId` FOREIGN KEY (`PaymentHistoryId`) REFERENCES `PaymentHistories` (`PaymentHistoryId`) ON DELETE CASCADE
            );
            """);
        await ExecuteNonQueryAsync(connection, "CREATE UNIQUE INDEX `IX_MemberPackages_PaymentHistoryId` ON `MemberPackages`(`PaymentHistoryId`);");
        await ExecuteNonQueryAsync(connection, "CREATE INDEX `IX_MemberPackages_MemberId_Status` ON `MemberPackages`(`MemberId`, `Status`);");
    }

    if (!await TableExistsAsync(connection, "PaymentTransactions"))
    {
        await ExecuteNonQueryAsync(connection, """
            CREATE TABLE `PaymentTransactions` (
                `PaymentTransactionId` int NOT NULL AUTO_INCREMENT,
                `PaymentHistoryId` int NOT NULL,
                `Direction` int NOT NULL,
                `Amount` decimal(18,2) NOT NULL,
                `Method` int NOT NULL,
                `Status` int NOT NULL,
                `TransactionTime` datetime(6) NOT NULL,
                `CreatedAt` datetime(6) NOT NULL DEFAULT CURRENT_TIMESTAMP(6),
                CONSTRAINT `PK_PaymentTransactions` PRIMARY KEY (`PaymentTransactionId`),
                CONSTRAINT `FK_PaymentTransactions_PaymentHistories_PaymentHistoryId` FOREIGN KEY (`PaymentHistoryId`) REFERENCES `PaymentHistories` (`PaymentHistoryId`) ON DELETE CASCADE
            );
            """);
        await ExecuteNonQueryAsync(connection, "CREATE INDEX `IX_PaymentTransactions_PaymentHistoryId` ON `PaymentTransactions`(`PaymentHistoryId`);");
    }

    await EnsureAttendanceSchemaAsync(connection);
    await EnsurePayrollSchemaAsync(connection);

    await PtCommissionEarningSync.BackfillMissingFromSchedulesAsync(dbContext, CancellationToken.None);
}

static async Task EnsureAttendanceSchemaAsync(DbConnection connection)
{
    if (await TableExistsAsync(connection, "Schedules") && !await TableExistsAsync(connection, "AttendanceSessions"))
    {
        await ExecuteNonQueryAsync(connection, "RENAME TABLE `Schedules` TO `AttendanceSessions`;");
    }

    if (!await TableExistsAsync(connection, "AttendanceSessions"))
    {
        await ExecuteNonQueryAsync(connection, """
            CREATE TABLE `AttendanceSessions` (
                `AttendanceSessionId` int NOT NULL AUTO_INCREMENT,
                `PTId` int NOT NULL,
                `SessionDate` date NOT NULL,
                `Status` int NOT NULL DEFAULT 0,
                `Notes` longtext NULL,
                `CreatedAt` datetime(6) NOT NULL DEFAULT CURRENT_TIMESTAMP(6),
                `UpdatedAt` datetime(6) NULL,
                `CheckInAt` datetime(6) NULL,
                `CheckOutAt` datetime(6) NULL,
                CONSTRAINT `PK_AttendanceSessions` PRIMARY KEY (`AttendanceSessionId`)
            );
            """);
    }

    await ExecuteNonQueryAsync(connection, """
        ALTER TABLE `AttendanceSessions`
        CHANGE COLUMN `ScheduleId` `AttendanceSessionId` int NOT NULL AUTO_INCREMENT;
        """, swallowErrors: true);

    await AddColumnIfNotExistsAsync(connection, "AttendanceSessions", "SessionDate", "date NOT NULL DEFAULT (CURRENT_DATE)");
    await AddColumnIfNotExistsAsync(connection, "AttendanceSessions", "UpdatedAt", "datetime(6) NULL");
    await AddColumnIfNotExistsAsync(connection, "AttendanceSessions", "CheckInAt", "datetime(6) NULL");
    await AddColumnIfNotExistsAsync(connection, "AttendanceSessions", "CheckOutAt", "datetime(6) NULL");
    await ExecuteNonQueryAsync(connection, "ALTER TABLE `AttendanceSessions` DROP FOREIGN KEY `FK_AttendanceSessions_Packages_PackageId`;", swallowErrors: true);
    await ExecuteNonQueryAsync(connection, "ALTER TABLE `AttendanceSessions` DROP FOREIGN KEY `FK_Schedules_Packages_PackageId`;", swallowErrors: true);
    await ExecuteNonQueryAsync(connection, "DROP INDEX `IX_AttendanceSessions_PackageId` ON `AttendanceSessions`;", swallowErrors: true);
    await ExecuteNonQueryAsync(connection, "DROP INDEX `IX_Schedules_PackageId` ON `AttendanceSessions`;", swallowErrors: true);

    await DropColumnIfExistsAsync(connection, "AttendanceSessions", "TrainingDays");
    await DropColumnIfExistsAsync(connection, "AttendanceSessions", "StartDate");
    await DropColumnIfExistsAsync(connection, "AttendanceSessions", "EndDate");
    await DropColumnIfExistsAsync(connection, "AttendanceSessions", "MaxCapacity");
    await DropColumnIfExistsAsync(connection, "AttendanceSessions", "PackageId");
    await DropColumnIfExistsAsync(connection, "AttendanceSessions", "StartTime");
    await DropColumnIfExistsAsync(connection, "AttendanceSessions", "EndTime");

    if (await TableExistsAsync(connection, "ScheduleMembers") && !await TableExistsAsync(connection, "MemberTrainingSchedules"))
    {
        await ExecuteNonQueryAsync(connection, "RENAME TABLE `ScheduleMembers` TO `MemberTrainingSchedules`;");
    }

    if (!await TableExistsAsync(connection, "MemberTrainingSchedules"))
    {
        await ExecuteNonQueryAsync(connection, """
            CREATE TABLE `MemberTrainingSchedules` (
                `ScheduleMemberId` int NOT NULL AUTO_INCREMENT,
                `AttendanceSessionId` int NOT NULL,
                `MemberId` int NOT NULL,
                `MemberPackageId` int NOT NULL,
                `AssignedPTId` int NOT NULL,
                `CheckInAt` datetime(6) NULL,
                `CheckOutAt` datetime(6) NULL,
                `ReceptionistCheckInBy` int NULL,
                `ReceptionistCheckOutBy` int NULL,
                `EnrolledAt` datetime(6) NOT NULL DEFAULT CURRENT_TIMESTAMP(6),
                `Status` int NOT NULL DEFAULT 0,
                CONSTRAINT `PK_MemberTrainingSchedules` PRIMARY KEY (`ScheduleMemberId`)
            );
            """);
    }

    await ExecuteNonQueryAsync(connection, "ALTER TABLE `MemberTrainingSchedules` DROP FOREIGN KEY `FK_ScheduleMembers_Schedules_ScheduleId`;", swallowErrors: true);
    await ExecuteNonQueryAsync(connection, "ALTER TABLE `MemberTrainingSchedules` DROP FOREIGN KEY `FK_MemberTrainingSchedules_Schedules_ScheduleId`;", swallowErrors: true);
    await ExecuteNonQueryAsync(connection, """
        ALTER TABLE `MemberTrainingSchedules`
        CHANGE COLUMN `ScheduleId` `AttendanceSessionId` int NOT NULL;
        """, swallowErrors: true);

    await AddColumnIfNotExistsAsync(connection, "MemberTrainingSchedules", "MemberPackageId", "int NOT NULL DEFAULT 0");
    await AddColumnIfNotExistsAsync(connection, "MemberTrainingSchedules", "AssignedPTId", "int NOT NULL DEFAULT 0");
    await ExecuteNonQueryAsync(connection, """
        ALTER TABLE `MemberTrainingSchedules`
        CHANGE COLUMN `AssignedPTAccountId` `AssignedPTId` int NOT NULL;
        """, swallowErrors: true);

    await AddColumnIfNotExistsAsync(connection, "MemberTrainingSchedules", "CheckInAt", "datetime(6) NULL");
    await AddColumnIfNotExistsAsync(connection, "MemberTrainingSchedules", "CheckOutAt", "datetime(6) NULL");
    await AddColumnIfNotExistsAsync(connection, "MemberTrainingSchedules", "ReceptionistCheckInBy", "int NULL");
    await AddColumnIfNotExistsAsync(connection, "MemberTrainingSchedules", "ReceptionistCheckOutBy", "int NULL");
    await DropColumnIfExistsAsync(connection, "MemberTrainingSchedules", "PTConfirmedAt");
    await DropColumnIfExistsAsync(connection, "MemberTrainingSchedules", "IsCountedForPayroll");

    await ExecuteNonQueryAsync(connection, """
        ALTER TABLE `MemberTrainingSchedules`
        ADD CONSTRAINT `FK_MemberTrainingSchedules_AttendanceSessions_AttendanceSessionId`
        FOREIGN KEY (`AttendanceSessionId`) REFERENCES `AttendanceSessions`(`AttendanceSessionId`) ON DELETE CASCADE;
        """, swallowErrors: true);
    await ExecuteNonQueryAsync(connection, """
        ALTER TABLE `MemberTrainingSchedules`
        ADD CONSTRAINT `FK_MemberTrainingSchedules_PTs_AssignedPTId`
        FOREIGN KEY (`AssignedPTId`) REFERENCES `PTs`(`PtId`) ON DELETE RESTRICT;
        """, swallowErrors: true);
    await ExecuteNonQueryAsync(connection, "CREATE UNIQUE INDEX `IX_MemberTrainingSchedules_AttendanceSessionId_MemberId` ON `MemberTrainingSchedules`(`AttendanceSessionId`, `MemberId`);", swallowErrors: true);
    await ExecuteNonQueryAsync(connection, "CREATE UNIQUE INDEX `IX_AttendanceSessions_PTId_SessionDate` ON `AttendanceSessions`(`PTId`, `SessionDate`);", swallowErrors: true);
}

static async Task EnsurePayrollSchemaAsync(DbConnection connection)
{
    if (!await TableExistsAsync(connection, "PTDailyBaseRates"))
    {
        await ExecuteNonQueryAsync(connection, """
            CREATE TABLE `PTDailyBaseRates` (
                `PTDailyBaseRateId` int NOT NULL AUTO_INCREMENT,
                `PtId` int NOT NULL,
                `BaseSalaryPerDay` decimal(18,2) NOT NULL,
                `EffectiveTo` date NULL,
                `IsActive` tinyint(1) NOT NULL DEFAULT 1,
                `CreatedAt` datetime(6) NOT NULL DEFAULT CURRENT_TIMESTAMP(6),
                `UpdatedAt` datetime(6) NOT NULL DEFAULT CURRENT_TIMESTAMP(6),
                CONSTRAINT `PK_PTDailyBaseRates` PRIMARY KEY (`PTDailyBaseRateId`),
                CONSTRAINT `FK_PTDailyBaseRates_PTs_PtId` FOREIGN KEY (`PtId`) REFERENCES `PTs` (`PtId`) ON DELETE CASCADE
            );
            """);
    }

    if (!await TableExistsAsync(connection, "PackagePTCommissionPolicies"))
    {
        await ExecuteNonQueryAsync(connection, """
            CREATE TABLE `PackagePTCommissionPolicies` (
                `PackagePTCommissionPolicyId` int NOT NULL AUTO_INCREMENT,
                `PackageId` int NOT NULL,
                `CommissionPercent` decimal(5,2) NOT NULL,
                `EffectiveTo` date NULL,
                `IsActive` tinyint(1) NOT NULL DEFAULT 1,
                `CreatedAt` datetime(6) NOT NULL DEFAULT CURRENT_TIMESTAMP(6),
                `UpdatedAt` datetime(6) NOT NULL DEFAULT CURRENT_TIMESTAMP(6),
                CONSTRAINT `PK_PackagePTCommissionPolicies` PRIMARY KEY (`PackagePTCommissionPolicyId`),
                CONSTRAINT `FK_PackagePTCommissionPolicies_Packages_PackageId` FOREIGN KEY (`PackageId`) REFERENCES `Packages` (`PackageId`) ON DELETE CASCADE
            );
            """);
    }

    if (!await TableExistsAsync(connection, "PTCommissionEarnings"))
    {
        await ExecuteNonQueryAsync(connection, """
            CREATE TABLE `PTCommissionEarnings` (
                `PTCommissionEarningId` int NOT NULL AUTO_INCREMENT,
                `PtId` int NOT NULL,
                `MemberId` int NOT NULL,
                `PackageId` int NOT NULL,
                `PaymentHistoryId` int NOT NULL,
                `CommissionPercentSnapshot` decimal(5,2) NOT NULL,
                `PaymentAmountSnapshot` decimal(18,2) NOT NULL,
                `CommissionAmount` decimal(18,2) NOT NULL,
                `CommissionMonth` varchar(7) NOT NULL,
                `CommissionEarnedAt` datetime(6) NULL,
                `Status` int NOT NULL,
                `CreatedAt` datetime(6) NOT NULL DEFAULT CURRENT_TIMESTAMP(6),
                CONSTRAINT `PK_PTCommissionEarnings` PRIMARY KEY (`PTCommissionEarningId`),
                CONSTRAINT `FK_PTCommissionEarnings_PaymentHistories_PaymentHistoryId` FOREIGN KEY (`PaymentHistoryId`) REFERENCES `PaymentHistories` (`PaymentHistoryId`) ON DELETE CASCADE,
                CONSTRAINT `FK_PTCommissionEarnings_PTs_PtId` FOREIGN KEY (`PtId`) REFERENCES `PTs` (`PtId`) ON DELETE RESTRICT,
                CONSTRAINT `FK_PTCommissionEarnings_Members_MemberId` FOREIGN KEY (`MemberId`) REFERENCES `Members` (`MemberId`) ON DELETE RESTRICT,
                CONSTRAINT `FK_PTCommissionEarnings_Packages_PackageId` FOREIGN KEY (`PackageId`) REFERENCES `Packages` (`PackageId`) ON DELETE RESTRICT
            );
            """);
        await ExecuteNonQueryAsync(connection, "CREATE UNIQUE INDEX `IX_PTCommissionEarnings_PaymentHistoryId` ON `PTCommissionEarnings`(`PaymentHistoryId`);");
    }

    await AddColumnIfNotExistsAsync(connection, "PTCommissionEarnings", "CommissionEarnedAt", "datetime(6) NULL");

    if (!await TableExistsAsync(connection, "PTPayrolls"))
    {
        await ExecuteNonQueryAsync(connection, """
            CREATE TABLE `PTPayrolls` (
                `PTPayrollId` int NOT NULL AUTO_INCREMENT,
                `PtId` int NOT NULL,
                `PayrollMonth` varchar(7) NOT NULL,
                `WorkingDays` int NOT NULL,
                `CommissionPaidPackageCount` int NOT NULL DEFAULT 0,
                `BaseSalaryPerDaySnapshot` decimal(18,2) NOT NULL,
                `BaseSalaryAmount` decimal(18,2) NOT NULL,
                `CommissionAmount` decimal(18,2) NOT NULL,
                `TotalSalary` decimal(18,2) NOT NULL,
                `Status` int NOT NULL DEFAULT 0,
                `CreatedAt` datetime(6) NOT NULL DEFAULT CURRENT_TIMESTAMP(6),
                `UpdatedAt` datetime(6) NOT NULL DEFAULT CURRENT_TIMESTAMP(6),
                CONSTRAINT `PK_PTPayrolls` PRIMARY KEY (`PTPayrollId`),
                CONSTRAINT `FK_PTPayrolls_PTs_PtId` FOREIGN KEY (`PtId`) REFERENCES `PTs` (`PtId`) ON DELETE RESTRICT
            );
            """);
        await ExecuteNonQueryAsync(connection, "CREATE UNIQUE INDEX `IX_PTPayrolls_PtId_PayrollMonth` ON `PTPayrolls`(`PtId`,`PayrollMonth`);");
    }

    await AddColumnIfNotExistsAsync(connection, "PTPayrolls", "CommissionPaidPackageCount", "int NOT NULL DEFAULT 0");

    if (!await TableExistsAsync(connection, "MemberPackagePTAssignments"))
    {
        await ExecuteNonQueryAsync(connection, """
            CREATE TABLE `MemberPackagePTAssignments` (
                `MemberPackagePTAssignmentId` int NOT NULL AUTO_INCREMENT,
                `MemberPackageId` int NOT NULL,
                `PtId` int NOT NULL,
                `AssignedAt` datetime(6) NOT NULL DEFAULT CURRENT_TIMESTAMP(6),
                `UpdatedAt` datetime(6) NOT NULL DEFAULT CURRENT_TIMESTAMP(6),
                CONSTRAINT `PK_MemberPackagePTAssignments` PRIMARY KEY (`MemberPackagePTAssignmentId`),
                CONSTRAINT `FK_MemberPackagePTAssignments_MemberPackages_MemberPackageId` FOREIGN KEY (`MemberPackageId`) REFERENCES `MemberPackages` (`MemberPackageId`) ON DELETE CASCADE,
                CONSTRAINT `FK_MemberPackagePTAssignments_PTs_PtId` FOREIGN KEY (`PtId`) REFERENCES `PTs` (`PtId`) ON DELETE RESTRICT
            );
            """);
        await ExecuteNonQueryAsync(connection, "CREATE UNIQUE INDEX `IX_MemberPackagePTAssignments_MemberPackageId` ON `MemberPackagePTAssignments`(`MemberPackageId`);");
    }
}

static async Task<bool> ColumnExistsAsync(DbConnection connection, string tableName, string columnName)
{
    await using var command = connection.CreateCommand();
    command.CommandText = """
        SELECT COUNT(*)
        FROM INFORMATION_SCHEMA.COLUMNS
        WHERE TABLE_SCHEMA = DATABASE()
          AND TABLE_NAME = @tableName
          AND COLUMN_NAME = @columnName;
        """;

    var tableParameter = command.CreateParameter();
    tableParameter.ParameterName = "@tableName";
    tableParameter.Value = tableName;
    command.Parameters.Add(tableParameter);

    var columnParameter = command.CreateParameter();
    columnParameter.ParameterName = "@columnName";
    columnParameter.Value = columnName;
    command.Parameters.Add(columnParameter);

    var result = await command.ExecuteScalarAsync();
    return Convert.ToInt32(result) > 0;
}

static async Task<bool> TableExistsAsync(DbConnection connection, string tableName)
{
    await using var command = connection.CreateCommand();
    command.CommandText = """
        SELECT COUNT(*)
        FROM INFORMATION_SCHEMA.TABLES
        WHERE TABLE_SCHEMA = DATABASE()
          AND TABLE_NAME = @tableName;
        """;

    var tableParameter = command.CreateParameter();
    tableParameter.ParameterName = "@tableName";
    tableParameter.Value = tableName;
    command.Parameters.Add(tableParameter);

    var result = await command.ExecuteScalarAsync();
    return Convert.ToInt32(result) > 0;
}

static async Task AddColumnIfNotExistsAsync(DbConnection connection, string tableName, string columnName, string columnDefinition)
{
    if (await ColumnExistsAsync(connection, tableName, columnName))
    {
        return;
    }

    await ExecuteNonQueryAsync(connection, $"ALTER TABLE `{tableName}` ADD COLUMN `{columnName}` {columnDefinition};");
}

static async Task DropColumnIfExistsAsync(DbConnection connection, string tableName, string columnName)
{
    if (!await ColumnExistsAsync(connection, tableName, columnName))
    {
        return;
    }

    await ExecuteNonQueryAsync(connection, $"ALTER TABLE `{tableName}` DROP COLUMN `{columnName}`;");
}

static async Task ExecuteNonQueryAsync(DbConnection connection, string sql, bool swallowErrors = false)
{
    try
    {
        await using var command = connection.CreateCommand();
        command.CommandText = sql;
        await command.ExecuteNonQueryAsync();
    }
    catch when (swallowErrors)
    {
    }
}
