# Changelog

## 0.1.1-preview
- Migrate from .NET Framework 4.8 to .NET 10 Windows Forms.
- Configure self-contained single-file builds for win-x64 and win-x86; embed native libraries; do not trim WinForms.
- Keep GUI and compression algorithm unchanged; add noninteractive command for testing the exact published executable.
- Test isolated EXE, input hash, output structure and image dimensions.
- Publish test artifacts only after successful build and tests for each architecture.
- Windows 10/11 manual verification pending; signing still inactive.

## 0.1.0-preview
- C# Windows Forms GUI and portable .NET Framework 4.8 EXE.
- Select DOCX using Windows file dialog, show nonblocking progress and results.
- Resize PNG/JPG/JPEG to at most 640 pixels wide with JPEG quality 60.
- Retain original pictures where conversion is not smaller.
- Preserve original document and earlier results; handle ZIP part name collisions and update relationships/content types.
- Reject signed packages, skip certain oversized and oriented images.
- Include manifest (asInvoker), project icon, metadata, Windows CI smoke tests and unsigned artifact checksums.
- Prepared for future SignPath integration; no signing or automated public release yet.
