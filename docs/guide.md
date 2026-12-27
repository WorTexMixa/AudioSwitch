# AudioSwitch for Windows

## Download

Choose one source from the [AudioSwitch repository](https://github.com/WorTexMixa/AudioSwitch).

- **Published builds** · Open [Releases](https://github.com/WorTexMixa/AudioSwitch/releases). When a release is available, expand **Assets** and download the ZIP ending in `-win-x64.zip`. The automatic **Source code** archives contain project files.
- **Development builds** · Sign in to GitHub and open [Windows build](https://github.com/WorTexMixa/AudioSwitch/actions/workflows/build.yml). Choose a successful **main** run and download **AudioSwitch-win-x64** under **Artifacts**. These builds expire after 14 days.

Builds are unsigned. Windows may display a warning. Check the source and file name. If a checksum is provided, run `Get-FileHash .\AudioSwitch-0.1.0-preview.1-win-x64.zip -Algorithm SHA256` in the download folder, substituting the actual file name. Compare the result with the release checksum. Stop if it differs.

## Install and demonstrate

1. Extract the ZIP. For regular use, keep the files in a dedicated folder such as `%LOCALAPPDATA%\Programs\AudioSwitch`. You can paste that path into Explorer after creating the folder. No separate .NET installation is required.
2. Connect two playback devices and lower the volume. Remember the original Windows output. Double-click `AudioSwitch.exe`. Look in the tray overflow if the icon is hidden.
3. Choose the two outputs. Leave **Start with Windows** and communications switching off for a demo. Select **Save changes**.
4. Play a local clip. Press **Ctrl + Alt + 1**, then **Ctrl + Alt + 2**. Use **Ctrl + Alt + 3** to switch back and forth. These defaults use the top row. If another application owns a combination, change it in **Settings…**.
5. Restore the original output before leaving. Choose **Exit** from the tray menu. Windows keeps the last output after AudioSwitch closes.

All copies share one settings file per Windows account. Share the ZIP alone. Each PC needs its own device assignments.

## Update or move

Exit the tray app and replace the executable at the same path to retain settings. To change folders, first turn off **Start with Windows** in the old copy, save and exit. Launch the new copy and enable startup there if desired. A startup entry points to one specific executable.

## Remove AudioSwitch

1. Restore any desired Windows playback and communications defaults. From the tray open **Settings…**, switch **Start with Windows** off and select **Save changes**. Choose **Exit**.
2. Remove the extracted AudioSwitch files and any downloaded ZIPs you no longer need. Keep unrelated files and development projects.
3. To forget assignments, open `%LOCALAPPDATA%\AudioSwitch` in Explorer and remove `settings.json` and any AudioSwitch backups or temporary files named `settings.json.*.bak` or `settings.json.*.tmp`. Remove the folder only if empty. This resets every copy for this Windows account.
4. If present, the default .NET extraction cache for this app is `%TEMP%\.net\AudioSwitch`. Only remove that app-specific subfolder after exiting. Other apps may share the parent folder.

If the EXE was removed while startup was enabled, use a trusted copy to turn startup off and save. The app manages the **AudioSwitch** value in `HKEY_CURRENT_USER\Software\Microsoft\Windows\CurrentVersion\Run`. Its data points to the quoted executable path followed by `--tray`. Leave the Run key and unrelated entries alone. There is no installer, service or driver to uninstall.

## Limitations

- Tested on Windows 11 x64. Windows 10 is unverified. The app uses the undocumented Windows interface `IPolicyConfig`, which may change after an update.
- Apps pinned to a specific device can ignore Windows defaults. Select the system default in the app. Communications switching affects playback only.
- A switch can partially succeed. Check Windows Sound or run `.\AudioSwitch.exe --list` to see all roles. Reassign any device that returns with a different ID.
- If Windows blocks startup or notifications, check the corresponding Windows settings. AudioSwitch does not override system policy.
