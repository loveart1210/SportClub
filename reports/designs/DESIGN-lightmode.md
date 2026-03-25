## 📌 User Request (VERBATIM)
Chỉnh hệ thống này sang lightmode.

## 🎯 Acceptance Criteria
| ID | Criterion |
|----|-----------|
| AC1 | All in-scope windows/views render as Light mode by default (no dark backgrounds / low-contrast text). |
| AC2 | Core controls (Button, TextBox, PasswordBox, ComboBox, DataGrid, TabItem) have consistent hover/pressed/disabled/focus/validation states in Light mode. |
| AC3 | No hardcoded dark hex colors remain in XAML for UI chrome (background/foreground/border/fill/stroke) within in-scope UI, except documented asset exceptions. |
| AC4 | DataGrid header/rows/hover/selection are readable and consistent with Light tokens. |
| AC5 | Icons/images remain visible on light surfaces (no “white on white”). |
| AC6 | App runs without XAML resource lookup errors after theme refactor. |
| AC7 | Focus indicators (keyboard) remain clearly visible across all focusable controls. |
| AC8 | Popups (ComboBox dropdown, ContextMenu, ToolTip) render with light backgrounds and readable text. |
| AC9 | Repo-wide check for **UI chrome** hex literals returns zero results in `SportClub.UI/**/*.xaml`, allowing hex **only** in palette file(s) (e.g., `SportClub.UI/Themes/Colors.Light.xaml`). |

## 📋 Requirements Registry
| ID | Requirement | Priority | Notes / Assumptions |
|----|-------------|----------|---------------------|
| R1 | Switch UI to Light mode as the default theme across the application. | H | “System” interpreted as the whole app UI. |
| R2 | Define a consistent Light palette and centralize it as reusable theme tokens (Brush keys). | H | Keep existing `Brush.*` key names where possible. |
| R3 | Ensure control interaction states (hover/pressed/disabled/focus/validation) remain visible and consistent. | H | Focus ring must be clearly visible on light surfaces. |
| R4 | Refactor views to remove hardcoded dark hex colors and use theme tokens instead. | H | Prioritize shell + login + most-used views first. |
| R5 | Ensure DataGrid and TabItem styling aligns with Light theme. | H | DataGrid is commonly problematic without explicit templates/styles. |
| R6 | Ensure popup surfaces (ComboBox dropdown, ContextMenu/ToolTip if customized) match Light theme. | M | Implement only if app has custom popups/menus. |
| R7 | Maintainability: theme should be dictionary-driven (easy future Dark mode re-introduction). | M | Use `MergedDictionaries` and `DynamicResource` for theme-bound brushes. |
| R8 | Accessibility: meet WCAG contrast targets where practical (text and non-text UI). | M | Text ≥ 4.5:1, non-text UI indicators ≥ 3:1. |

## 🧭 Current State (Codebase Findings Summary)
- UI tech: WPF (`SportClub.UI`, `net10.0-windows`).
- No third-party UI theme frameworks detected (MaterialDesign/MahApps/HandyControl/etc.).
- Theme tokens and global styles currently live in `SportClub.UI/App.xaml` (no separate ResourceDictionary files).
- Many windows/views hardcode dark colors directly in XAML (not using `Brush.*` tokens), e.g. `MainWindow.xaml`, `LoginWindow.xaml`, and multiple `Views/*.xaml`.

## 📦 Scope Inventory (Must Be Verified)
The user request implies “the whole system”. For this project, **in-scope** is defined as:
- **All UI surfaces under `SportClub.UI`**: every `Window`, `Page` (if any), `UserControl`, and any custom dialogs/popups used by the app.
- Any popup-like surfaces: ComboBox dropdowns, ContextMenu, ToolTip, DatePicker popup, etc.

The table below is a **priority hotspot list** from current codebase findings; it is **not** a limit on scope. The implementation must still **audit the rest** of `SportClub.UI` to prevent “dark leftovers”.

