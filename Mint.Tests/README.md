# Mint regression checks

`Mint.Tests` is a dependency-light Windows regression harness targeting .NET Framework 4.8. It deliberately avoids a third-party test framework so the checks can run on a clean Windows development machine after the solution's existing NuGet dependencies have been restored.

## Run

1. Open `Mint.sln` in Visual Studio on Windows with the .NET Framework 4.8 developer pack installed.
2. Restore the solution's NuGet packages and build the solution in Debug or Release.
3. Run `Mint.Tests\bin\Debug\Mint.Tests.exe` (or the matching Release path).

**Existing project packaging prerequisite:** the supplied `mint-master.zip` did not contain `Mint\Newtonsoft.Json.dll`, although `Mint.csproj` references that file as an embedded resource. Make sure your existing checkout contains it before building. This pre-existing setup was left unchanged because Phase 0 was explicitly skipped.

Exit code `0` means all automated checks passed. Exit code `1` means one or more checks failed. Exit code `2` means the harness was not run on Windows.

The automated checks cover PE32/PE32+ header validation, replacement and recovery through a temporary helper after the original executable process exits, replacement with an existing backup, recovery when the installed executable is missing, rejection of invalid or external update files before handing off the running process, preservation of unknown JSON fields, direct-path shortcut resolution, and unique same-directory staging paths. The helper waits for the original process identity to exit before touching its executable, preserves the `/startup` launch mode when restarting an application originally started by Windows, and replacement/recovery retain a temporary durable rollback copy while the native file-replacement operation is in progress.

## Windows manual checks still required

- In Mint Options, enable and disable **Start with Windows**. Verify the per-user `HKCU\Software\Microsoft\Windows\CurrentVersion\Run\Mint` value is created and removed, and that the registered command quotes the executable path and includes `/startup`.
- Create a Windows `.lnk` containing arguments. Add it to Mint and verify that the resolved target and shortcut arguments are stored. Repeat with a shortcut whose target has been moved or removed.
- Import several `.lnk` files together and verify that a missing target is counted as an invalid shortcut without terminating the remaining import.
- With no existing LocalAppData configuration, start Mint from a directory containing legacy `Apps.json` and/or `Mint.json`. Verify the files are copied to `%LOCALAPPDATA%\Mint` and the originals remain untouched.
- Test malformed JSON. Verify Mint preserves the original as a `.corrupt-*` file before writing defaults.
- Add an unknown JSON field to the root and an application/settings object, make an ordinary change in Mint, and verify those fields survive the subsequent save.
- With Mint running and a valid `.old` backup present, run `Mint.exe /restore-previous`. Verify a temporary helper waits for Mint to exit, the previous executable is restored, the replaced executable is retained as `.failed`, and Mint restarts.
- Test update replacement under the actual installation directory, including a permission-restricted directory and an existing `.old` file. Confirm the application exits before replacement, the helper restarts Mint, and failed replacement leaves the previous executable intact or preserves the documented rollback copy.

These manual checks require Windows, the Windows Script Host COM component, and the actual installed application. They are not represented as automated test results.

## Installed application discovery

The installed-app discovery regression test covers parsing Windows uninstall-registry `DisplayIcon` values, including quoted paths, spaces, commas and optional icon indexes. The discovery workflow itself is read-only and should also be checked on Windows with both 32-bit and 64-bit registry views available.

Manual Windows validation for the discovery dialog:

1. Open **Discover** from the Add application card and verify the dialog remains responsive while scanning.
2. Confirm Start Menu shortcuts from the current user and all users appear with their shortcut arguments preserved.
3. Confirm registered applications from both 32-bit and 64-bit uninstall/App Paths registry views are discovered when their executable target can be resolved.
4. Verify entries already in Mint are disabled and identified as **IN MINT**; name collisions and unresolved targets are identified separately.
5. Select multiple ready entries, assign an existing group, and add them. Verify one save adds all selected entries and preserves their parameters and group.
6. Select a **LOCATE** entry, browse to an executable or shortcut, and verify it becomes eligible only after a valid `.exe` target is resolved. Unresolved selections must be located or deselected before import.
7. Select applications, change the search filter, and verify selections remain selected and are still included in the add count.
8. Verify Cancel, Rescan and search do not change the Mint application list. Rescan should reset the current selection.
9. Confirm packaged applications under `WindowsApps` are not presented as conventional executable entries, and that the scanner never executes registry values, runs without elevation, and skips inaccessible locations without aborting the rest of discovery.
