## Codebase UI Scout (SportClub.UI) for UX/UI Redesign

### High-level structure
- WPF desktop app: `SportClub.UI` with `MainWindow` as shell and `LoginWindow` as entry.
- Navigation is handled in code-behind via `ListBox` selection and swapping `MainContentHost.Content`.
- Role-based UI differences:
  - Admin sees Reports; Receptionist does not.
  - Some buttons are enabled/disabled based on role.

---

## Current modules and layouts

### Login
- `LoginWindow`: single form (username, password, role, remember me).

### Dashboard
- `AdminHomeView`, `ReceptionistHomeView`: placeholder content.
- `DashboardView` exists but not used in current navigation.

### Member
- `MemberView`: filter bar + master-detail split:
  - Left: DataGrid list
  - Right: details form panel with Save/Deactivate actions

### PT
- `PtView`: same pattern as Member (filter bar + split list/detail).

### Packages
- `PackageView`: filter bar (search + 2 ComboBoxes) + split list/detail.

### Schedule
- `ScheduleView`: filter bar + split:
  - Left: schedules DataGrid
  - Right: TabControl (schedule info + enrolled members subtable + enroll action)

### Payment
- `PaymentHistoryView`: filter bar + full-width DataGrid (no detail panel).

### Reports
- `ReportView`: placeholder (TabControl + content panel).

---

## Existing reusable patterns
- Consistent shell: top bar + sidebar + content card.
- Common module pattern:
  - Horizontal filter bar (Row 0)
  - DataGrid with shared styling
  - Frequent master-detail split (list + details)
- Central theme resources exist (Light theme) with shared control styles.

---

## UX issues observed in XAML
- Touch targets often small: many inputs/buttons at 28–30px height; DataGrid row min height 36px.
- “Placeholder” implemented as `TextBox.Text="Tìm theo..."` (not a true watermark) → usability issue.
- Forms are dense: small heights, tight vertical spacing in right-side panels.
- Navigation relies on string labels in a switch-case (fragile for future renaming/localization).
- `LoginWindow` fixed size (`NoResize`) may break on high DPI or smaller screens.

---

## Key files inventory
| File | Purpose | Notes |
|---|---|---|
| `SportClub.UI/MainWindow.xaml` | App shell (top bar + sidebar + content host) | Navigation ListBox, content card |
| `SportClub.UI/MainWindow.xaml.cs` | Navigation + role restrictions | Switch by menu label; enable/disable actions |
| `SportClub.UI/LoginWindow.xaml` | Login form | Minimal form but fixed sizing |
| `SportClub.UI/LoginWindow.xaml.cs` | Login logic | Opens `MainWindow(role, fullName)` |
| `SportClub.UI/Views/MemberView.xaml(+.cs)` | Member module | Master-detail; dense form panel |
| `SportClub.UI/Views/PtView.xaml(+.cs)` | PT module | Similar to Member |
| `SportClub.UI/Views/PackageView.xaml(+.cs)` | Packages module | Filters + master-detail |
| `SportClub.UI/Views/ScheduleView.xaml(+.cs)` | Schedule module | Split + tabs + subtable |
| `SportClub.UI/Views/PaymentHistoryView.xaml(+.cs)` | Payment list | Full-width DataGrid |
| `SportClub.UI/Views/ReportView.xaml(+.cs)` | Reports | Placeholder |
| `SportClub.UI/Views/Admin/AdminHomeView.xaml` | Admin dashboard | Placeholder |
| `SportClub.UI/Views/Receptionist/ReceptionistHomeView.xaml` | Receptionist dashboard | Placeholder |
| `SportClub.UI/Themes/*` | Theme + shared styles | Light palette + shared control styles |