| Surface Type | Path(s) / Examples | Must-pass condition |
|---|---|---|
| App resources | `SportClub.UI/App.xaml` | Light tokens + merged dictionaries load without runtime errors. |
| Shell window | `SportClub.UI/MainWindow.xaml` | Background/panels/text use Light tokens; navigation selection/hover readable. |
| Login window | `SportClub.UI/LoginWindow.xaml` | Form surfaces and states (focus/validation) readable on Light. |
| Primary views | `SportClub.UI/Views/DashboardView.xaml` | No dark leftovers; text contrast ok. |
| Primary views | `SportClub.UI/Views/MemberView.xaml` | DataGrid + forms + action buttons consistent Light states. |
| Primary views | `SportClub.UI/Views/PtView.xaml` | Same as above. |
| Primary views | `SportClub.UI/Views/PackageView.xaml` | Same as above incl. warning actions. |
| Primary views | `SportClub.UI/Views/ScheduleView.xaml` | Tabs + DataGrid + filters consistent Light. |
| Primary views | `SportClub.UI/Views/PaymentHistoryView.xaml` | Filters + DataGrid consistent Light. |
| Primary views | `SportClub.UI/Views/ReportView.xaml` | Layout surfaces + text contrast ok. |
| Role dashboards | `SportClub.UI/Views/Admin/AdminHomeView.xaml` | No dark leftovers; text contrast ok. |
| Role dashboards | `SportClub.UI/Views/Receptionist/ReceptionistHomeView.xaml` | No dark leftovers; text contrast ok. |
| Popups | ComboBox dropdowns | Light surface, hover/selected readable. |
| Popups | Context menus (if used) | Light surface, hover/selected readable. |
| Popups | Tooltips (if used) | Light surface, readable text. |

Minimum control audit list (even if you don’t fully restyle them, they must not remain dark/low-contrast):
- Button (primary/secondary), TextBox, PasswordBox, ComboBox, TabControl/TabItem, DataGrid
- CheckBox, RadioButton
- ListView/ListBox + ListBoxItem
- DatePicker (popup calendar)
- Menu/ContextMenu/MenuItem
- ScrollBar
- GroupBox/Expander (if present)
- Icons: `Path`/`Shape` fills/strokes should reference tokens (no hardcoded dark fills)

## 🎨 Light Theme Spec

### Token Strategy
- Keep existing `Brush.*` keys where possible, update values to Light palette.
- Add a minimal set of new tokens to avoid re-introducing view-level hex literals for states (hover/pressed/focus/disabled/validation).
- All brush references in control styles/templates should use **DynamicResource** to support future runtime switching (even if Light is default now).

### Token definition format (non-negotiable)
- Consumption rule (non-negotiable): UI templates/styles must consume **`Brush.*`** tokens via `{DynamicResource Brush.*}` (no inline hex in UI chrome).
- Definition flexibility: you may define:
  - `Brush.*` as `SolidColorBrush` directly, and/or
  - `Color.*` + `Brush.*` where `Brush.*` references `Color.*`.
- Hex literals are **allowed only** in the palette file(s) (e.g., `SportClub.UI/Themes/Colors.Light.xaml` or `SportClub.UI/Themes/Colors.*.xaml`).
- Outside theme dictionaries, do **not** set XAML UI chrome with `#...` values; always bind to tokens via `{DynamicResource Brush.*}`.

### Token Table (Light Palette)
Core tokens (keep/standardize existing keys):
| Resource Key | Light Value | Usage |
|---|---:|---|
| Brush.Bg | #F6F7F9 | App/window background |
| Brush.Surface | #FFFFFF | Cards/panels/forms |
| Brush.Surface2 | #F1F3F5 | Headers/subtle sections |
| Brush.Border | #D0D7DE | Default borders/dividers |
| Brush.BorderStrong | #AAB4BE | Active/strong borders |
| Brush.Text | #111827 | Primary text |
| Brush.TextMuted | #6B7280 | Secondary text/hints |
| Brush.Primary | #2563EB | Primary action/selection |

Recommended new tokens (minimal but practical):
| Resource Key | Light Value | Usage |
|---|---:|---|
| Brush.PrimaryHover | #1D4ED8 | Primary hover |
| Brush.PrimaryPressed | #1E40AF | Primary pressed |
| Brush.OnPrimary | #FFFFFF | Text/icon on primary |
| Brush.FocusRing | #93C5FD | Focus ring |
| Brush.Selection | #DBEAFE | Hover/selection background |
| Brush.DisabledBg | #ECEFF3 | Disabled background |
| Brush.DisabledText | #9CA3AF | Disabled foreground |
| Brush.DisabledBorder | #D8DEE6 | Disabled border |
| Brush.Danger | #DC2626 | Error/validation |
| Brush.DangerBg | #FEE2E2 | Error background |
| Brush.Warning | #D97706 | Warning accent |
| Brush.WarningBg | #FEF3C7 | Warning background |
| Brush.Success | #16A34A | Success accent |
| Brush.SuccessBg | #DCFCE7 | Success background |
| Brush.Link | #2563EB | Link text |

