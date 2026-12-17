# WinDebloat

## Build and test
- `build.bat`: runs all tests, then publishes `publish\WinDebloat.exe` (Release, single file, needs .NET 10 Desktop Runtime). Stops if WinDebloat is running.
- The app needs admin rights (`requireAdministrator` in app.manifest).
- The test project references the WPF app: needs `UseWPF`, `RuntimeIdentifier win-x64` and a `System.IO` using.
- UI checks: UI Automation `Toggle` on a CheckBox does not run its Command. Use a real mouse click.

## UI decisions
- Tweaks tab: two columns. Left: list, each row = state dot + button + name, fixed height. Right: details of the selected row.
- Each click applies or rolls back one tweak at once. No batch "Apply selected".
- Button texts: Apply / Applying... / Rollback / Rolling back... Apps: Remove / Removing... / Not installed (not clickable).
  - Rejected: Enable/Disable (double negative with "Disable telemetry"), Restore (sounds like fixing damage), Unapply (not a common word).
- State shown by color only, no status column: green = applied, grey = default / rolled back / not installed, orange = partly applied, red = error.
- Clicks run one at a time (SemaphoreSlim): the state store and the Store app list are not thread safe.
- Restore point: once per session, before the first apply.
- Auto start: checkbox. After a change it shows the real task state, so a failed change unchecks it.
- Style: WPF Fluent theme (`ThemeMode="Light"`), font size 14. Own styles must use `BasedOn` the theme style.

## Removed features
- Snapshots (before/after measurements): not needed.
- Server blocking: dropped.
  - Hosts file → Defender detects `SettingsModifier:Win32/PossibleHostsFileHijack`.
  - Firewall by IP → telemetry hosts resolve to many rotating Azure addresses.
  - WindowsSpyBlocker list (2022) blocks Windows Update CDN, push notifications and Defender cloud.

## Windows facts (tested on Windows 11 Pro build 26300)
- Task "Microsoft Compatibility Appraiser" is now "Microsoft Compatibility Appraiser Exp". "ProgramDataUpdater" is gone. Keep old names: missing tasks show as "not present".
- `EnableActivityFeed = 0` does not break Win+V clipboard history (sync between devices not tested).
- Defender applies the `SubmitSamplesConsent = 2` policy even with Tamper Protection on.
- Windows creates at most one restore point per 24 hours and skips the rest with a warning.
- Service rollback restores the start type but does not start the service again.

## Known risks
- HKCU tweaks go to the account that runs the app as admin. With a different admin account, the user's own settings don't change.

## Ideas not done yet
- Short log text when Windows skips the restore point.
- Better contrast for the selected row (green text on blue).
- Dark mode (`ThemeMode="System"`): fixed colors need dark versions first.
