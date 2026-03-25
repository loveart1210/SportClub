## 📌 User Request (VERBATIM)
Thiết kế lại giao diện các modul và giao diện cả hệ thống nhằm tối ưu trải nghiệm người dùng (UX) và giao diện (UI) theo tiêu chí sau:
- Giao diện tối giản (Minimalism): Tránh sử dụng quá nhiều màu sắc đậm hoặc icon phô trương, tạo không gian thoáng để người dùng tập trung vào nội dung chính.
- Tính nhất quán (Consistency): Đồng bộ hóa màu sắc, phông chữ, và biểu tượng trên toàn ứng dụng để tạo sự quen thuộc.
- Điều hướng đơn giản: Cấu trúc menu dễ đoán, giúp người dùng tìm kiếm thông tin nhanh chóng.
- Tối ưu hóa cảm ứng: Mở rộng vùng nhấn (touch target) hợp lý, đặc biệt trên thiết bị di động, tránh thao tác nhầm.
- Form điền thông tin tối ưu: Đơn giản hóa các form đăng ký/đăng nhập để giảm thiểu gánh nặng cho người dùng.

## 🎯 Tiêu chí nghiệm thu (Acceptance Criteria)
| ID | Criterion |
|----|-----------|
| AC1 | Minimalism: mỗi trang có phân cấp thị giác rõ ràng, header tối đa 1 nút primary, tránh nhiều CTA cạnh tranh. |
| AC2 | Consistency: typography, spacing, bo góc, màu sắc, icon, và state của component được chuẩn hoá và tái sử dụng xuyên suốt. |
| AC3 | Navigation clarity: sidebar ổn định, active state rõ, người dùng biết mình đang ở đâu qua page title (và breadcrumb khi cần). |
| AC4 | Simple navigation: 3 tác vụ chính của Receptionist (tìm hội viên, thu phí, gia hạn/đổi gói) tới được điểm vào luồng trong ≤ 2 click từ màn hình sau login. |
| AC5 | Touch targets: các control tương tác chính đạt baseline hit target (≥ 40×40 DIP) và khoảng cách đủ để tránh bấm nhầm. |
| AC6 | Forms: login tối giản; form theo pattern label/field nhất quán, validation inline, và hỗ trợ bàn phím tốt. |
| AC7 | Tables: search/filter/sort/pagination theo 1 pattern chuẩn và áp dụng nhất quán cho các module danh sách. |
| AC8 | States: các trang danh sách và dashboard có đủ loading/empty/error/loaded theo một chuẩn. |
| AC9 | Handoff implement: spec có tokens, layout patterns, và “style contract” (implicit vs keyed) để tránh quyết định ad-hoc khi code. |

### Definition of Done (cách kiểm chứng AC)
- AC1: header mỗi màn hình chỉ có tối đa 1 nút primary; các action khác là secondary hoặc đưa vào menu.
- AC5: áp dụng hit target ≥ 40×40 DIP cho Button/MenuItem/sidebar item/row action, và khoảng cách ≥ 5 DIP giữa các target.
- AC7: áp dụng đúng 1 chuẩn filter bar + table toolbar cho các trang: Member, PT, Packages, Payment, Reports.
- AC8: mỗi trang danh sách có đủ 4 trạng thái: loading (progress/skeleton), empty (gợi ý + CTA), error (retry), loaded.

## 📋 Requirements Registry
| ID | Requirement | Priority |
|----|-------------|----------|
| R1 | Minimal, uncluttered UI with strong content focus | H |
| R2 | System-wide consistency (colors, typography, spacing, icons, states) | H |
| R3 | Predictable navigation with clear “where am I” signals | H |
| R4 | Touch-friendly targets and spacing suitable for desktop touch / kiosk scenarios | H |
| R5 | Optimized login and form patterns to reduce input friction | H |
| R6 | Standardized table/list pattern across modules | H |
| R7 | Role-based dashboards (Admin vs Receptionist) tuned to real tasks | H |
| R8 | Keyboard accessibility (tab order, enter submit, access keys) | M |
| R9 | Safe destructive actions (confirmations, clear copy) | H |