Interactive surface tokens (must-have to avoid view-level hex literals):
| Resource Key | Light Value | Usage |
|---|---:|---|
| Brush.SecondaryHover | #F1F3F5 | Secondary button hover background |
| Brush.SecondaryPressed | #E5E7EB | Secondary button pressed background |
| Brush.TabIndicator | #2563EB | Selected tab indicator (if used) |
| Brush.PopupBorder | #D0D7DE | Popup border (ComboBox, ContextMenu) |
| Brush.MenuBg | #FFFFFF | ContextMenu background |
| Brush.MenuHover | #DBEAFE | MenuItem hover background |
| Brush.TooltipBg | #F1F3F5 | Tooltip background (light tooltip) |
| Brush.TooltipText | #111827 | Tooltip text (light tooltip) |
| Brush.ScrollbarTrack | #F1F3F5 | Scrollbar track |
| Brush.ScrollbarThumb | #C7CED6 | Scrollbar thumb |
| Brush.ScrollbarThumbHover | #AAB4BE | Scrollbar thumb hover |
| Brush.ScrollbarThumbPressed | #98A2B3 | Scrollbar thumb pressed |
| Brush.DataGridRowHover | #EEF6FF | DataGrid row hover background |
| Brush.DataGridRowSelected | #DBEAFE | DataGrid selected background |
| Brush.DataGridCellCurrent | #93C5FD | Current cell focus outline/background cue |
| Brush.DataGridHeaderHover | #ECEFF3 | DataGrid header hover background |

## 🧩 Component Styling Guidelines (Light)

## 🧾 Style Contract (How styles are applied)
To ensure consistency (AC2), the implementation must follow this contract:

### Implicit styles (global defaults)
These controls should receive an **implicit style** (no `x:Key`) so views do not need `Style=...` for the default appearance:
- `TextBlock`, `TextBox`, `PasswordBox`, `ComboBox`, `ComboBoxItem`
- `DataGrid`, `DataGridColumnHeader`, `DataGridCell`, `DataGridRow`
- `TabItem` (and optionally `TabControl` if you provide a template)
- `ScrollBar`
- `ContextMenu`, `MenuItem`, `ToolTip`

### Keyed variant styles (explicit opt-in)
Some controls require variants; define keyed styles with stable names:
- Buttons:
  - `Style.Button.Primary` (keyed): primary action buttons
  - `Style.Button.Secondary` (keyed): default/neutral buttons
  - (optional) `Style.Button.Danger`, `Style.Button.Success`, `Style.Button.Warning` if the UI uses colored actions frequently

Rule:
- If a `Button` does not set `Style`, it uses the app-wide implicit “secondary” look (neutral). Use `Style.Button.Primary` only for main actions.

### TextBlock
- Foreground: `Brush.Text`
- Secondary: `Brush.TextMuted`
- Disabled: `Brush.DisabledText`
- Link: `Brush.Link` (underline on hover if desired)

### TextBox
Default:
- Background `Brush.Surface`, Foreground `Brush.Text`, Border `Brush.Border`
Hover:
- Border `Brush.BorderStrong`
Focus:
- Border `Brush.Primary`, focus ring `Brush.FocusRing` (2px)
Disabled:
- Background `Brush.DisabledBg`, Foreground `Brush.DisabledText`, Border `Brush.DisabledBorder`
Validation:
- Border `Brush.Danger`, optional background `Brush.DangerBg`, validation text `Brush.Danger`

### PasswordBox (WPF note)
`PasswordBox` does not behave like `TextBox` for simple setters; to fully control appearance in Light mode you typically need a **template-based** approach.
Guideline:
- Apply the same background/border/focus/disabled/validation **visual rules** as `TextBox`, but implement them via `PasswordBox` template and triggers (use `Brush.*` via `DynamicResource`).

### ComboBox (including dropdown)
Default:
- Background `Brush.Surface`, Foreground `Brush.Text`, Border `Brush.Border`
Hover:
- Border `Brush.BorderStrong`
Focus:
- Border `Brush.Primary`, focus ring `Brush.FocusRing`
Dropdown popup:
- Background `Brush.Surface`
- Item hover/selected: `Brush.Selection`
- Item text: `Brush.Text`

