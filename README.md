# ArchType

**Offline Windows typing practice with 16 languages, beginner lessons, and WPM tracking.**

ArchType is a standalone Windows desktop app built with C# and Windows Forms. Practice without a browser, account, or internet connection.

![ArchType typing practice](docs/images/typing.png)

## Download

Get the packages from [GitHub Releases](https://github.com/archfirein/ArchType/releases/latest).

| Architecture | Portable app | Installer | Requirements |
| --- | --- | --- | --- |
| x64 | [Download ZIP](https://github.com/archfirein/ArchType/releases/download/v1.0.0/ArchType-v1.0.0-win-x64.zip) | [Download setup](https://github.com/archfirein/ArchType/releases/download/v1.0.0/ArchType-Setup-x64.exe) | Windows 10/11, .NET Framework 4.8 or later |
| ARM64 | [Download ZIP](https://github.com/archfirein/ArchType/releases/download/v1.0.0/ArchType-v1.0.0-win-arm64.zip) | [Download setup](https://github.com/archfirein/ArchType/releases/download/v1.0.0/ArchType-Setup-arm64.exe) | Windows 11 on ARM, .NET Framework 4.8.1 |
| x86 | [Download ZIP](https://github.com/archfirein/ArchType/releases/download/v1.0.0/ArchType-v1.0.0-win-x86.zip) | [Download setup](https://github.com/archfirein/ArchType/releases/download/v1.0.0/ArchType-Setup-x86.exe) | Windows 10/11 with the 32-bit .NET Framework 4.8 runtime or later |

Choose x64 for most Intel/AMD PCs, ARM64 for Windows on ARM, or x86 when you need the 32-bit build. ARM64 is a distinct ARM64 PE/CLR target, not a renamed x64 executable.

For portable use, extract the ZIP and open `ArchType.exe`. Setup installs for the current user and adds a Start menu shortcut. It asks before installing. It does not register automatic startup, an updater, or an uninstaller. Builds are not code-signed.

Runtime information: [Microsoft .NET Framework installation guide](https://learn.microsoft.com/en-us/dotnet/framework/install/) and [Windows on ARM support](https://learn.microsoft.com/en-us/lifecycle/faq/dotnet-framework).

## Features

- **Timed practice:** 15, 30, 60, or 120 seconds.
- **Word targets:** 10, 25, 50, or 100 words.
- **Seven beginner levels:** progressive local letters, syllables, and words, with an original hand/finger guide and on-screen keyboard.
- **Three-row reading flow:** the first two rows stay in place. Entering the third row scrolls one row and reveals new words below. Typed input appears in the exercise itself, without a duplicate input row.
- **Live feedback:** correct/incorrect characters, net WPM, word accuracy, and a current-key guide.
- **Optional numbers and punctuation** in normal modes; beginner content stays letter-based.
- **Five themes:** gray, black, blue, white, and yellow. Theme changes preserve the active test.
- **Focus mode, fullscreen, and resizable windows.**
- **Local preferences, run charts, recent history, and mistake review.** No account or online service is used.

## Languages

English, Chinese (Simplified), Hindi, Spanish, French, Arabic, Bengali, Portuguese, Russian, Urdu, Indonesian, German, Japanese, Punjabi, Sindhi, and Turkish.

Choosing a language changes both the practice content and the interface. Turkish is the initial default. Each language has a named keyboard variant; see [language and keyboard notes](docs/LANGUAGES.md).

Arabic, Urdu, and Sindhi use right-to-left text. Complex scripts use native Windows text shaping. IME composition is previewed near the active word and is not scored until committed and followed by a separate Space.

## Controls

| Action | Control |
| --- | --- |
| Start a test | Type the first character |
| Complete a word | Space |
| Correct an error | Backspace |
| Focus mode | F8 or the title-bar button |
| Fullscreen | F11 or the square title-bar button |
| Return | Esc exits focus mode first, then fullscreen; active IME composition keeps its own Esc behavior |
| Resize | Drag a window edge or corner |
| Restore from the tray | Left-click the ArchType tray icon |

Select your matching Windows keyboard/IME yourself. ArchType does not install input packages or change system input settings. In Chinese/Japanese beginner levels 1–6, use alphanumeric input for positioning and phonetic drills; level 7 uses native words and the IME.

## Scoring

Net WPM uses the normalized .NET `StringInfo` text-element count of correctly completed words, plus one space per correct word:

`net WPM = correct text units × 12 / elapsed seconds`

Timed tests use the chosen duration for the final result. Word-target tests use actual elapsed time. Word accuracy is `correct completed words / completed words × 100`. Wrong words contribute no WPM. Beginner errors must be corrected before advancing; this is word accuracy, not a separate keystroke-accuracy measurement.

## Build and verify

Build on Windows with PowerShell and an installed .NET Framework runtime. No .NET SDK is required. The script downloads pinned Microsoft Roslyn and reference-assembly packages from NuGet and checks their SHA-256 hashes against `dependencies.lock.json`.

```powershell
.\build.ps1 -Architecture all -RunTests
.\verify.ps1
```

If local PowerShell policy prevents executing a script file, run its contents directly without changing machine or user policy:

```powershell
& ([scriptblock]::Create((Get-Content .\build.ps1 -Raw))) -Architecture all -RunTests
& ([scriptblock]::Create((Get-Content .\verify.ps1 -Raw)))
```

Outputs are written to `artifacts/x64`, `artifacts/x86`, and `artifacts/arm64`. Tests run only where the host supports that target. ARM64 builds on an x64 host are verified statically and require a Windows ARM64 machine for execution testing.

The hosted GitHub workflow builds and statically verifies all targets. Full desktop tests are run separately on a suitable Windows desktop; hosted CI success is not a claim of ARM64 or physical IME execution coverage.

## Validation

- **x64:** all 2,406 checks passed on the build machine.
- **x86:** all 2,406 checks passed in the 32-bit process on the x64 build machine.
- **ARM64:** cross-compiled; PE machine/CLR flags and exact installer payload verified. Not run on ARM64 hardware.
- **16 languages:** Unicode normalization, correct/wrong scoring, three-row flow, and IME state lifecycle checks passed. See [validation details](docs/VALIDATION.md) and [the language matrix](docs/LANGUAGE-AUDIT.csv).

Previews are controlled renders of hidden WinForms controls. Live physical keyboard/IME candidate-window testing, native ARM64 execution, and real multi-monitor DPI transitions have not been completed. Translations have not received a separate native-speaker editorial review.

## Project layout

- `src/ArchType`: application source and embedded assets.
- `src/Installer`: per-user installer with English prompts.
- `tests`: STA tests and controlled rendering.
- `tools`: optional branding and read-only Windows keyboard-data export helpers.
- `docs`: keyboard sources, validation notes, and screenshots.

The Archfire artwork is the project owner's existing branding. See [asset and data sources](docs/SOURCES.md).