## 🧭 Current State (Constraints & Findings)
- App is WPF desktop (`SportClub.UI`), current navigation uses `ListBox` + code-behind swapping `MainContentHost.Content`.
- Modules: Member, PT, Packages, Schedule, Payment, Reports; Admin/Receptionist dashboards exist but are placeholders.
- Touch target sizes are currently small (28–30px common; DataGrid row ~36px).
- Placeholder text is currently implemented as `TextBox.Text="Tìm theo..."` (not a true watermark).
- Light theme exists; redesign must build on a consistent design system rather than per-view styling.

## ✅ Out of scope / Non-goals
- Changing the core navigation architecture (still code-behind swapping `MainContentHost.Content` for now).
- Adding a full registration/onboarding system (unless explicitly requested).
- Adding Dark mode (this spec is Light-first; dark may be planned later).
- Replacing the entire icon system with a third-party UI framework.

---

## 1) Design System (Minimal + Consistent)

## 1.0 Design Tokens (Source of Truth)
This section defines the canonical tokens and state mappings for implementation. No ad-hoc colors/sizes should be introduced outside the token system.

### Color tokens (semantic)
Base surfaces:
- `Color.Bg`: app background
- `Color.Surface`: primary surface (cards/panels/forms)
- `Color.SurfaceAlt`: secondary surface (headers/subsections)

Borders:
- `Color.Border`: default border/divider
- `Color.BorderStrong`: active/strong border

Text:
- `Color.Text.Primary`
- `Color.Text.Secondary`
- `Color.Text.Disabled`
- `Color.Text.OnAccent`

Accents / status:
- `Color.Primary` (+ `Hover`, `Pressed`)
- `Color.Success` (+ `Hover`, `Pressed`)
- `Color.Warning` (+ `Hover`, `Pressed`)
- `Color.Danger` (+ `Hover`, `Pressed`)
- `Color.FocusRing`

Navigation + table:
- `Color.Nav.ActiveBg`
- `Color.Nav.Indicator`
- `Color.Table.RowHover`
- `Color.Table.RowSelected`
- `Color.Table.CellCurrent`

### Light token values (baseline)
These values should align with the existing Light theme palette used in the app.
| Token | Value (hex) |
|---|---:|
| Color.Bg | #F6F7F9 |
| Color.Surface | #FFFFFF |
| Color.SurfaceAlt | #F1F3F5 |
| Color.Border | #D0D7DE |
| Color.BorderStrong | #AAB4BE |
| Color.Text.Primary | #111827 |
| Color.Text.Secondary | #6B7280 |
| Color.Text.Disabled | #9CA3AF |
| Color.Text.OnAccent | #FFFFFF |
| Color.Primary | #2563EB |
| Color.Primary.Hover | #1D4ED8 |
| Color.Primary.Pressed | #1E40AF |
| Color.Success | #16A34A |
| Color.Success.Hover | #15803D |
| Color.Success.Pressed | #166534 |
| Color.Warning | #D97706 |
| Color.Warning.Hover | #B45309 |
| Color.Warning.Pressed | #92400E |
| Color.Danger | #DC2626 |
| Color.Danger.Hover | #B91C1C |
| Color.Danger.Pressed | #991B1B |
| Color.FocusRing | #93C5FD |
| Color.Nav.ActiveBg | #DBEAFE |
| Color.Nav.Indicator | #2563EB |
| Color.Table.RowHover | #EEF6FF |
| Color.Table.RowSelected | #DBEAFE |
| Color.Table.CellCurrent | #93C5FD |