### Button
Primary:
- Background `Brush.Primary`, Foreground `Brush.OnPrimary`, Border `Brush.Primary`
- Hover `Brush.PrimaryHover`, Pressed `Brush.PrimaryPressed`
- Disabled uses `Brush.Disabled*`
Secondary:
- Background `Brush.Surface`, Foreground `Brush.Text`, Border `Brush.Border`
- Hover background `Brush.SecondaryHover`, hover border `Brush.BorderStrong`
- Pressed background `Brush.SecondaryPressed`, pressed border `Brush.BorderStrong`
Focus:
- Use focus ring `Brush.FocusRing` (not only border color)

### TabItem
- Default: Foreground `Brush.TextMuted`, Background `Brush.Surface2` (or transparent on surface)
- Hover: Foreground `Brush.Text`, Background `Brush.Surface2`
- Selected: Foreground `Brush.Text`, Background `Brush.Surface`, Border `Brush.BorderStrong`, optional indicator `Brush.Primary`
- Disabled: Foreground `Brush.DisabledText`

### DataGrid
Base:
- Background `Brush.Surface`, Foreground `Brush.Text`, GridLines/Border `Brush.Border`
Header:
- Background `Brush.Surface2`, Foreground `Brush.Text`, Border `Brush.Border`
Rows:
- Default `Brush.Surface`, alternating `Brush.Surface2` (subtle)
- Hover `Brush.DataGridRowHover`, Selected `Brush.DataGridRowSelected`, Selected Foreground `Brush.Text`
CurrentCell:
- Indicate current cell focus using `Brush.DataGridCellCurrent` (outline or subtle fill) so keyboard navigation is visible in Light mode.

### ScrollBar (recommended to style explicitly)
- Track: `Brush.ScrollbarTrack`
- Thumb: `Brush.ScrollbarThumb`
- Thumb hover: `Brush.ScrollbarThumbHover`
- Thumb pressed: `Brush.ScrollbarThumbPressed`

### ContextMenu / ToolTip (treat as in-scope)
ContextMenu:
- Background `Brush.MenuBg`, Border `Brush.PopupBorder`, Item hover `Brush.MenuHover`, Text `Brush.Text`
ToolTip:
- Use a **light tooltip**: Background `Brush.TooltipBg`, Text `Brush.TooltipText`, Border `Brush.PopupBorder`.

### Popup Surface Defaults (ComboBox / ContextMenu / ToolTip)
To keep popup surfaces consistent (AC8), apply these geometry defaults:
| Property | Value | Notes |
|---|---:|---|
| CornerRadius | 6 | Apply to popup border container |
| BorderThickness | 1 | Uses `Brush.PopupBorder` |
| Padding | 6–8 | Menu/tooltip inner padding |
| Shadow/Elevation | Off (default) | Enable only if the app already uses shadows consistently |

## 🗂️ ResourceDictionary Structure (Recommended)
Create these files under `SportClub.UI/Themes/`:
- `Colors.Light.xaml` (all `Brush.*` for light)
- `Controls.xaml` (global styles/templates consuming `Brush.*` via DynamicResource)

Merge order in `App.xaml`:
1) `Themes/Colors.Light.xaml`
2) `Themes/Controls.xaml`

### Theme entry-point (recommended for future Dark re-introduction)
To keep `App.xaml` stable if Dark mode is added later:
- Create `Themes/Theme.Light.xaml` that merges:
  - `Colors.Light.xaml`
  - `Controls.xaml`
- In the future, add `Themes/Theme.Dark.xaml` similarly.
- `App.xaml` should merge only **one** “theme entry” dictionary (e.g., `Theme.Light.xaml`) to avoid churn and reduce risk of resource ordering bugs (AC6).

## 🧨 WPF-Specific Rules (Prevent Theme “Half-Apply”)
- Put theme dictionaries in `Application.Resources` (App-wide), avoid scattering theme brushes in `Window.Resources`.
- Ensure merge order is stable: **Colors first**, **Controls second**.
- For any brush that is theme-dependent, use **`DynamicResource`** in:
  - `Style` setters
  - `ControlTemplate` triggers
  - `DataTemplate` visual properties
- Avoid mixing `StaticResource` for theme-bound brushes in templates; it can lock old values and cause “some areas still dark” symptoms.

