# Changelog

## 0.1.0-preview
- C# Windows Forms GUI and portable .NET Framework 4.8 EXE.
- Select DOCX using Windows file dialog, show nonblocking progress and results.
- Resize PNG/JPG/JPEG to at most 640 pixels wide with JPEG quality 60.
- Retain original pictures where conversion is not smaller.
- Preserve original document and earlier results; handle ZIP part name collisions and update relationships/content types.
- Reject signed packages, skip certain oversized and oriented images.
- Include manifest (asInvoker), project icon, metadata, Windows CI smoke tests and unsigned artifact checksums.
- Prepared for future SignPath integration; no signing or automated public release yet.
