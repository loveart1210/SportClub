-- Đảo giá trị status của Packages:
-- Trước: OnSale = 0, Discontinued = 1
-- Sau:   Discontinued = 0, OnSale = 1
-- Chạy script này 1 lần sau khi deploy code đổi enum.

UPDATE `Packages`
SET `Status` = CASE
  WHEN `Status` = 0 THEN 1
  WHEN `Status` = 1 THEN 0
  ELSE `Status`
END;
