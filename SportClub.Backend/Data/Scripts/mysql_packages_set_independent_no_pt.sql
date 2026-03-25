-- Packages: bổ sung giá trị nghiệp vụ "Không đi kèm PT" cho trường PT phụ trách
-- Quy ước: gói độc lập (PackageType = 0) luôn có PTId = NULL.
-- Sao lưu DB trước khi thực hiện.

UPDATE `Packages`
SET `PTId` = NULL
WHERE `PackageType` = 0;
