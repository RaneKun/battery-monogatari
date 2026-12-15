# Contributing

Thank you for helping. The most valuable contribution right now is a **device report**: a redacted file that shows what your battery or UPS actually reports to Windows.

## Ways to contribute

1. **Device reports.** Run the Probe (once it ships) and open a *Device report* issue. Never attach a file that has not been through the Probe’s Public mode; see [docs/privacy.md](docs/privacy.md).
2. **Bugs and ideas.** Use the issue forms, or Discussions for open-ended questions.
3. **Code and documentation.** Open an issue first for anything larger than a small fix, so the approach can be agreed before you spend the time. Small, well-scoped work is labelled `good first issue`.

## Build and test

You need Windows, Git and the .NET SDK pinned in `global.json`.

```powershell
dotnet restore Monogatari.slnx
dotnet format Monogatari.slnx --verify-no-changes --no-restore
dotnet build Monogatari.slnx -c Release --no-restore
dotnet test --solution Monogatari.slnx -c Release --no-build
```

`build/scripts/bootstrap.ps1` does all of this. CI treats warnings as errors, so fix analyzer findings rather than suppressing them.

## Pull requests

- Work from a fork and open a pull request against `main`. Everything is squash-merged, and the pull request title becomes the commit message.
- Use [Conventional Commits](https://www.conventionalcommits.org/) (`feat`, `fix`, `docs`, `test`, `refactor`, `build`, `ci`, `chore`). Allowed scopes are listed in the Handbook, section 8.2.
- Branch names: `feature/<issue>-<slug>`, `fix/<issue>-<slug>`, `docs/<slug>`, `chore/<slug>`.
- Keep pull requests small, about 400 changed lines or fewer.
- Add or update tests. Provider changes need a replay fixture.
- **Sign off every commit** with `git commit -s`. This adds a `Signed-off-by:` line certifying the [Developer Certificate of Origin](https://developercertificate.org/). There is no CLA. Use the name and email you commit under; GitHub’s no-reply address is fine.
- A new dependency needs a short note in the pull request: its licence, size, maintenance status and the alternatives you considered.

## Fixtures and privacy

Files under `samples/` are public and licensed CC0 1.0. A pull request that adds a dossier or report must pass `build/scripts/verify-dossier.ps1`, and must say which device and Windows build produced it. Do not commit serial numbers, computer or user names, paths, MAC-like strings or GUIDs.

## Conduct and security

Participation is covered by the [Code of Conduct](CODE_OF_CONDUCT.md). Report security problems privately, as described in [SECURITY.md](SECURITY.md), never in a public issue.
