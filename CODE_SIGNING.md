# Code signing policy

**Status: releases are not signed yet.** This project is applying to SignPath Foundation. If it is accepted, the following will apply:

> Free code signing provided by [SignPath.io](https://signpath.io), certificate by [SignPath Foundation](https://signpath.org).

## Roles

- Committers and reviewers: [ninjalloff](https://github.com/ninjalloff)
- Approvers: [ninjalloff](https://github.com/ninjalloff)

Changes proposed by anyone else are reviewed by a committer before they are merged. Each signed release is approved by hand.

## How releases are built

`Multi-Roblox.exe` is built from this repository by [GitHub Actions](.github/workflows/release.yml), on a GitHub-hosted machine, when a version tag is created. The Microsoft WebView2 libraries it includes are listed in [THIRD-PARTY.md](THIRD-PARTY.md).

GitHub shows the SHA-256 of each file on the [release page](https://github.com/ninjalloff/Multi-Roblox/releases/latest). To compare it with your download, in PowerShell:

```powershell
Get-FileHash .\Multi-Roblox.exe
```

## Privacy

See the [privacy policy](PRIVACY.md).
