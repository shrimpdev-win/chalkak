# Code Signing Policy

Free code signing is provided by [SignPath.io](https://signpath.io/), with certificates issued by the [SignPath Foundation](https://signpath.org/).

## Scope of Signed Binaries

- Only official Windows release binaries of **Chalkak** built directly from this public repository (`shrimpdev-win/chalkak`) on GitHub-hosted Windows runners via GitHub Actions are submitted for signing. The public installer is `Chalkak_<version>_x64-setup.exe`, for example `Chalkak_1.3.0_x64-setup.exe`.
- The nested `찰칵.exe` and `찰칵 설치.exe` are the app and its per-user setup engine. If either is signed, sign from the inside out and embed each final image with its SHA-256 digest before signing the outer wrapper. Verify the complete package with `.\tests\Verify-Release.ps1 -RequireModern`.
- Locally built binaries, third-party executables not built from this repository, and unverified builds are never submitted for signing.
- Signed official installers are distributed exclusively through the [official download page](https://shrimpdev.win/en/programs/chalkak/) and [Korean download page](https://shrimpdev.win/ko/programs/chalkak/). GitHub Releases contain no installer, archive or checksum attachments.

## Key Management

- Private signing keys are stored and managed exclusively inside SignPath's Hardware Security Modules (HSM).
- Project maintainers never have access to the raw private key.

## Team Roles and Approval Process

| Role | Member(s) | Responsibility |
| --- | --- | --- |
| **Committers & Reviewers** | `shrimpdev-win` maintainer | Authoring and reviewing source code, verifying CI checks, and creating release tags. |
| **Approvers** | `shrimpdev-win` maintainer | Manually reviewing each GitHub Actions build and authorizing signing requests in SignPath. |

- All maintainers with repository write access or SignPath signing approval privileges are protected by Multi-Factor Authentication (MFA/2FA) on both GitHub and SignPath.

## Privacy Policy

Chalkak runs completely offline on the user's PC. It requires no account, makes no network connections, and does not collect or transmit any screenshots, settings, or personal data.

## Security & Vulnerability Reporting

See [SECURITY.md](SECURITY.md) for how to report security issues.
