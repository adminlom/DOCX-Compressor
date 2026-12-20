# DOCX Compressor

Free, portable Windows 11 application for reducing the file size of Word documents by compressing their embedded pictures. [Українською](docs/README.uk.md)

**Status:** 0.1.0-preview — development/test build; not yet Authenticode-signed. A successful workflow is not equivalent to Windows 11 compatibility certification or signing.

## Use

1. Close the document in Word.
2. Launch `DocxCompressor.exe` and choose a `.docx` file.
3. Wait for the progress window and results.
4. Open the new document next to the original: `example_ultra.docx`.

An existing output is never overwritten: the program chooses `example_ultra_1.docx`, and so on. The original is read-only to the program. No Microsoft Word installation, network access or administrator privileges are required for compression on standard Windows 11 with .NET Framework 4.8/4.8.1.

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

The app is a C# Windows Forms project targeting .NET Framework 4.8, with no third-party runtime packages. Source has no bundled binaries.

On GitHub, open **Actions → Build and test Windows EXE**. The workflow builds both projects on a GitHub-hosted Windows runner, executes the test suite and, only if successful, uploads an unsigned preview EXE and SHA-256 checksum as a workflow artifact. No automatic public Release or signing request is created.

Local developers with Visual Studio Build Tools and the .NET Framework 4.8 targeting pack can use a Developer Command Prompt:

```cmd
msbuild src\DocxCompressor.csproj /t:Rebuild /p:Configuration=Release
msbuild tests\SmokeTests.csproj /t:Rebuild /p:Configuration=Release
tests\bin\Release\SmokeTests.exe
```

The program is then in `src\bin\Release\DocxCompressor.exe`. The tests build separately; they are not distributed to users. See [validation checklist](docs/VALIDATION.md).

## Privacy and signing

The application processes files locally; it does not send documents, filenames, telemetry or other information over the network. GitHub's build service operates on public project source and synthetic test data only. Do not commit real user documents, credentials or personal information.

Code signing via SignPath Foundation is planned, subject to application approval and verification of the build pipeline. The publisher is not yet certified. See [signing plan](docs/SIGNING.md). A future signature does not guarantee that every Windows policy or SmartScreen will permit execution.

## License

MIT — see [LICENSE](LICENSE) in this repository.