### Contrast baseline (practical targets)
- Body text on `Color.Surface` / `Color.Bg`: target ≥ 4.5:1.
- Focus ring / active indicators on `Color.Surface` and `Color.Bg`: target ≥ 3:1 visibility.

### Sizing tokens (touch + consistency)
- `Size.Control.Height`: 40 (default)
- `Size.Control.Height.Compact`: 36 (optional)
- `Size.Sidebar.ItemHeight`: 44
- `Size.Table.RowMinHeight`: 44 (default touch-friendly)
- `Size.Table.HeaderHeight`: 44 (default touch-friendly)
- `Size.Icon`: 16 / 20 / 24 (use consistently)

Token values (unit = DIP):
| Token | Value |
|---|---:|
| Size.Control.Height | 40 |
| Size.Control.Height.Compact | 36 |
| Size.Sidebar.ItemHeight | 44 |
| Size.Table.RowMinHeight | 44 |
| Size.Table.HeaderHeight | 44 |
| Size.Icon.Sm | 16 |
| Size.Icon.Md | 20 |
| Size.Icon.Lg | 24 |

### Radius tokens
- `Radius.Sm`: 6
- `Radius.Md`: 10

Token values (unit = DIP):
| Token | Value |
|---|---:|
| Radius.Sm | 6 |
| Radius.Md | 10 |

### Spacing tokens
- `Space.8`, `Space.12`, `Space.16`, `Space.24`
- `Page.Padding`: 24
- `Card.Padding`: 16
- `Form.RowGap`: 12

Token values (unit = DIP):
| Token | Value |
|---|---:|
| Space.8 | 8 |
| Space.12 | 12 |
| Space.16 | 16 |
| Space.24 | 24 |
| Page.Padding | 24 |
| Card.Padding | 16 |
| Form.RowGap | 12 |

### Typography tokens
- `Font.Family`: Segoe UI (Windows default)
- `Font.Size.12/13/14/16/18/24`
- `Font.Weight.Regular/SemiBold`

Text style mapping (use fixed values; no ranges):
| TextStyle | FontSize | FontWeight |
|---|---:|---|
| TextStyle.PageTitle | 24 | SemiBold |
| TextStyle.SectionTitle | 18 | SemiBold |
| TextStyle.Body | 14 | Regular |
| TextStyle.Caption | 12 | Regular |

Typography implementation note:
- Keep vertical rhythm simple: center text vertically within `Size.Control.Height` and `Size.Table.RowMinHeight` by using consistent padding and alignment. If explicit line height is needed later, introduce `LineHeight.Body` and `LineHeight.Caption` tokens.

### State mapping (must be consistent)
Buttons:
- Default / Hover / Pressed / Disabled / Focus
Inputs:
- Default / Hover / Focus / Error / Disabled / ReadOnly
Navigation:
- Default / Hover / Active
Tables:
- Row hover / Row selected / Current cell focus cue

### 1.1 Typography
Define a small scale (fixed, source of truth):
- Page title (H1): 24, SemiBold
- Section title (H2): 18, SemiBold
- Body: 14, Regular
- Caption/help: 12, Regular, muted

Rules:
- Avoid mixing too many weights; use SemiBold for titles and Regular for body.
- Use muted text for secondary information only.

### 1.2 Spacing & layout rhythm
Adopt a standard spacing scale:
- 8: intra-component spacing (icon-to-text, small gaps)
- 12: label-to-field spacing
- 16: section spacing
- 24: page padding

### 1.3 Radii & borders
- `Radius.Sm`: 6 (popups, small surfaces)
- `Radius.Md`: 10 (cards/panels)
- Borders: subtle default border + stronger border on focus/active

### 1.4 Touch targets
Baseline:
- Frequent actions and nav items: **≥ 40×40 DIP**
- Minimum spacing between targets: **≥ 5 DIP**

### 1.5 Iconography (minimal)
Rules:
- Prefer icon + text for primary actions; avoid icon-only unless high familiarity.
- Use one icon style set (line/outline) and keep size consistent.

