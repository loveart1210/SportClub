-- Packages: cho phép gói độc lập có số ngày tập do người dùng nhập.
-- Chuẩn hóa dữ liệu tối thiểu để không có bản ghi TrainingDays < 1.
-- Sao lưu DB trước khi thực hiện.

UPDATE `Packages`
SET `TrainingDays` = 1
WHERE `TrainingDays` < 1;
