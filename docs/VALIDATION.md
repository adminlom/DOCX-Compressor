# Validation — 0.1.1-preview

## Status
The source snapshot and static project configuration have been updated in a Linux preparation environment. No .NET SDK or Windows execution environment was available there. Actual Windows compilation, single-file publishing, tests, GUI launch, Word rendering and signature/SmartScreen behavior are pending GitHub Actions and manual checks. The cause of the 0.1.0-preview error on the Windows 10 PC is unknown because the PC is unavailable for diagnosis.

## Automated Windows CI
For each win-x64 and win-x86:
- Restore and publish a self-contained single EXE on Windows Server 2022.
- Fail if publish contains any additional file or directory.
- Run the original synthetic DOCX tests: compression, XML preservation, transparency, filename collisions, package relationships, signatures, invalid files, output names and original SHA-256.
- Copy only the published EXE to an isolated directory and launch it using an absolute path with DOTNET_ROOT overrides set to a nonexistent directory and separate bundle extraction cache.
- Verify actual EXE processes a synthetic DOCX, preserves original SHA-256 and document XML, produces smaller output with expected image dimensions, and rejects invalid input.
- Only successful jobs upload their EXE and checksum.

The Windows Server runner has installed SDKs. These checks test packaging and actual EXE processing but do not prove behavior on every Windows 10/11 edition or fully clean machine.

## Manual checks before public release
- [ ] Verify artifact SHA-256; use a standard user without elevated privileges.
- [ ] Windows 11: launch by double-click, cancel file picker, then compress real DOCX copies; no original modification.
- [ ] Windows 10: record edition/architecture/build; test appropriate EXE without installing .NET or changing system settings. If the original PC is unavailable, use an equivalent clean VM or another compatible PC.
- [ ] Test on clean compatible Windows with no modern .NET Desktop Runtime installed.
- [ ] Open result in Word without repair prompts; compare text, tables, headers, footers, images and layout.
- [ ] Check repeated runs, invalid DOCX, no-image DOCX, read-only location and error messages.
- [ ] Verify no network traffic from the compressor, no security policy changes, normal temporary-cache access.
- [ ] Check unsigned signature state and potential SmartScreen warnings; do not bypass enterprise policy.
- [ ] Record actual test conditions and results; only then consider a stable release.

## Local static checks completed
- PASS: project XML, application manifest, workflow/dependabot YAML and global.json parse.
- PASS: required self-contained publishing properties.
- PASS: progress window and compression engine body byte-equivalent as normalized text to previous source.
- PASS: two CI architecture entries and published EXE test present.
- NOT RUN: compilation, publishing and Windows tests (SDK/Windows unavailable).
