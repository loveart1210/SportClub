-- Packages: bỏ "Giờ / buổi", đổi "Giá / buổi" -> "Giá / ngày", "Buổi / tuần" -> "Ngày / tuần"
-- Sao lưu DB trước khi thực hiện.

ALTER TABLE `Packages`
  DROP COLUMN `SessionDurationHours`;

ALTER TABLE `Packages`
  CHANGE COLUMN `PricePerSession` `PricePerDay` DECIMAL(18,2) NOT NULL DEFAULT 0,
  CHANGE COLUMN `SessionsPerWeek` `DaysPerWeek` INT NOT NULL DEFAULT 1;

UPDATE `Packages`
SET `DaysPerWeek` = CASE
  WHEN `DaysPerWeek` < 1 THEN 1
  ELSE `DaysPerWeek`
END;
