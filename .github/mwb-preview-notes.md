**Unofficial test build from a fork. It is not made or supported by Microsoft.**

PowerToys main at d67877525, plus one change: the mouse button fix from the upstream pull request `microsoft/PowerToys#53046`, written by `P2-718na`. It is here to try that fix on real PCs. The keyboard layout fix is **not** included.

The comparison with this fork's own fix is in https://github.com/andersoal/microsoft-PowerToys/issues/3

## Install

1. Install the same file on **both** PCs, so that you can test in both directions.
   - `PowerToysUserSetup`: for the current user. Use this if PowerToys is installed in `%LOCALAPPDATA%\PowerToys`.
   - `PowerToysSetup`: for all users. Use this if PowerToys is installed in `C:\Program Files\PowerToys`.
2. The installer is not signed, so Windows may show a warning. Compare the file with `SHA256SUMS.txt` first.
3. It replaces PowerToys 0.103 or older, including preview 0.103.9001, and keeps the settings.

Command Palette and some right-click menu entries need signed packages and may not work in this build.

The interface is in English only, because the translations are not in the public repository.

## Go back

To return to preview 0.103.9001 or to an official 0.103 version, uninstall PowerToys first. A later official version, such as 0.104, replaces this build.