---

## 2) Information Architecture (IA) & Navigation

### 2.1 Sidebar menu (stable ordering)
1. Tổng quan
2. Hội viên
3. PT
4. Gói dịch vụ
5. Lịch
6. Thanh toán
7. Báo cáo (Admin only)
8. Cài đặt (optional)

### 2.2 Navigation clarity rules
- Active menu item must have both background highlight + indicator.
- Each page must display a page title in the same place.
- Use breadcrumbs only for drill-down flows (e.g., Member → Payment history → Payment detail).

### 2.3 Receptionist “quick tasks”
Receptionist dashboard should expose:
- Search member
- New payment
- Renew/switch package
- Today schedule overview (if applicable)

## 2.4 Role Access Matrix (Implementability)
| Module | Admin | Receptionist | Default landing | Notes |
|---|---|---|---|---|
| Dashboard | ✅ | ✅ | Role-based | Admin = KPI/warnings; Receptionist = quick tasks |
| Member | ✅ | ✅ | Member list | Receptionist flow-first |
| PT | ✅ | ✅ | PT list | Some admin-only actions optional |
| Packages | ✅ | ✅ | Packages list | Status changes may be admin-only |
| Schedule | ✅ | ✅ | Schedule list | Create schedule may be admin-only |
| Payment | ✅ | ✅ | Payment history | Receptionist primary module |
| Reports | ✅ | ❌ | Reports landing | Admin-only |

### Action permissions (explicit)
| Module | Action | Admin | Receptionist |
|---|---|---|---|
| Member | Create/Edit | ✅ | ✅ |
| Member | Deactivate | ✅ | ❌ |
| PT | Create/Edit | ✅ | ✅ |
| PT | Deactivate | ✅ | ❌ |
| Packages | Create/Edit | ✅ | ✅ |
| Packages | Change status | ✅ | ❌ |
| Schedule | Create schedule | ✅ | ❌ |
| Payment | New payment | ✅ | ✅ |
| Reports | Export | ✅ | ❌ |

---

## 3) Standard Page Layout Blueprints

### 3.1 List module blueprint (Member / PT / Packages / Payment / Reports)
**Header row**
- Title (left)
- Primary action (right): “+ Add …” / “New payment” / “Export”
- Secondary actions in overflow (optional)

**Filter row**
- Search (with clear button)
- Status filter
- Date range (for Payment/Reports)
- Advanced filters (collapsible/drawer if needed)

**Content**
- Table/DataGrid with sticky header
- Empty state with a helpful next step (e.g., “Add your first member”)

### 3.2 Master–detail blueprint (Member / PT / Packages)
Left: list (table)
Right: details panel
- Sectioned form with consistent label/field layout
- Save (primary), Deactivate/Status change (danger/warning) clearly separated

### 3.3 Schedule blueprint
Left: schedules list
Right: tabs:
- Schedule info
- Enrolled members (sub-table + enroll control)

### Blueprint mapping (module → layout)
| Module | Blueprint |
|---|---|
| Member | Master–detail |
| PT | Master–detail |
| Packages | Master–detail |
| Schedule | Split + tabs |
| Payment | List + (New payment dialog) |
| Reports | List + filters + export (full-width) |

---

## 4) Tables Pattern (Consistency)
Standardize:
- Search always top-left in filter row
- “Refresh” is secondary (avoid over-emphasis)
- Row actions: minimal (context menu)
- Selection states: hover, selected, current cell focus visible
- Pagination and summary at bottom (when needed)

### Table toolbar contract (AC7)
- Trái: Search → filters (status/date) → filter chips/count (optional)
- Giữa/phải: Clear filters (secondary) → Refresh (secondary, optional) → Export (secondary)
- Sort: click header only (không thêm dropdown riêng nếu không bắt buộc)
- Bottom: Summary (trái) + Pagination (phải)

---