### Focus indicator guideline (to satisfy AC7)
WPF focus visuals should be implemented consistently via one of these approaches (choose one in implementation):
- **FocusVisualStyle approach**: define a single `FocusVisualStyle` and apply it broadly so keyboard focus gets a consistent ring without rewriting every template.
- **Template layer approach**: in control templates, add a dedicated visual layer for focus (not clipped), triggered by `IsKeyboardFocusWithin` and using `Brush.FocusRing` with a clearly visible thickness (2px baseline, adjust if needed after visual QA).

## 🔧 Migration Plan (Implementation-Ready)
1. Extract existing brush tokens from `App.xaml` into `Themes/Colors.Light.xaml` and update to Light values.
2. Move/normalize control styles from `App.xaml` into `Themes/Controls.xaml`.
3. Update all control templates/setters to use `{DynamicResource Brush.*}` for theme-bound brushes.
4. Refactor high-impact XAML files to remove hardcoded hex and use tokens:
   - `SportClub.UI/MainWindow.xaml`
   - `SportClub.UI/LoginWindow.xaml`
5. Refactor remaining views, prioritizing those with heavy hardcoding:
   - `SportClub.UI/Views/MemberView.xaml`
   - `SportClub.UI/Views/PtView.xaml`
   - `SportClub.UI/Views/PackageView.xaml`
   - `SportClub.UI/Views/ScheduleView.xaml`
   - `SportClub.UI/Views/PaymentHistoryView.xaml`
   - `SportClub.UI/Views/ReportView.xaml`
   - `SportClub.UI/Views/DashboardView.xaml`
   - `SportClub.UI/Views/Admin/AdminHomeView.xaml`
   - `SportClub.UI/Views/Receptionist/ReceptionistHomeView.xaml`
6. Search for remaining hex literals in XAML (e.g., `#` patterns) and replace with tokens; document any asset exceptions.
7. Visual QA pass: verify states (hover/pressed/disabled/focus/validation), DataGrid, tabs, combobox dropdown readability, and icon visibility.

## 🧪 Verification Checklist (Concrete Evidence)
- **No-hex check**:
  - Pattern: `#(?:[0-9A-Fa-f]{6}|[0-9A-Fa-f]{8})\\b`
  - Scope: `SportClub.UI/**/*.xaml`
  - Allowed matches: **palette-only** (`SportClub.UI/Themes/Colors.*.xaml`).
  - Note: `Themes/Theme.*.xaml` (theme entry points) should remain hex-free; they should only merge dictionaries.
  - Expected: **0 matches** in all other XAML files, including `Controls.xaml` and any templates/triggers.
- **Scope checklist**: each item in “Scope Inventory” must be opened and visually verified for Light mode.
- **Control states**: for each core control, verify hover/pressed/disabled/focus/validation states are visible and consistent.
- **Keyboard navigation**: Tab through inputs and controls; focus ring must be obvious (AC7).
- **Popup surfaces**: open ComboBox dropdowns; ensure background/text/hover/selected are readable (AC8).
- **Runtime resource error check (AC6)**: run the app and confirm there is no `XamlParseException` and no missing `StaticResource`/`DynamicResource` key errors during normal navigation flows.

## 📄 Hex Literal Exceptions Policy (Strict)
To make AC9 measurable, define allowed exceptions:
- Allowed locations for hex literals:
  - Theme dictionaries only (e.g., `SportClub.UI/Themes/Colors.Light.xaml`), where hex values define the canonical palette.
  - Image assets (PNG/JPG/etc.) where color is inherent to the bitmap.
- Disallowed locations:
  - Any UI chrome properties in windows/views/templates under `SportClub.UI/**/*.xaml` outside theme dictionaries (Background/Foreground/BorderBrush/Fill/Stroke, triggers, templates).
- If an exception is truly necessary (rare), it must be:
  - Listed explicitly (file + line + reason) in a short “Exception list” section within this design or in the implementation checklist.

## 🧾 Exception List (File / Line / Reason)
Use this table during implementation to document any approved exceptions.

| File | Line(s) | Reason | Approved By |
|---|---:|---|---|
| (none) |  |  |  |

## ♿ Windows High Contrast / Accessibility Mode (Decision)
- Decision: This Light mode spec does **not** guarantee full compatibility with Windows High Contrast themes (not explicitly requested).
- Guardrail: Avoid overriding system resources that are critical for accessibility when possible; if High Contrast support becomes a requirement, re-plan and introduce a separate theme strategy that respects `SystemColors` and high-contrast defaults.

## ✅ Out of Scope (unless explicitly requested)
- Adding a runtime Light/Dark toggle UI
- Redesigning layout/typography
- Changing business logic

