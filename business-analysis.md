# Phân tích nghiệp vụ — Hệ thống SportClub (theo triển khai hiện tại)

> **Phạm vi tài liệu:** Mô tả **đúng** kiến trúc, CSDL MySQL, API backend và màn hình WPF đang chạy trong repo, kèm luồng nghiệp vụ chi tiết theo từng module.

**Cập nhật:** 2026-03-25 (đồng bộ với `SportClub.Backend`, `SportClub.UI`).

---

## Mục lục

1. [Kiến trúc hệ thống](#1-kiến-trúc-hệ-thống)
2. [Công nghệ & cấu hình](#2-công-nghệ--cấu-hình)
3. [Phân quyền & điều hướng UI](#3-phân-quyền--điều-hướng-ui)
4. [Mô hình dữ liệu (MySQL)](#4-mô-hình-dữ-liệu-mysql)
5. [Enum nghiệp vụ (backend)](#5-enum-nghiệp-vụ-backend)
6. [API backend theo controller](#6-api-backend-theo-controller)
7. [Mô tả module & luồng nghiệp vụ chi tiết](#7-mô-tả-module--luồng-nghiệp-vụ-chi-tiết)
8. [Luồng tổng hợp (end-to-end)](#8-luồng-tổng-hợp-end-to-end)
9. [Ghi chú triển khai & hạn chế đã biết](#9-ghi-chú-triển-khai--hạn-chế-đã-biết)

---

## 1. Kiến trúc hệ thống

Hệ thống gồm **hai thành phần chính** cùng làm việc với **một database MySQL** (`sportclub`):

| Thành phần | Vai trò |
|------------|---------|
| **SportClub.UI** | Ứng dụng **WPF** (.NET, Windows): giao diện quản lý. |
| **SportClub.Backend** | **ASP.NET Core Web API**: xử lý nghiệp vụ, EF Core, truy cập MySQL. |

**Luồng dữ liệu:**

- **Đăng nhập:** UI mở `AppDbContext` (EF Core) **trực tiếp** tới MySQL, đọc bảng `Accounts`, xác thực mật khẩu (hash), kiểm tra `Role` + `IsActive`.
- **Các màn hình nghiệp vụ:** UI dùng `HttpClient` gọi REST API tại `http://localhost:5099/` (ví dụ `api/members`, `api/paymenthistories`, …). Backend dùng `BackendDbContext` truy vấn cùng DB MySQL.

**Không** có lớp “Domain/Application” tách riêng như tài liệu thiết kế cũ; logic tập trung ở **Controllers** và **service tĩnh** `PtCommissionEarningSync`.

---

## 2. Công nghệ & cấu hình

- **Database:** MySQL (Pomelo EF Core provider).
- **Backend:** `SportClub.Backend` — `Program.cs` đăng ký `DbContext`, `MapControllers`, chạy migration/schema bootstrap qua SQL trong `EnsureBusinessAnalysis4SchemaAsync` (đổi tên bảng cũ `Schedules` → `AttendanceSessions`, `ScheduleMembers` → `MemberTrainingSchedules`, thêm bảng thanh toán/lương/hoa hồng, v.v.).
- **Chuỗi kết nối:** `SportClub.Backend/appsettings.json` → `ConnectionStrings:DefaultConnection`; UI → `SportClub.UI/Database/DatabaseConfig.cs` (cần **khớp** database với backend để đăng nhập và API cùng dữ liệu).
- **API base URL (UI):** cố định `http://localhost:5099/` trong các `*View.xaml.cs`.

---

## 3. Phân quyền & điều hướng UI

### 3.1 Vai trò (`UserRole`)

- **Admin** — đầy đủ menu.
- **Receptionist** — **ẩn** các mục: **Lương PT**, **Báo cáo**, **Tài khoản** (`MainWindow.xaml.cs` → `ConfigureNavigationForRole`).

### 3.2 Menu WPF ↔ chức năng

| Menu (sidebar) | UserControl | Ghi chú |
|----------------|-------------|---------|
| Member | `MemberView` | CRUD Member qua API |
| PT | `PtView` | CRUD PT qua API |
| Gói tập | `PackageView` | CRUD gói qua API |
| Gói tập thành viên | `MemberPackageView` | Danh sách `MemberPackages` (chỉ gói từ thanh toán **Paid**) |
| Chấm công | `ScheduleView` | Phiên PT theo ngày: ensure session, check-in/out PT |
| Lịch tập Member | `MemberScheduleView` | Ghi danh / check-in-out member, hủy ghi danh |
| Thanh toán | `PaymentHistoryView` | Tạo thanh toán, đổi trạng thái, sửa chi tiết |
| Lương PT | `PayrollView` | Tổng hợp lương + đồng bộ hoa hồng (API) |
| Tài khoản | `Admin.AccountView` | Chỉ Admin; CRUD tài khoản qua API |
| Báo cáo | `ReportView` | Admin; CSV thanh toán + xem tổng lương |

---

## 4. Mô hình dữ liệu (MySQL)

Tên bảng theo mapping EF trong `BackendDbContext` / `Program.cs`.

### 4.1 `Accounts`

Tài khoản đăng nhập hệ thống (nhân viên).

| Cột (khái niệm) | Ghi chú |
|-----------------|--------|
| `AccountId` | PK |
| `Username`, `PasswordHash`, `FullName` | Bắt buộc khi tạo (API) |
| `DateOfBirth`, `PhoneNumber`, `Email`, `CitizenId`, `Address` | Tùy chọn |
| `Role` | `Admin` / `Receptionist` |
| `IsActive` | Khóa mềm |
| `CreatedAt` | |

### 4.2 `Members`

Thành viên CLB.

| Cột | Ghi chú |
|-----|--------|
| `MemberId` | PK |
| `FullName` | Bắt buộc |
| `DateOfBirth`, `PhoneNumber`, `Email`, `CitizenId`, `Address` | |
| `CreatedAt`, `IsActive` | |

### 4.3 `PTs`

Huấn luyện viên (cột tương tự Member; PK `PTId` trong DB).

### 4.4 `Packages`

Danh mục gói tập bán cho member.

| Cột | Ghi chú |
|-----|--------|
| `PackageId` | PK |
| `PackageName` | Có thể trùng tên giữa các gói |
| `PackageType` | `Independent` (0) = không gắn PT; `WithAssignedPt` (1) = gói có PT phụ trách |
| `PTId` | Nullable; gói độc lập luôn `null` (API ép khi type = Independent) |
| `PackagePrice` | `decimal(18,2)` |
| `TrainingDays` | **Trong code hiện tại:** vừa là **số ngày hiệu lực** (tính `EndDate` của gói member), vừa là **`TotalSessions`** khi tạo `MemberPackage` |
| `Status` | `OnSale` / `Discontinued` |
| `CreatedAt` | |

> **Khác thiết kế cũ:** Không còn `TrainingSchedule` (chuỗi khung giờ) trên gói; không còn lịch nhóm `Schedules` với `MaxCapacity` / `TrainingDays` theo tuần.

### 4.5 `AttendanceSessions` (entity `TrainingSchedule`)

**Một dòng = một phiên làm việc của một PT trong một ngày** (`PTId` + `SessionDate` **unique**).

| Cột | Ghi chú |
|-----|--------|
| `AttendanceSessionId` | PK |
| `PTId` | FK → PTs |
| `SessionDate` | `date` |
| `Status` | `ScheduleStatus` (Draft → … → Voided) |
| `Notes` | |
| `CreatedAt`, `UpdatedAt` | |
| `CheckInAt`, `CheckOutAt` | Thời điểm PT check-in/out thực tế |

### 4.6 `MemberTrainingSchedules` (entity `ScheduleMemberRow`)

**Ghi danh member vào một phiên chấm công**, liên kết **gói member** và **PT** (phải trùng PT của phiên).

| Cột | Ghi chú |
|-----|--------|
| `ScheduleMemberId` | PK |
| `AttendanceSessionId` | FK → AttendanceSessions |
| `MemberId` | FK → Members |
| `MemberPackageId` | FK → MemberPackages (bắt buộc khi enroll) |
| `AssignedPTId` | Phải **bằng** `AttendanceSessions.PTId` khi tạo |
| `EnrolledAt` | |
| `Status` | `ScheduleMemberStatus` (Booked, CheckedIn, …) |
| `CheckInAt`, `CheckOutAt` | Check-in/out member (lễ tân) |
| `ReceptionistCheckInBy`, `ReceptionistCheckOutBy` | FK → Accounts |

Ràng buộc: unique (`AttendanceSessionId`, `MemberId`).

### 4.7 `PaymentHistories`

Đơn thanh toán mua gói (header).

| Cột | Ghi chú |
|-----|--------|
| `PaymentHistoryId` | PK |
| `PaymentCode` | Unique (sinh khi tạo, dạng `PAY-…`) |
| `MemberId`, `PackageId` | FK |
| `PaymentDate` | |
| `OrderAmount`, `FinalAmount` | Hiện tại khi tạo = `PackagePrice` |
| `PaymentMethod` | Cash / Transfer / Card / EWallet |
| `ProcessedByAccountId` | FK → Accounts |
| `Status` | `PaymentStatus` |
| `CreatedAt`, `UpdatedAt` | |

> Không còn `PackageStartDate` / `PackageEndDate` trên bảng này; hiệu lực gói nằm ở **`MemberPackages`**.

### 4.8 `PaymentTransactions`

Giao dịch thu/chi gắn với một `PaymentHistory`.

| Cột | Ghi chú |
|-----|--------|
| `PaymentTransactionId` | PK |
| `PaymentHistoryId` | FK |
| `Direction` | `In` / `Out` |
| `Amount`, `Method`, `Status` | |
| `TransactionTime`, `CreatedAt` | |

Khi **tạo** thanh toán: luôn thêm một dòng **In**, `Status` = Success nếu `Paid`, ngược lại `Initiated`. Khi **cập nhật trạng thái** Paid/Failed: cập nhật hoặc tạo bản ghi In tương ứng.

### 4.9 `MemberPackages`

**Gói đã cấp cho member** sau khi thanh toán thành công (1-1 với `PaymentHistoryId`).

| Cột | Ghi chú |
|-----|--------|
| `MemberPackageId` | PK |
| `MemberId`, `PackageId` | |
| `PaymentHistoryId` | **Unique** |
| `PackagePriceSnapshot` | Snapshot giá |
| `StartDate`, `EndDate` | `EndDate = StartDate + Package.TrainingDays` (theo ngày tạo/cập nhật logic API) |
| `UsedSessions`, `TotalSessions`, `RemainingSessions` | `TotalSessions = TrainingDays` lúc tạo; **API chưa tự tăng `UsedSessions` khi member check-out** |
| `Status` | `MemberPackageStatus` |
| `CreatedAt`, `UpdatedAt` | |

### 4.10 `MemberPackagePTAssignments`

Gán PT “theo gói member” (một `MemberPackageId` chỉ một bản ghi active theo unique index). **Hoa hồng trong code hiện tại lấy PT từ lịch tập (`AssignedPTId` / lần ghi danh đầu), không đọc trực tiếp bảng này trong `PtCommissionEarningSync`.**

### 4.11 `PTDailyBaseRates`

Lương cứng theo ngày của PT; có `EffectiveTo`, `IsActive`. Upsert API: vô hiệu hóa các rate active cũ của PT rồi thêm dòng mới.

### 4.12 `PackagePTCommissionPolicies`

% hoa hồng theo `PackageId`; validate **10%–20%** khi Upsert; có `EffectiveTo`, `IsActive`.

### 4.13 `PTCommissionEarnings`

Một dòng / một `PaymentHistoryId` (unique): hoa hồng PT khi gói **đã thanh toán** và **đã có ít nhất một lịch member** (hoặc đồng bộ backfill).

| Cột | Ghi chú |
|-----|--------|
| `PtId`, `MemberId`, `PackageId`, `PaymentHistoryId` | |
| `CommissionPercentSnapshot`, `PaymentAmountSnapshot`, `CommissionAmount` | |
| `CommissionMonth`, `CommissionEarnedAt` | Phục vụ báo cáo theo tháng |
| `Status` | Đồng bộ với trạng thái thanh toán khi cần |

### 4.14 `PTPayrolls`

Bảng lưu bản ghi lương đã **generate** (Draft/Confirmed/Paid). Tính toán chi tiết trên overview có thể xem trước khi gọi `POST api/ptpayrolls/generate`.

---

## 5. Enum nghiệp vụ (backend)

Định nghĩa trong `SportClub.Backend/Models/DomainEnums.cs`:

- **PackageStatus:** `Discontinued = 0`, `OnSale = 1`
- **PackageType:** `Independent`, `WithAssignedPt`
- **ScheduleStatus:** `Draft`, `ReadyForCheckIn`, `CheckingIn`, `CheckedOut`, `Closed`, `Voided`
- **ScheduleMemberStatus:** `Booked`, `CheckedIn`, `CheckedOut`, `Absent`, `Cancelled`
- **PaymentStatus:** `Pending`, `Processing`, `Paid`, `Failed`, `Cancelled`, `RefundPending`, `Refunded` (UI/API thường dùng Pending / Paid / Failed)
- **PaymentMethod:** `Cash`, `Transfer`, `Card`, `EWallet`
- **MemberPackageStatus:** `PendingActivation`, `Active`, `Paused`, `Completed`, `Expired`, `Cancelled`, `Refunded`
- **PaymentTransactionDirection / Status:** `In`/`Out`, `Initiated`/`Success`/`Failed`
- **PayrollStatus:** `Draft`, `Confirmed`, `Paid`

---

## 6. API backend theo controller

Base: `/api/...` (controller name mặc định ASP.NET: ví dụ `PaymentHistories` → `paymenthistories`).

| Controller | Route chính | Chức năng tóm tắt |
|------------|-------------|-------------------|
| `AccountsController` | `api/accounts` | GET danh sách/chi tiết, POST tạo, PUT cập nhật (có đổi password tùy chọn) |
| `MembersController` | `api/members` | GET (lọc active, search), GET id, POST, PUT |
| `PtsController` | `api/pts` | Tương tự Member |
| `PackagesController` | `api/packages` | GET (search, ptId, status, noPtIncludedOnly, unassignedPtOnly), GET id, POST, PUT; validate giá ≥ 0, `TrainingDays` ≥ 1 |
| `PaymentHistoriesController` | `api/paymenthistories` | GET list (filter), GET detail, POST create, PUT status (chỉ **Paid** / **Failed**), PUT detail |
| `MemberPackagesController` | `api/memberpackages` | GET list chỉ khi `PaymentHistory.Status == Paid`, filter member/package/status |
| `SchedulesController` | `api/schedules` | `by-date`, CRUD phiên, `ensure-session`, PT check-in/out, `detail` |
| `ScheduleMembersController` | `api/member-training-schedules` (và alias `api/ScheduleMembers`) | GET/POST enroll, DELETE, member check-in/out, `pt-confirm` |
| `MemberPackagePTAssignmentsController` | `api/memberpackageptassignments` | GET, POST upsert |
| `PTDailyBaseRatesController` | `api/ptdailybaserates` | GET, POST upsert |
| `PackagePTCommissionPoliciesController` | `api/packageptcommissionpolicies` | GET, POST upsert |
| `PTCommissionEarningsController` | `api/ptcommissionearnings` | GET tra cứu |
| `PTPayrollsController` | `api/ptpayrolls` | GET overview (tính theo tháng), POST `backfill-commissions`, POST `generate` |

---

## 7. Mô tả module & luồng nghiệp vụ chi tiết

### 7.1 Đăng nhập / phiên làm việc

**UI:** `LoginWindow`  
**DB:** `AppDbContext` → bảng `Accounts` (MySQL).

**Luồng:**

1. User nhập username, password, **chọn đúng Role** (Admin / Receptionist).
2. Hash password (cùng thuật toán với `PasswordHasher` trong UI).
3. Truy vấn account: username + hash + role + `IsActive`.
4. Mở `MainWindow(role, fullName, accountId)` — `accountId` dùng cho các thao tác “ProcessedBy” / Receptionist trên API.

**Lưu ý:** Nếu đúng mật khẩu nhưng **sai role** trên ComboBox → đăng nhập thất bại.

---

### 7.2 Module Member (`MemberView` → `api/members`)

**Nghiệp vụ:**

- **Danh sách:** GET, mặc định chỉ `IsActive = true`; tìm theo tên/SĐT.
- **Tạo:** POST — set `CreatedAt`, `IsActive = true`.
- **Cập nhật / vô hiệu hóa:** PUT — có thể set `IsActive = false` (khóa mềm).

**Ràng buộc chung:** Nhiều API khác yêu cầu Member **active** (thanh toán, ghi danh, …).

---

### 7.3 Module PT (`PtView` → `api/pts`)

Tương tự Member. PT inactive sẽ không được chọn cho gói, phiên chấm công, ghi danh, v.v. (theo từng endpoint).

---

### 7.4 Module Gói tập (`PackageView` → `api/packages`)

**Nghiệp vụ:**

- Phân loại **Độc lập** vs **Có PT phụ trách**.
- Gói độc lập: API **xóa `PTId`**.
- Giá, `TrainingDays` (≥ 1), trạng thái bán.

**Luồng tạo/sửa:**

1. Validate tên không rỗng, giá không âm, `TrainingDays` ≥ 1.
2. Nếu có `PTId`: PT phải tồn tại và active.

**Ảnh hưởng nghiệp vụ:** Khi tạo thanh toán Paid, `MemberPackages.TotalSessions` và khoảng `StartDate`/`EndDate` **bám theo `TrainingDays`** của gói tại thời điểm đó (và snapshot giá).

---

### 7.5 Module Thanh toán (`PaymentHistoryView` → `api/paymenthistories`)

**Mục tiêu:** Ghi nhận đơn mua gói, phương thức thanh toán, nhân viên xử lý; khi **Paid** thì **tự tạo `MemberPackage`**.

**Luồng tạo (POST):**

1. Kiểm tra Member active, Package tồn tại, Account xử lý active.
2. `OrderAmount` = `FinalAmount` = `Package.PackagePrice` (không nhập tay giá trong logic hiện tại).
3. `PaymentDate` = now; `StartDate` (cho member package) = **ngày hôm nay** (`DateOnly.FromDateTime(DateTime.Now)`).
4. `EndDate` = `StartDate + TrainingDays`.
5. Nếu client gửi `Processing` → server đổi thành **Pending**.
6. Lưu `PaymentHistories` + thêm `PaymentTransactions` (In).
7. Nếu `Status == Paid`: tạo `MemberPackages` với `TotalSessions = RemainingSessions = TrainingDays`, `UsedSessions = 0`, trạng thái `PendingActivation` nếu “hôm nay < StartDate” (thực tế StartDate = hôm nay nên thường **Active**).
8. Gọi `PtCommissionEarningSync.SyncPaymentCommissionAsync` — nếu chưa có lịch member thì thường **chưa** có hoa hồng (xem mục 7.9).

**Luồng cập nhật trạng thái (PUT `.../status`):**

- Chỉ cho phép chuyển sang **Paid** hoặc **Failed**.
- Paid: nếu chưa có `MemberPackage` → tạo mới (status **Active**).
- Failed: nếu đã có `MemberPackage` → **xóa** bản ghi gói member.
- Đồng bộ transaction In và gọi lại sync hoa hồng.

**Luồng sửa chi tiết (PUT `.../{id}`):**

- Đổi Member/Package/Method; cập nhật lại `OrderAmount`/`FinalAmount` theo giá gói mới.
- Nếu đã có `MemberPackage`: đồng bộ member, package, snapshot giá, `TotalSessions`, `RemainingSessions` (max với 0), `EndDate` = `StartDate + TrainingDays` mới.

---

### 7.6 Module Gói tập thành viên (`MemberPackageView` → `api/memberpackages`)

**Nghiệp vụ:** Xem các gói đã cấp từ thanh toán **đã Paid**; lọc theo member / gói / trạng thái gói.

**Luồng:** GET — join `PaymentHistory.Status == Paid`, `Member.IsActive`.

**Hạn chế:** API chỉ GET; không có endpoint cập nhật `UsedSessions` từ UI trong backend hiện tại.

---

### 7.7 Module Chấm công — phiên PT (`ScheduleView` → `api/schedules`)

**Khái niệm:** “Chấm công” = **phiên làm việc theo ngày của PT**, không còn là “lịch nhóm từ Package”.

**Các thao tác chính:**

| Thao tác | Endpoint / ý nghĩa |
|----------|-------------------|
| Xem PT theo ngày | `GET api/schedules/by-date?sessionDate=yyyy-MM-dd` — mỗi PT active một dòng; có/không `AttendanceSessionId` |
| Đảm bảo có phiên | `POST api/schedules/ensure-session` — tạo nếu chưa có (`ReadyForCheckIn`) |
| PT check-in | `PUT api/schedules/pt-attendance/check-in` — **chỉ ngày hôm nay**; tạo hoặc cập nhật `CheckInAt`, `Status = CheckingIn` |
| PT check-out | `PUT api/schedules/pt-attendance/check-out` — **chỉ hôm nay**; yêu cầu đã check-in |
| Chi tiết phiên | `GET api/schedules/{id}/detail` |

**Ràng buộc:** Unique (`PTId`, `SessionDate`) — một PT một phiên mỗi ngày.

**Tính lương cứng:** Số **ngày công** = số `AttendanceSession` trong tháng có **cả** `CheckInAt` và `CheckOutAt`.

---

### 7.8 Module Lịch tập Member (`MemberScheduleView` → `api/member-training-schedules` + `api/schedules`)

**Mục tiêu:** Ghi danh member có **MemberPackage** vào phiên (`AttendanceSession`), check-in/out tại quầy, PT xác nhận kết phiên.

**Luồng ghi danh (POST):**

1. Không trùng (`AttendanceSessionId`, `MemberId`).
2. Phiên và Member tồn tại, PT phiên active.
3. `MemberPackageId` thuộc đúng `MemberId`.
4. `AssignedPTId` **phải bằng** `AttendanceSessions.PTId`.
5. Tạo dòng `MemberTrainingSchedules`, `Status = Booked`.
6. Nếu đây là **lần ghi danh đầu tiên** của gói (`AfterFirstMemberScheduleSavedAsync`): nếu thanh toán Paid → tạo/cập nhật **`PTCommissionEarnings`** (PT = `AssignedPTId`, % theo policy hoặc mặc định 15%, tiền theo `FinalAmount`).

**Luồng hủy ghi danh (DELETE):**

- Xóa dòng lịch → `SyncCommissionByMemberPackageAsync`: nếu không còn lịch nào cho gói → **xóa** `PTCommissionEarning`; nếu còn → giữ/tính lại theo lịch đầu tiên.

**Check-in member (PUT `.../check-in`):**

- Account lễ tân active; chưa check-in; set `CheckInAt`, `ReceptionistCheckInBy`, `Status = CheckedIn`; **cập nhật `AttendanceSessions.Status = CheckingIn`**.

**Check-out member (PUT `.../check-out`):**

- Đã check-in, chưa check-out; set `CheckOutAt`, `ReceptionistCheckOutBy`, `Status = CheckedOut`.  
- **Không** cập nhật `MemberPackages.UsedSessions` / `RemainingSessions` trong code hiện tại.

**PT xác nhận (PUT `.../pt-confirm`):**

- `PtId` phải khớp `AssignedPTId`.
- Nếu mọi member trong phiên đều ở trạng thái kết thúc (`CheckedOut` / `Absent` / `Cancelled`) → `AttendanceSessions.Status = Closed`; ngược lại `CheckedOut`.

---

### 7.9 Đồng bộ hoa hồng (`PtCommissionEarningSync`)

**Điều kiện có hoa hồng:**

- `PaymentHistory` **Paid** và tồn tại `MemberPackage`.
- Có **ít nhất một** `MemberTrainingSchedule` cho `MemberPackageId` đó.

**Cách tính:**

- Lấy policy active của `PackageId` tại `CommissionEarnedAt` (ngày từ `EnrolledAt` lần đầu), có `EffectiveTo`; nếu không có → **15%** (`PayrollComputationDefaults.DefaultCommissionPercent`).
- `CommissionAmount` = làm tròn `FinalAmount * percent / 100`.

**Backfill:** `POST api/ptpayrolls/backfill-commissions` hoặc gọi tự động khi GET overview payroll / khởi động backend (`BackfillMissingFromSchedulesAsync`).

---

### 7.10 Module Lương PT (`PayrollView` → `api/ptpayrolls` + `api/ptdailybaserates` + `api/packageptcommissionpolicies`)

**Cấu hình:**

- **Lương/ngày:** Upsert qua `PTDailyBaseRates` — mặc định hệ thống **200.000 VNĐ** nếu PT chưa có rate active (`DefaultDailyBaseSalaryVnd`).
- **% hoa hồng theo gói:** `PackagePTCommissionPolicies` — **10%–20%** khi tạo.

**Tổng hợp (GET `api/ptpayrolls`):**

- Tham số: `ptId`, `payrollMonth` (yyyy-MM), `monthsCount`, `searchTerm`, `activityFilter` (all | has-data | no-data), `includeInactive`.
- Với mỗi PT và từng tháng: `WorkingDays` = số ngày **distinct** có session đủ check-in & check-out; `CommissionAmount` = tổng `PTCommissionEarnings` có `CommissionEarnedAt` (hoặc fallback `CommissionMonth`) thuộc tháng đó.

**Lưu bản ghi lương:** `POST api/ptpayrolls/generate` — upsert `PTPayrolls`.

---

### 7.11 Module Tài khoản (`AccountView` — Admin)

**Luồng:** Giống `api/accounts` — tạo user (bắt buộc password), cập nhật, khóa mềm `IsActive`, đổi role. Username unique.

---

### 7.12 Module Báo cáo (`ReportView` — Admin)

**Thanh toán:** Gọi `api/paymenthistories` với filter ngày/member/gói/trạng thái → xem trước grid → xuất **CSV** (toàn bộ dòng lọc).

**Lương:** Gọi `api/ptpayrolls` → xem trước → xuất CSV tổng hợp PT theo tháng.

---

## 8. Luồng tổng hợp (end-to-end)

### 8.1 Member mua gói và tập với PT

1. **Admin/Lễ tân** tạo Member, PT (nếu cần), Package.
2. **Thanh toán:** tạo `PaymentHistory`; xác nhận **Paid** → sinh `MemberPackage` (buổi = `TrainingDays`, có `EndDate`).
3. **Ngày tập:** trên **Chấm công**, đảm bảo phiên PT (`ensure-session`), PT **check-in / check-out** (trong ngày).
4. **Lịch tập Member:** ghi danh member (chọn `MemberPackage` còn buổi) vào phiên đúng PT.
5. **Tại CLB:** lễ tân **check-in / check-out** member; PT **pt-confirm** khi kết phiên.
6. **Hoa hồng:** sau bước ghi danh đầu tiên → có `PTCommissionEarning` (nếu Paid).
7. **Lương cuối tháng:** GET payroll / generate `PTPayrolls`; có thể **Đồng bộ hoa hồng** nếu thiếu dòng.

### 8.2 Hủy / sửa thanh toán

- **Failed:** xóa `MemberPackage` gắn đơn đó; sync hoa hồng (có thể xóa earning).
- **Sửa Package trên đơn Paid:** cập nhật luôn `MemberPackage` (session totals, end date).

---

## 9. Ghi chú triển khai & hạn chế đã biết

1. **`AppDbContext` (UI)** vẫn map `ScheduleMember` → bảng `ScheduleMembers` trong `OnModelCreating`, trong khi backend dùng **`MemberTrainingSchedules`** — **chỉ đăng nhập** dùng UI DbContext thường xuyên; nếu dùng UI DbContext cho bảng lịch cũ có thể **lệch schema**. Nên thống nhất mọi nghiệp vụ qua **API**.
2. **Số buổi đã dùng:** `UsedSessions` / `RemainingSessions` **không** được backend cập nhật tự động khi member check-out (chỉ điều chỉnh một phần khi PUT sửa chi tiết thanh toán). UI có thể hiển thị “còn X buổi” **chưa phản ánh** tiêu thụ thực tế nếu không bổ sung logic.
3. **Giá thanh toán:** Luôn bám `PackagePrice` tại thời điểm tạo/sửa API; không có giảm giá riêng trên `PaymentHistories` trong code hiện tại (cột discount đã bỏ ở migration Program).
4. **Bảo mật API:** Không thấy JWT/gateway; API đang **mở** — phụ thuộc mạng local / triển khai sau này.
5. **Khởi động backend:** `EnsureBusinessAnalysis4SchemaAsync` chạy DDL/UPDATE — cần quyền ALTER trên MySQL.

---

*Tài liệu phản ánh mã nguồn trong workspace SportClub tại thời điểm cập nhật; khi refactor API hoặc DB, cần chỉnh lại các mục 4–6 cho khớp.*
