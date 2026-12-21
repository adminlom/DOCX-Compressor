# Code signing roadmap (not active)

- Current status: unsigned preview. No claim of SignPath endorsement, approval or signed releases.
- Public MIT-licensed repository: github.com/adminlom/DOCX-Compressor.
- First Foundation application declined (insufficient public trust and visibility). Maintain the project and gain genuine independent adoption before reapplying.
- Verify 2FA/MFA for all GitHub and SignPath maintainers; designate author, reviewer and signing approver roles.
- Request SignPath Foundation open source service: https://signpath.org/
- Read and comply with https://signpath.org/terms.html.
- Use GitHub-hosted workflows and verified provenance: https://docs.signpath.io/trusted-build-systems/github.
- Add the official workflow integration only after approval and obtain the organization ID, project and signing-policy slugs from the service.
- Store API tokens as GitHub secrets; never commit credentials.
- Require manual approval for production signature requests. Set product-name and file-version restrictions and check signed EXE's Authenticode status and timestamp before release.
- Generate the public SHA-256 checksum **after signing**, not before.
- Publish signed EXE via GitHub Releases. Keep the signing publisher and process documented.

Do not add the Foundation's required attribution as a claim of existing sponsorship before the service is approved. Signing does not guarantee universal SmartScreen reputation or override enterprise policy.

Privacy policy: this program processes selected documents locally and does not transfer information to networked systems. The application bundles .NET 10 libraries in the self-contained EXE.
