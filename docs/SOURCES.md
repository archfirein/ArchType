# Asset and data sources

The Archfire logo is supplied project-owner artwork. The larger original is retained as `branding-source.png`; the small supplied image is retained as `branding-mini-source.png`. Generated PNG/ICO assets preserve the emblem's proportions and use transparent rounded outer corners. ICO sizes are 16, 20, 24, 32, 40, 48, 64, 128, and 256 pixels.

Keyboard character mappings were extracted read-only from local Windows keyboard tables. Only the resulting mapping data is included; Windows DLLs are not redistributed. DLL versions and checksums are recorded in `src/ArchType/Assets/keyboard-provenance.txt`. `tools/ExportLayouts.cs` is an optional data-maintenance helper, not part of the application runtime. The embedded data is platform-neutral and does not load x64 keyboard DLLs on ARM64 or x86.

Primary references:

- [Microsoft Windows keyboard layouts](https://learn.microsoft.com/en-us/globalization/windows-keyboard-layouts)
- [Default Windows input profiles](https://learn.microsoft.com/en-us/windows-hardware/manufacture/desktop/default-input-locales-for-windows-language-packs?view=windows-11)
- [Microsoft US keyboard-table example](https://github.com/microsoft/Windows-driver-samples/blob/main/input/layout/kbdus/kbdus.c)
- [Keyman MBSindhi keyboard documentation](https://help.keyman.com/keyboard/mbsindhi/1.0/mbsindhi)
- [Microsoft Simplified Chinese IME](https://support.microsoft.com/en-us/windows/hardware/input-devices/microsoft-simplified-chinese-ime)
- [Microsoft Japanese IME](https://support.microsoft.com/en-us/windows/hardware/input-devices/microsoft-japanese-ime)
- [Composition-window positioning](https://learn.microsoft.com/en-us/windows/win32/api/imm/nf-imm-immsetcompositionwindow)
- [Candidate-window positioning](https://learn.microsoft.com/en-us/windows/win32/api/imm/ns-imm-candidateform)
- [IME composition cancellation](https://learn.microsoft.com/en-us/windows/win32/api/imm/nf-imm-immnotifyime)
- [Typing.com keyboarding progression](https://www.typing.com/curriculum/keyboarding/)
- [TypingClub typing handbook](https://typingclub.typingclub.com/m/edclubdocs/media/pdf/typing-jungle-handbook.pdf)

The hand diagram and compact seven-level lessons are original implementation work; no lesson photography or third-party branding is copied. Word lists are small manually selected sets rather than an imported corpus.
