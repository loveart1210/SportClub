## UX/UI Redesign Research (WPF Management App)

### Scope
WPF desktop admin-style app with modules: Dashboard, Member, PT, Packages, Schedule, Payment, Reports. Design goals: minimalism, consistency, simple navigation, touch-friendly targets, optimized forms.

---

## Recommended layout patterns

### App shell (consistent frame)
- Persistent left sidebar for primary modules (stable ordering).
- Single main content region; avoid deep nested navigation.
- Optional top bar for global search + user/profile + notifications.

### Page header (standardize across modules)
- Left: page title + optional subtitle (scope/date range).
- Right: 1 primary action + (optional) 1 secondary; overflow remaining actions.
- Breadcrumbs only when drilling into nested entities; omit current page by default.

### Filter bar (list-heavy pages)
- Place above table in consistent order: Search → Status → Date range → Advanced filters.
- Prefer immediate filtering for simple filters; apply/clear only for advanced sets.

### Table + toolbar
- Sticky header, row selection, minimized row actions (kebab menu) to reduce clutter.
- Toolbar row: search, filter chips/count, column chooser, export.

### Master–detail (efficiency)
- Split view: list on left, details panel on right for frequent CRUD workflows.
- Recommended for Member and Payment; Reports prefer full-width canvas.

---

## Touch targets + spacing (desktop touch-friendly)
- Baseline touch target: ~40×40px (important/frequent commands).
- Minimum spacing between targets: ≥ 5px to reduce mis-taps.
- Use a consistent spacing scale (8 / 12 / 16) to create visual rhythm and reduce noise.

---

## Forms UX (optimized for admin CRUD)

### Labels and structure
- Prefer top-aligned labels for complex forms (scan-friendly, minimal alignment issues).
- Keep consistent required indicators and helper text placement.

### Validation
- Inline validation per field + optional error summary at top after submit for long forms.
- In WPF, implement via `Validation.ErrorTemplate` and triggers on `Validation.HasError`.

### Keyboard flows
- Ensure tab order matches visual order; use `TabIndex` only when necessary.
- Provide access keys (Alt + keytips) for high-frequency commands (Search/Add/Save/Export).

---

## Navigation conventions
- Sidebar: stable structure, strong active state (indicator + background).
- Breadcrumbs: secondary; for drill-down only; omit current item by default.
- Search: global search if users “jump” often; local search in tables for each module.
- Consider “pane focus cycle” (F6-like) for complex shells (sidebar/main/details).

---

## WPF implementation notes (design-to-code)
- Use a shared `FocusVisualStyle` and/or `IsKeyboardFocusWithin` triggers for consistent focus rings.
- Centralize spacing/sizing constants as resources to enforce consistency and touch targets.
- Avoid “clickable visuals” without real controls; wrap in `Button`/`ToggleButton` for keyboard + automation.

---

## Sources (accessed 2026-03-17)
1. Touch targets: `https://learn.microsoft.com/en-us/windows/apps/design/input/guidelines-for-targeting`
2. Spacing: `https://learn.microsoft.com/en-us/windows/apps/design/style/spacing`
3. Touch (Win32): `https://learn.microsoft.com/en-us/windows/win32/uxguide/inter-touch`
4. Keyboard accessibility: `https://learn.microsoft.com/en-us/windows/apps/design/accessibility/keyboard-accessibility`
5. Access keys: `https://learn.microsoft.com/en-us/windows/apps/design/input/access-keys`
6. FocusVisualStyle (WPF): `https://learn.microsoft.com/en-us/dotnet/desktop/wpf/advanced/styling-for-focus-in-controls-and-focusvisualstyle`
7. WPF binding validation: `https://learn.microsoft.com/en-us/dotnet/desktop/wpf/data/how-to-implement-binding-validation?view=netframeworkdesktop-4.8`
8. Validation reference: `https://learn.microsoft.com/en-us/dotnet/api/system.windows.controls.validation?view=windowsdesktop-9.0`
9. Breadcrumbs (Atlas): `https://design.learn.microsoft.com/components/breadcrumbs.html`

