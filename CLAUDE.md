# WinDebloat

## Build and test
- `build.bat`: runs all tests, then publishes `publish\WinDebloat.exe` (Release, single file, needs .NET 10 Desktop Runtime). Stops if WinDebloat is running.
- CI (`.github/workflows/build-and-release.yml`): on push to `main`, runs tests, builds, and creates release `v<Version>` if it does not exist. The version is `<Version>` in `src\WinDebloat\WinDebloat.csproj`: raise it to get a new release. Release notes = last commit message, with a note that it is not a prepared description.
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

## Localisation
- Languages: English (default and fallback), Ukrainian, Polish, Lithuanian.
- Language list: top right, globe icon, each language written in its own language. The choice is saved in `C:\ProgramData\WinDebloat\language.txt`. Without a choice, the Windows display language is used, or English.
- A new language rebuilds the window (texts are read once, when the window is built). The list is disabled while a tweak is changing or a check runs.
- Texts: `src/WinDebloat/Localization/UiTexts*.resx` (window, log, dialogs) and `src/WinDebloat.Core/Localization/TweakTexts*.resx` (tweak names and descriptions, key `<tweak id>.Name` / `.Description`). XAML uses `{l:Text Key}`, code uses `Texts.Ui.Get/Format` or `LocalizedTexts.Tweaks`.
- A new text needs all 4 languages: `TranslationTests` fails on a missing key or different `{0}` placeholders.
- Stay in English on purpose: "What it changes" details, error messages from Windows tools, app (package) names, the restore point name.
- Tests run in English (`EnglishTextsByDefault` module initializer), so they don't depend on the PC language.
- Translations were written by Claude, not checked by native speakers.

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
