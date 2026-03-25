-- Packages: đổi tên trường "Giá / ngày", "Ngày / tuần" sang "Giá gói", "Số ngày tập"
-- Sao lưu DB trước khi thực hiện.

ALTER TABLE `Packages`
  CHANGE COLUMN `PricePerDay` `PackagePrice` DECIMAL(18,2) NOT NULL DEFAULT 0,
  CHANGE COLUMN `DaysPerWeek` `TrainingDays` INT NOT NULL DEFAULT 1;

UPDATE `Packages`
SET `TrainingDays` = CASE
  WHEN `TrainingDays` < 1 THEN 1
  ELSE `TrainingDays`
END;
