# Validation

The multilingual baseline contains **2,406 automated checks**. The release source preserves that application behavior and adds explicit architecture targets plus English installer prompts.

| Target | Build | Execution | Installer payload |
| --- | --- | --- | --- |
| x64 | Passed | 2,406 checks passed on x64 Windows | Exact application bytes |
| x86 | Passed | 2,406 checks passed as a 32-bit process on x64 Windows | Exact application bytes |
| ARM64 | Passed | Not run on ARM64 hardware | Exact application bytes; ARM64 PE/CLR metadata verified |

Coverage includes all 16 languages, normalized Unicode, correct/incorrect words, IME composition guards, inline preview bounds, and composition cancellation when restarting, switching languages, or finishing. Queued/late IME-end callbacks cannot commit into a new test or interrupt a newer composition.

Timed limits, finite word targets, WPM, zero-duration safety, beginner content, seven-level selection, theme state preservation, keyboard data, right-to-left shaping bounds, focus/fullscreen state, preferences, mistake review, run charts, recent local history, resource icons, and owned-resource disposal are included.

The three-row flow is checked in timed and word modes for every language: positions remain stable through the first two rows, then the upper row leaves and a new bottom row appears. Finite tests preserve genuine completed-word context without inventing extra scored targets.

Installer tests call installation code only in an isolated test directory. They verify payload equality, repeat installation, and shortcut target/icon. They do not install into the user's real application directory.

## Limits

- ARM64 is cross-compiled, not hardware-executed.
- x86 was tested on an x64 Windows host, not on a separate 32-bit Windows installation.
- IME messages and preedit are simulated; real physical keyboard/IME candidate-window testing is not complete.
- Screenshots are controlled hidden-control renders, not desktop capture.
- Real multi-monitor DPI transitions and taskbar/tray appearance were not visually exercised.
- Translations have not received independent native-speaker review.

`verify.ps1` independently reads PE/CLR headers and compares the installer's embedded application with the portable application for all three targets. Build scripts do not change execution-policy settings, install keyboard packs, or launch the desktop app during verification.

## Hosted CI

The GitHub-hosted job builds all targets and performs PE/CLR and payload checks. It does not claim desktop execution coverage. The full suite includes large-window and 150% layout simulations, installed script fonts, native hidden windows, and Windows shortcut integration. A first hosted run hit the runner's maximum-window limit during a 150% layout case; that is recorded separately from the successful local x64/x86 execution results above. Run `build.ps1 -RunTests` on a Windows desktop with adequate display space and language fonts for the full suite.
