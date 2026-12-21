# DOCX Compressor

Free, portable Windows application for reducing the file size of Word documents by compressing their embedded pictures. [Українською](docs/README.uk.md)

**Status:** 0.1.1-preview — source prepared for self-contained Windows x64/x86 test builds; unsigned. Compilation and real Windows 10/11 compatibility must be verified.

## Use

1. Close the document in Word.
2. Download the artifact matching your Windows architecture (win-x64 for 64-bit Intel/AMD; win-x86 for 32-bit). Extract it and launch `DocxCompressor.exe` and choose a `.docx` file.
3. Wait for the progress window and results.
4. Open the new document next to the original: `example_ultra.docx`.

An existing output is never overwritten: the program chooses `example_ultra_1.docx`, and so on. The original is read-only to the program. No Microsoft Word installation, network access or administrator privileges are required for compression on a compatible Windows system. The EXE embeds the .NET 10 runtime and does not require a separately installed .NET Framework or .NET Desktop Runtime. Native bundle files are extracted into the current user’s temporary cache; no installer is needed.

## Compression profile

- PNG/JPG/JPEG under `word/media/`.
- Limit **width** to 640 pixels without upscaling; preserve aspect ratio.
- JPEG quality 60, high-quality bicubic interpolation, white background for transparency.
- Keep replacement image only if smaller in bytes; keep other pictures unchanged.
- Update package relationships and MIME declarations for renamed pictures; avoid collisions.
- Leave main document XML and other non-metadata content untouched.
- Digitally signed packages are rejected. Encrypted/password-protected documents are unsupported.
- Images above 50 MiB (uncompressed ZIP entry), 60 million pixels, non-default EXIF orientation or images that cannot be decoded may remain unchanged and are counted as skipped. Limits reduce common resource risks; they do not provide a complete defense against hostile files.

JPEG introduces irreversible visual quality loss; transparent pictures become opaque. Graphics with text or fine lines may look worse. Always check the new file in Word. ZIP overhead means the whole document may sometimes fail to shrink.

## Build and tests

The C# Windows Forms project targets .NET 10 (LTS), without third-party runtime packages. The SDK and runtime are required only for building; the distributed EXE is self-contained. Windows 11 and Windows 10 are target test systems, not a promise that every old edition or build is supported. Microsoft's current .NET support for Windows 10 is limited to eligible LTSC/Enterprise editions; see [Microsoft OS requirements](https://learn.microsoft.com/dotnet/core/install/windows). Native ARM64 and Windows 7/8.1 are not included in this preview.

On GitHub, open **Actions → Build and test Windows EXE**. The workflow publishes each architecture, checks the publish folder has exactly one EXE, runs the original compression tests and launches a copy of the resulting EXE in an isolated folder to test actual DOCX processing. It then uploads an unsigned EXE and SHA-256 only for successful jobs. No automatic public Release is created.

For development on Windows with the .NET 10 SDK:

```powershell
dotnet publish src/DocxCompressor.csproj -c Release -r win-x64 --self-contained true -o publish
dotnet run --project tests/SmokeTests.csproj -c Release -- --published (Resolve-Path publish/DocxCompressor.exe).Path
```

Use win-x86 and a separate publish folder for the 32-bit build. The program is in `publish/DocxCompressor.exe`. The tests are not distributed. See [validation checklist](docs/VALIDATION.md).

A noninteractive test entry point (`--compress path-to-file.docx`) uses the same compression function; exit status is 0 for success, 1 for processing failure, 2 for invalid arguments. Ordinary double-click use and dialog behavior remain unchanged.

## Privacy and signing

The application processes files locally; it does not send documents, filenames, telemetry or other information over the network. GitHub's build service operates on public project source and synthetic test data only. Do not commit real user documents, credentials or personal information.

The first SignPath Foundation application was not approved due to insufficient public visibility. A future application may be submitted after the project gains independent adoption; signing is not active. The publisher is not yet certified. See [signing plan](docs/SIGNING.md). A future signature does not guarantee that every Windows policy or SmartScreen will permit execution.

## License

MIT — see [LICENSE](LICENSE) in this repository.

The bundled .NET runtime is subject to its [license](https://github.com/dotnet/runtime/blob/main/LICENSE.TXT) and [third-party notices](https://github.com/dotnet/runtime/blob/main/THIRD-PARTY-NOTICES.TXT). Runtime servicing updates require rebuilding and redistributing the self-contained EXE.
