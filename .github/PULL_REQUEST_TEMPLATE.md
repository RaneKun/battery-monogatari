## What and why

<!-- One or two sentences. Link the issue, for example "Closes #12". -->

## Checklist

- [ ] My commits are signed off (`git commit -s`) and the title follows Conventional Commits
- [ ] Builds with warnings as errors, formatted (`dotnet format --verify-no-changes`), tests added or updated
- [ ] Provenance preserved; no bare numbers reach a view model
- [ ] Strings externalised; accessibility considered (keyboard, name, contrast)
- [ ] No new dependency without licence, size and maintenance notes
- [ ] ADR written if a decision was made; docs updated
- [ ] Fixtures redacted if the change adds any: it passes `build/scripts/verify-dossier.ps1`, and the device and Windows build are named below

## Device and Windows build (only for dossiers or reports)

<!-- For example: laptop, Windows 11 build 26100, battery reported through BatteryClass -->
