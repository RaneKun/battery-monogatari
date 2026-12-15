# Triage

A weekly routine, about thirty minutes.

1. Label every new issue: `area:*`, `type:*`, `priority:*`, and `device:<oem>` for device reports. Remove `needs-triage` when done.
2. Close duplicates with a link to the original.
3. For a device report:
   - run `build/scripts/verify-dossier.ps1 -Path <file>` on the attachment and read the file;
   - if it fails or looks wrong, ask the reporter to regenerate it in Public mode and add `needs-dossier`;
   - if it is good, add it to `samples/dossiers/` in a pull request named `<oem>-<model>-<windows-build>-<language>.json`. Nothing from an attachment is committed unreviewed.
4. Ask for a missing Windows build or dossier with a saved reply.
5. Answer unanswered Discussions, or label them `help wanted`.

## Labels

`area:app`, `area:providers`, `area:storage`, `area:reports`, `area:themes`, `area:docs`, `area:ci`; `type:bug`, `type:device-report`, `type:feature`, `type:question`; `device:<oem>` (created as needed); `priority:high`, `priority:normal`, `priority:low`; `needs-triage`, `needs-dossier`, `good first issue`, `help wanted`.

`build/scripts/create-labels.ps1` creates them with the GitHub CLI.

## Discussions categories

Announcements, Q&A, Ideas, Show and tell, Device compatibility.
