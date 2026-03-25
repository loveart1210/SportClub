-- Thêm cột Loại gói (PackageType) nếu DB chưa được migrate.
-- 0 = Độc lập, 1 = Có PT phụ trách
-- Chạy sau khi sao lưu DB.

ALTER TABLE `Packages`
  ADD COLUMN `PackageType` INT NOT NULL DEFAULT 0 AFTER `PackageName`;
