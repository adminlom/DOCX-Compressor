# Security policy

Only report issues with the current development version. Please use GitHub private vulnerability reporting if enabled. Do not post documents, keys, credentials or sensitive information in public issues.

The compressor handles ZIP and image data locally. It avoids extracting ZIP entries into arbitrary filesystem paths, disables DTD resolution when reading package metadata, reads the source without writes, and does not overwrite previous outputs. Resource limits on individual images are precautionary, not a sandbox. Use a maintained Windows version and do not open untrusted documents unnecessarily.

For downloads, prefer the project's verified releases, check SHA-256 and Authenticode status where a signature is provided. The preview is unsigned.