## 5) Forms Pattern (Optimized Inputs)

### 5.1 Label placement
Default: top-aligned labels for clarity and scanning.

### 5.2 Watermark / placeholder rule (critical)
- Do not use `TextBox.Text` as placeholder.
- Use a true watermark pattern (adornment/overlay) or separate hint text.

### 5.3 Validation
- Inline errors per field
- Optional error summary at top for long forms after submit
- Copy must be actionable (“Số điện thoại không hợp lệ. Ví dụ: …”)

### 5.4 Keyboard flows
- Enter submits primary action in forms
- Tab order matches visual order
- Add access keys for high-frequency actions (Add/Save/Search/Export)

### Keyboard baseline (WPF)
- Ctrl+F: focus the primary search box on list pages.
- Esc: close dialog/drawer; clear transient overlays.
- Enter: activate the primary action in dialogs and submit the focused form when valid.
- Access key convention: Alt+S (Save), Alt+N (New), Alt+F (Filter), Alt+X (Export) — avoid conflicts.

Access key collision rule:
- Ưu tiên access key cho CTA trong dialog trước.
- Không dùng access key trùng với navigation cấp 1 (sidebar/top bar).
- Nếu trùng: đổi chữ cái (Export → Alt+X), hoặc dùng số cho tab (Alt+1/2/3).

---

## 6) Role-based UX

### Admin
- KPIs, warnings, management shortcuts, reports

### Receptionist
- Task-first dashboard and flows (member lookup + payment + renew)

---

## 7) States & Feedback (Minimal but explicit)
Required states:
- Loading: skeleton/progress
- Empty: guidance + CTA
- Error: friendly message + retry
- Success: non-intrusive confirmation (toast/status)

Destructive actions:
- Confirm dialog with consequence copy

### Message severity rules
- Success: non-blocking toast/status message.
- Validation errors: inline + optional summary.
- Destructive actions: confirmation dialog; for irreversible actions, require a stronger confirmation step (explicit acknowledgement).

---

## 8) Style Contract (Handoff for Implementation)
To avoid per-screen ad-hoc styling:

### Implicit styles (global defaults)
Apply implicit styles for:
- TextBlock, TextBox, PasswordBox, ComboBox, DataGrid, TabItem, ScrollBar, ToolTip, ContextMenu, MenuItem

### Keyed styles (variants)
Define keyed styles for:
- Primary button: `Style.Button.Primary`
- Secondary button: `Style.Button.Secondary` (default)
- Danger button: `Style.Button.Danger`
- Success button: `Style.Button.Success`
- Warning button: `Style.Button.Warning`

### Sizing contract (touch-friendly)
- Default input height: 40
- Default button height: 40
- DataGrid row min height: 44 (default)
- Sidebar item height: ≥ 44

---

## 9) Component Inventory & Variants (Implementation-ready)

### Buttons
Variants:
- Primary: `Style.Button.Primary`
- Secondary: `Style.Button.Secondary` (default)
- Success / Warning / Danger
Rules:
- Only 1 primary CTA in page header.
- Icon+text for primary actions; avoid icon-only unless universally understood.

States:
- Hover/Pressed/Disabled/Focus must be visible and consistent.

### Inputs
- TextBox / PasswordBox / ComboBox / DatePicker / SearchBox (with clear)
States:
- Default/Hover/Focus/Error/Disabled/ReadOnly
Validation:
- Inline error message, max 2 lines; optional top summary for long forms.

### DataGrid
- Row min height: 44
- Header height: 44
- Row actions: context menu preferred to reduce clutter
- Selection: selected vs hover distinguishable; current cell cue visible

### Tabs
- Selected state obvious (indicator + text style)

### Dialogs
- Confirm / Info / Error
- Footer: **[Cancel/Secondary] ở trái**, **[Primary] ở phải**. Với destructive action, Primary vẫn ở phải nhưng dùng style Danger.
- Destructive actions require explicit confirmation text.

