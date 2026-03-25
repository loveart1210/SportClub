-- Áp dụng cho database của SportClub.Backend (MySQL) nếu bảng Pts đã tồn tại với 2 cột cũ.
-- Bỏ qua nếu bảng chưa có hoặc đã xóa cột.

ALTER TABLE `Pts` DROP COLUMN `BaseSalary`;
ALTER TABLE `Pts` DROP COLUMN `PenaltyRate`;
