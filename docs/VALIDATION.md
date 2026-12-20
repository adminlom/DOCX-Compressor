# Validation

## Preparation environment

- Source, build configuration and test code prepared.
- XML and YAML syntax and ZIP archive integrity checked in the Linux preparation environment.
- Windows compiler and runtime are not present in the preparation environment. Compilation, smoke test execution, Word opening, GUI behavior, and SmartScreen/Authenticode verification are **not yet verified**. The first GitHub Actions run will provide actual compilation and smoke test results.

## Automated tests

`tests/SmokeTests.cs` generates synthetic test packages with no real document data and checks:
- Large PNG and JPEG compression, width and aspect ratio.
- White background on transparent pixels, keeping tiny PNG if not smaller.
- Filename collision, image relationships (including relative nested relationships), external references, MIME override.
- Exact main document XML preservation, SHA-256 of input, unique output names.
- Document without images, invalid DOCX, package signature rejection, temporary file cleanup.

CI returns a nonzero exit on any failed assertion. No artifact is uploaded after a failed build or failing test.

## Required manual verification on Windows 11 before release

- [ ] Download the test artifact from the project's successful GitHub Actions run; check its SHA-256.
- [ ] Start on Windows 11 using a standard user account (no elevation).
- [ ] Cancel the file picker; no output.
- [ ] Test on two or more copies of real Word documents containing photos, transparent PNGs, headers/footers, tables and drawings.
- [ ] Verify that produced DOCX opens in Word without repair prompts; compare page layout, text and pictures.
- [ ] Verify original file hash, file sizes, repeated output naming, non-image document, read-only location, corrupted document.
- [ ] Test with system display scaling; verify progress and errors.
- [ ] Confirm no network traffic from the compressor and no system protection changes.
- [ ] Check signature state and any SmartScreen notification on standard Windows 11, without changing security policy.
- [ ] Sign release only after approved service is available, then recheck signature and checksum.

CI uses Windows Server, not an actual Windows 11 desktop. The test suite checks internal ZIP behavior; it does not replace manual Word verification.
