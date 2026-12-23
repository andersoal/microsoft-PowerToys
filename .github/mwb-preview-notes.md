**Unofficial test build from a fork. It is not made or supported by Microsoft.**

PowerToys main at d67877525, plus two Mouse Without Borders fixes:

- Swapped mouse buttons on the controlled PC: https://github.com/andersoal/microsoft-PowerToys/issues/3
- Wrong characters when the PCs use different keyboard layouts: https://github.com/andersoal/microsoft-PowerToys/issues/4

## Install

1. Install the same file on **both** PCs. The keyboard fix needs this version on each side.
   - `PowerToysUserSetup`: for the current user. Use this if PowerToys is installed in `%LOCALAPPDATA%\PowerToys`.
   - `PowerToysSetup`: for all users. Use this if PowerToys is installed in `C:\Program Files\PowerToys`.
2. The installer is not signed, so Windows may show a warning. Compare the file with `SHA256SUMS.txt` first.
3. It replaces PowerToys 0.103 or older and keeps the settings.

Command Palette and some right-click menu entries need signed packages and may not work in this build.

The interface is in English only, because the translations are not in the public repository.

## Go back to the official version

Uninstall PowerToys, then install the official release. A later official version, such as 0.104, also replaces this build.
