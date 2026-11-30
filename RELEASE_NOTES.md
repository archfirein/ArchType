# ArchType v1.0.0

Offline Windows typing practice, with separate **x64, ARM64, and x86** downloads.

## Highlights

- 16 practice/interface languages with named keyboard variants.
- Timed tests, word targets, and seven beginner levels with a hand/finger guide.
- Stable three-row reading flow; new words appear when entering the third row.
- Inline typing feedback without a duplicate input row.
- Five themes, focus mode, fullscreen, and window resizing.
- Local settings, run charts, history, and mistake review.
- Fixed stale IME composition after restart, language changes, and test completion.

## Downloads

Each architecture has a portable ZIP and an English per-user setup executable. Extract the portable ZIP and open `ArchType.exe`, or run the matching installer.

- **x64 / x86:** Windows 10/11 with .NET Framework 4.8 or later.
- **ARM64:** Windows 11 on ARM with .NET Framework 4.8.1.

SHA-256 checksums are provided in `SHA256SUMS.txt`.

## Verification

x64 and x86 each passed **2,406 checks**. All three targets passed PE/CLR architecture and exact installer-payload verification. ARM64 was cross-compiled and statically checked; it has not been executed on ARM64 hardware. Live physical IME and multi-monitor DPI testing are not complete. Builds are unsigned.