### Empty/Loading/Error states
- Empty: short explanation + CTA
- Error: friendly copy + retry

---

## 10) Key User Flows (Step-by-step)

### Flow A: Find member → open detail
- Entry: Receptionist dashboard search OR Member module search
- Steps: type search → results list → select row → detail opens in right panel
- Failure: no results → show “No results” state + clear filters CTA

### Flow B: Take payment (Receptionist)
- Entry: “New payment” CTA
- Steps: select member → select package → input amount → confirm → success message → return to payment history with new row highlighted
- Failure: validation errors inline + summary; network/DB errors show retry

### Flow variants (explicitly out of scope unless requested)
- Refund / cancel payment
- Edit historical transactions
- Print receipt

### Flow C: Renew / switch package
- Entry: Member detail panel action
- Steps: choose target package + effective date → confirm → success → reflect updated status
- Failure: invalid state (expired, unpaid) shows guidance.

### Flow D: Login (optimized)
- Entry: Login screen
- Steps: enter username/password → submit (Enter) → role resolved (or selected) → main window opens
- Failure: invalid credentials → inline error; CapsLock hint optional.

### Flow variants (explicitly out of scope unless requested)
- Forgot password / reset password

---

## 11) WPF Implementation Notes (Non-code)
Recommended ResourceDictionary structure to keep consistency:
- `Theme/Tokens.Colors.xaml` (semantic colors)
- `Theme/Tokens.Sizes.xaml` (heights, paddings, spacing)
- `Theme/Typography.xaml`
- `Theme/Controls.Buttons.xaml`
- `Theme/Controls.Inputs.xaml`
- `Theme/Controls.DataGrid.xaml`
- `Theme/Shell.xaml` (sidebar + header patterns)

Rule:
- Views should not set per-control colors/sizes ad-hoc; consume styles and tokens from App-level resources.

---

## 12) Implementation Plan (phased)
1. Establish design tokens (spacing, typography, sizes) and apply to shared styles.
2. Refactor shell navigation visuals (sidebar active state, page header).
3. Standardize list pages (filters + table toolbar).
4. Standardize master-detail panels (form sections, actions).
5. Rework login for minimal friction (watermark, validation, keyboard).
6. Add consistent empty/loading/error states.

---

## Decisions (Locked for Phase 1)
- Density: **Comfortable** is the default (touch-friendly). Compact mode is **out of scope** for Phase 1.
- Touch/kiosk: the app is **touch-friendly** (desktop) but not a dedicated kiosk product. We still enforce the baseline touch targets (AC5) for primary interactions.
- Auth scope: **login only** in Phase 1; registration and password reset are out of scope unless explicitly requested.

## AC4 Verification Mapping (≤ 2 clicks from first screen after login)
Click counting rule:
- Clicking a sidebar item or a dashboard quick action counts as 1 click.
- Selecting a row in a table is counted as an in-page interaction, not navigation; AC4 focuses on reaching the task entry point.

| Task | Path (Receptionist) | Clicks | Pass condition |
|---|---|---:|---|
| Find member | Dashboard → Search member (focus search box) | 1 | Search input focused and ready to type |
| Find member (alt) | Sidebar “Hội viên” → Search | 1 | Member list opens with search available |
| New payment | Dashboard → New payment | 1 | Payment dialog/page opens |
| New payment (alt) | Sidebar “Thanh toán” → New payment | 2 | Payment module opens + new payment CTA visible |
| Renew/switch package | Sidebar “Hội viên” → Select member → Renew/Switch in detail | 1 (+ in-page) | Entry point reachable immediately from Member module |

## Breadcrumb rule (not ad-hoc)
Breadcrumbs are used only in drill-down pages, e.g.:
- Member list → Member detail → Payment history
- Payment history → Payment detail/receipt view (if implemented)
All other module landing pages do not use breadcrumbs.

