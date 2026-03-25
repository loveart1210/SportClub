-- Business Analysis 3.0
-- Mở rộng module Quản lý gói tập + Thanh toán
SET time_zone = '+07:00';

ALTER TABLE `PaymentHistories`
  ADD COLUMN IF NOT EXISTS `PaymentCode` VARCHAR(50) NOT NULL DEFAULT '',
  ADD COLUMN IF NOT EXISTS `OrderAmount` DECIMAL(18,2) NOT NULL DEFAULT 0,
  ADD COLUMN IF NOT EXISTS `FinalAmount` DECIMAL(18,2) NOT NULL DEFAULT 0,
  ADD COLUMN IF NOT EXISTS `PaymentMethod` INT NOT NULL DEFAULT 0,
  ADD COLUMN IF NOT EXISTS `CreatedAt` DATETIME(6) NOT NULL DEFAULT CURRENT_TIMESTAMP(6),
  ADD COLUMN IF NOT EXISTS `UpdatedAt` DATETIME(6) NOT NULL DEFAULT CURRENT_TIMESTAMP(6);

ALTER TABLE `PaymentHistories`
  MODIFY COLUMN `AmountPaid` DECIMAL(18,2) NOT NULL DEFAULT 0;

UPDATE `PaymentHistories`
SET `OrderAmount` = COALESCE(`AmountPaid`, 0),
    `FinalAmount` = COALESCE(`AmountPaid`, 0)
WHERE `FinalAmount` = 0;

UPDATE `PaymentHistories`
SET `PaymentMethod` = 3
WHERE `PaymentMethod` = 4;

UPDATE `PaymentTransactions`
SET `Method` = 3
WHERE `Method` = 4;

ALTER TABLE `PaymentHistories`
  DROP COLUMN IF EXISTS `DiscountAmount`;

UPDATE `PaymentHistories`
SET `PaymentCode` = CONCAT('PAY-', `PaymentHistoryId`)
WHERE `PaymentCode` = '' OR `PaymentCode` IS NULL;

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

ALTER TABLE `PaymentHistories`
  DROP COLUMN IF EXISTS `PackageStartDate`,
  DROP COLUMN IF EXISTS `PackageEndDate`;

CREATE UNIQUE INDEX `IX_PaymentHistories_PaymentCode` ON `PaymentHistories`(`PaymentCode`);

CREATE TABLE IF NOT EXISTS `MemberPackages` (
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

CREATE UNIQUE INDEX `IX_MemberPackages_PaymentHistoryId` ON `MemberPackages`(`PaymentHistoryId`);
CREATE INDEX `IX_MemberPackages_MemberId_Status` ON `MemberPackages`(`MemberId`, `Status`);

CREATE TABLE IF NOT EXISTS `PaymentTransactions` (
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

CREATE INDEX `IX_PaymentTransactions_PaymentHistoryId` ON `PaymentTransactions`(`PaymentHistoryId`);
