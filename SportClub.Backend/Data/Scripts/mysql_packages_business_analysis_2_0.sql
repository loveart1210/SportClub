-- Packages: chuyển schema theo business-analysis-2.0.md
-- Giá trọn gói cũ (Price) được copy sang PricePerSession (giá/buổi) — cần rà soát dữ liệu sau khi chạy.
-- Sao lưu DB trước khi thực hiện.

ALTER TABLE `Packages`
  ADD COLUMN `PricePerSession` DECIMAL(18,2) NOT NULL DEFAULT 0 AFTER `PTId`,
  ADD COLUMN `SessionDurationHours` DECIMAL(18,2) NOT NULL DEFAULT 1.00 AFTER `PricePerSession`,
  ADD COLUMN `SessionsPerWeek` INT NOT NULL DEFAULT 1 AFTER `SessionDurationHours`,
  ADD COLUMN `PackageType` INT NOT NULL DEFAULT 0 AFTER `PackageName`;

UPDATE `Packages` SET `PricePerSession` = `Price`;

ALTER TABLE `Packages`
  DROP COLUMN `Price`,
  DROP COLUMN `DurationDays`,
  DROP COLUMN `TrainingSchedule`;
