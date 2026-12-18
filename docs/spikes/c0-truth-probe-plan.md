# C0 · Truth Probe v0.0.1 — implementation plan

Status: proposed, 17 Dec 2026. Owner: the maintainer. Companion: [c0-truth-probe-design.md](c0-truth-probe-design.md) (provider abstraction, dossier schema, redaction rules, sample output).

## 1. Scope

**Goal.** Prove, on real Windows hardware and as a standard user, which battery values can actually be collected, from which source, with what quality. The product of C0 is evidence plus a Probe that anyone can run and whose output is safe to post.

**In scope.** The audit's C0 list (section 8.1) narrowed to battery data: `GetSystemPowerStatus`; the battery class (SetupAPI plus IOCTLs); the WinRT battery reports; a powercfg XML capture; environment facts needed to read the numbers; the dossier, its redaction and verification; the Probe command line; field runs on two or more devices; the findings that C1 needs.

**Out of scope until C0 is done.** Dashboard, Hero Ring, Themes, Analytics, Chronicle, Storage, Collector, the app and anything Avalonia. Also WMI, SMBIOS and peripheral providers (the audit puts them later), HTML report parsing, and the reconciliation engine (C1).

**Rule for this plan.** Public documents name no personal hardware (AD-23). Devices are described by category: a laptop with an internal battery, and a desktop with a USB UPS.

### 1.1 What C0 has to answer

| # | Question | Evidence that answers it | Task |
| --- | --- | --- | --- |
| Q1 | Can a **standard user** open the battery device and run the query IOCTLs? Which access mask is the least that works? (H-03) | `battery-class.access.*` note plus `run.token` in a dossier from a standard account | C0-05, C0-16 |
| Q2 | How do we tell no battery, a system battery and a UPS exposed as a battery apart? | Presence fields from three sources, `devices[].class`, hardware IDs | C0-06, C0-17 |
| Q3 | Which static fields does each battery report: design and full-charge capacity, chemistry, manufacturer, name, date, serial, cycle count, temperature? (H-04) | Per-call outcome and raw bytes | C0-06, C0-16 |
| Q4 | Which units: mWh, relative, or something that looks like mAh? (H-05) | Capability bit, raw capacities, `UnitsAmbiguous` | C0-03, C0-06 |
| Q5 | Do live values behave: sign of the rate while charging and discharging, resolution of remaining capacity, update cadence, event-driven or polled? (H-06, H-07) | Multi-sample runs, `watch` timings | C0-10, C0-16 |
| Q6 | Do the three sources agree where they overlap, and which one lies? | Same field from several sources in one dossier | C0-18 |
| Q7 | What happens to the numbers when an OEM charge limit is switched on? (H-08) | Before and after dossiers | C0-16 |
| Q8 | Does `powercfg /batteryreport /xml` work without elevation, how long does it take and what is inside it? (H-18) | Runner outcome, report shape notes, one scrubbed real file | C0-08, C0-18 |
| Q9 | Does a USB UPS appear through the battery class, with which fields, and does vendor software interfere? (H-13) | Desktop-with-UPS dossiers with the vendor software running and stopped | C0-17 |
| Q10 | Are struct layouts and decoding identical on ARM64? (H-19) | Decoder and layout tests on an ARM64 runner | C0-15 |
| Q11 | Do any machines have more than one battery, and does the aggregate match the sum? | Community dossiers after the tag | C0-20 onward |
| Q12 | Does the redaction pipeline hold on real data? (H-24) | Canary check on real runs, planted-value tests | C0-12, C0-16 |

## 2. Predictions to falsify

Before any hardware run, this is what the documentation and experience suggest each source will give. A run that contradicts a cell is a finding. **D** means a Microsoft page says so (numbers in brackets are references in section 7). **H** means a hypothesis with no page read yet.

| Field | PowerStatus | Battery class (IOCTL) | WinRT report | powercfg XML |
| --- | --- | --- | --- | --- |
| Battery present | Flag set when none (H) | Interface exists and a tag is returned (H) | Report properties are null when no battery is present (D [R5]) | Report refuses or is empty (H) |
| Design capacity | No | mWh, or relative when the capability bit is set (D [R1]) | May be missing, or equal to full-charge capacity (D [R6]) | In the installed-battery section (H) |
| Full-charge capacity | No | Same units as design (D [R1]) | Yes, nullable (D [R5]) | In the installed-battery section (H) |
| Remaining capacity | Percent only (H) | Status call (D [R2]) | Yes, nullable (D [R5]) | History only (H) |
| Cycle count | No | Zero means the pack has no counter (D [R1]) | No property (D [R5]) | Present when the firmware reports it (H) |
| Charge or discharge rate | No | Signed: positive charging, negative discharging (D [R2]) | Yes, nullable (D [R5]) | No (H) |
| Voltage | No | Status call (D [R2]) | No property (D [R5]) | No (H) |
| Temperature | No | Optional level; expected missing on most ACPI batteries (H) | No property (D [R5]) | No (H) |
| Time remaining | Seconds or unknown (H) | Level that takes a rate (D [R4]) | No property (D [R5]) | No (H) |
| Chemistry, manufacturer, name | No | Chemistry is four characters (D [R1]); strings are separate levels (D [R4]) | No | In the installed-battery section (H) |
| Serial, unique ID | No | Levels exist; content depends on firmware (D [R4], H) | No | Probably (H) |
| Capacity over days | No | No | No | The only source (H) |
| Change notification | Power-setting notification (H) | Blocking status wait, no polling needed (D [R3]) | `ReportUpdated` event (D [R7]) | No |

## 3. Plan at a glance

Efforts are focused hours for one developer who has the code drafted by Claude and reviews, tests and runs it on Windows. They are judgements, not measurements. The task ranges below add up to 128–155 hours. The audit gave 5.7 weeks of C0 work after the scaffold, about 230 hours at 40 hours a week. Treat 155 hours as the optimistic end and 230 as the cautious end, and plan with that range.

| ID | Task | Effort (h) | Depends on |
| --- | --- | --- | --- |
| C0-00 | CI baseline green | 1–2 | none |
| C0-01 | Freeze questions, field catalogue and schema v0.1 | 2–3 | C0-00 |
| C0-02 | Core probe contracts and network ban | 3–4 | C0-01 |
| C0-03 | Byte decoders and unit rules | 5–6 | C0-02 |
| C0-04 | PowerStatus source | 3–4 | C0-02 |
| C0-05 | Battery class: generation, enumeration, open (gate G-A) | 6–8 | C0-02 |
| C0-06 | Battery class source: every level, every call recorded | 12–14 | C0-03, C0-05 |
| C0-07 | WinRT source | 5–6 | C0-02 |
| C0-08 | powercfg runner, report shape and scrub | 9–10 | C0-02 |
| C0-09 | Environment source | 4–5 | C0-02 |
| C0-10 | Live behaviour: sampling and change-wait measurement | 8–10 | C0-04, C0-06, C0-07 |
| C0-11 | Dossier model, serialiser and summary | 7–8 | C0-02 |
| C0-12 | Redaction, canary and time shift | 13–14 | C0-06, C0-08, C0-11 |
| C0-13 | Verifier | 5–6 | C0-03, C0-11 |
| C0-14 | Probe command line | 7–8 | C0-12, C0-13 |
| C0-15 | Replay and golden tests, ARM64 run | 8–10 | C0-03, C0-06, C0-11, C0-12 |
| C0-16 | Field runs: laptop | 6–8 | C0-14 |
| C0-17 | Field runs: desktop and UPS | 5–6 | C0-14 |
| C0-18 | Findings and decisions | 10–12 | C0-08, C0-16, C0-17 |
| C0-19 | Public kit completion (parallel, not data) | 2–3 | C0-00 |
| C0-20 | Release v0.0.1 "Public Probe" | 7–8 | C0-18, C0-19 |

**Critical path.** C0-00, C0-02, C0-03, C0-05, C0-06, C0-11, C0-12, C0-14, C0-16, C0-18, C0-20.

**Gate G-A (end of C0-05).** If a standard user cannot open the battery device with any access mask, the battery class is admin-only, WinRT becomes the primary source in the plan (audit 6.6), C0-06 shrinks to a diagnostic capture and C0-07 grows. Decide this on the first laptop run, before investing in C0-06.

**Cut order if time slips.** Hot-plug in C0-10, then the `watch` command, then HTML report capture, then the ARM64 native test run (keep the ARM64 compile). Never cut: standard-user evidence, redaction with canary, verification, and two real devices.

**Exit criteria (audit 8.1) mapped to tasks.**

| Exit criterion | Task |
| --- | --- |
| Probe works as a standard user on at least two devices and writes Public dossiers | C0-16, C0-17 |
| Dossiers pass verify and the canary check, and one is read end to end | C0-12, C0-13, C0-16 |
| Field-availability table per device | C0-18 |
| Real powercfg XML committed, scrubbed, with structure notes | C0-08, C0-18 |
| Replay tests green; CI green with ARM64 compiling | C0-15, C0-00 |
| ADRs: access, units, charge limit, test stack, public repo and licence | C0-18 (0004 exists) |
| Public project kit live | C0-19 |
| Tag v0.0.1 "Public Probe" | C0-20 |

## 4. Tasks

### C0-00 — CI baseline green

- **Objective.** Every intended check passes on a pull request, so a red check later means C0 code and not setup.
- **Acceptance criteria.**
  - `ci-baseline-fix.patch` is applied on a branch. `build-arm64` restores without `-r` and builds with `-r win-arm64 --no-restore`, and it passes. (The cause: a restore with `-r` replaces the project's runtime-identifier list with that single identifier, so it can never match lock files written by a plain restore [R10]. Reproduced offline with SDK 10.0.116; lock files are untouched by the fix.)
  - `review` passes. Its 403 is documented for exactly two cases: a private repository without GitHub Advanced Security, and a fork [R9]. Check that the repository is public and not a fork, that Settings, Advanced Security (called Code security in some layouts) shows the dependency graph on, then re-run the job.
  - The fix pull request shows six green checks and `main` requires `build-test`, `build-arm64`, `analyze` and `review`.
  - Dependabot pull request 1 is rebased with `@dependabot rebase` after the fix merges, goes green, and is merged. Its analyzer bumps already passed `build-test`.
  - Handbook sections 3.9, 5.1, 5.3, 5.7 and 10 carry the corrections in the patch.
- **Expected output.** A merged fix pull request, a note of the repository settings checked, pull request 1 merged or closed with a reason.
- **Effort.** 1–2 h plus CI waiting time.
- **Depends on.** none.

### C0-01 — Freeze questions, field catalogue and schema v0.1

- **Objective.** Agree on the twelve questions, the 27-field catalogue and dossier schema 0.1 before code depends on them.
- **Acceptance criteria.**
  - This plan and the design document are merged.
  - `docs/schemas/dossier.schema.json` is valid JSON Schema 2020-12 and both synthetic samples validate against it (run by hand, for example with PowerShell 7.4 `Test-Json -SchemaFile`; the repository and CI do not do this until C0-13).
  - Both samples pass `build/scripts/verify-dossier.ps1`, which today checks only size, JSON syntax and five patterns (design section 7).
  - The decisions in section 6 are answered, or their defaults accepted in writing in the pull request.
- **Expected output.** `docs/spikes/c0-truth-probe-plan.md`, `docs/spikes/c0-truth-probe-design.md`, `docs/schemas/dossier.schema.json`, two files in `samples/dossiers/`.
- **Effort.** 2–3 h (review and merge).
- **Depends on.** C0-00.

### C0-02 — Core probe contracts and network ban

- **Objective.** Put the pure types that every source, the dossier and the tests share into `Monogatari.Core`, with no Windows dependency, and make "no network" a compile-time fact.
- **Acceptance criteria.**
  - The types in design section 2.3 exist under `Monogatari.Core/Probing/`. The starter files compile cleanly with the SDK analyzers under the repository's CI settings; expect a few extra messages from Meziantou and the other third-party analyzers, which were not available offline.
  - The existing contract tests for `Availability` and `SourceKind` are untouched and green.
  - New tests: catalogue identifiers are unique and camelCase; every `Identifier` field has a redaction rule; the field list in `dossier.schema.json` equals the catalogue.
  - `BannedSymbols.txt` bans `N:System.Net.Http`, `N:System.Net.Sockets` and `T:System.Net.WebClient` with the message that the Probe and providers make no network calls (`docs/privacy.md`). The solution still builds.
- **Expected output.** `Monogatari.Core/Probing/*.cs` (start from the starter code supplied with this plan), tests in `Monogatari.Core.Tests`, an updated `BannedSymbols.txt`.
- **Effort.** 3–4 h.
- **Depends on.** C0-01.

### C0-03 — Byte decoders and unit rules

- **Objective.** Turn raw bytes into named values, with every sentinel, unit flag and plausibility rule written down and tested without hardware.
- **Acceptance criteria.**
  - `BatteryClassDecoder` decodes BATTERY_INFORMATION (36 bytes) and BATTERY_STATUS (16 bytes), the tag, the estimated time and the wide-string levels. Short buffers are refused, never misread.
  - Rules from design section 5 are implemented: unit from the relative-capacity bit; documented unknown values become `NotReported`; a cycle count of zero becomes `NotReported`; capacities below about 4,400 set `UnitsAmbiguous`; values outside the TDD bounds set `ImplausibleValue` and are kept as read.
  - At least 30 synthetic-buffer tests cover relative units, unknown capacity, zero cycle count, a rate of either sign, strings with and without a terminator, and odd-length string buffers.
  - Layout assertions (sizes and offsets) pass here and, in C0-15, on ARM64.
- **Expected output.** `Monogatari.Providers.Windows/BatteryClass/BatteryClassDecoder.cs`, the new test project `Monogatari.Providers.Windows.Tests`.
- **Effort.** 5–6 h.
- **Depends on.** C0-02.
- **Note.** Name test projects after their subject. The architecture test derives the allowed reference from the name, so the handbook's `Providers.Tests` could not reference `Providers.Windows`.

### C0-04 — PowerStatus source

- **Objective.** Read the one source that exists on every Windows PC, as the baseline and as the cross-check for "is there a battery".
- **Acceptance criteria.**
  - Source `power-status` returns `acOnline`, `batteryFlag`, `chargePercent`, `batterySaver`, `estimatedRuntime` and `batteryPresent`. Unknown markers become `NotReported`. No exception reaches the caller.
  - It works as a standard user and reports no battery without error on a desktop.
  - Replay tests for three recorded cases: on battery, on AC with battery, no battery.
- **Expected output.** `PowerStatusSource` in `Monogatari.Providers.Windows`, tests.
- **Effort.** 3–4 h.
- **Depends on.** C0-02.

### C0-05 — Battery class: generation, enumeration, open (gate G-A)

- **Objective.** Prove, before writing the full source, that CsWin32 generates every name needed and that a standard user can enumerate and open the battery device.
- **Acceptance criteria.**
  - `Interop/NativeMethods.txt` lists the SetupAPI, `CreateFile`, `DeviceIoControl`, `BATTERY_*` and `IOCTL_BATTERY_*` names; the project builds for x64 and `win-arm64`. Any name CsWin32 cannot generate is declared by hand in `Interop/` with a comment naming the documentation page.
  - `Win32BatteryClassPort.EnumerateInterfaces` returns the interfaces and never throws for none. `Open` tries `ReadWrite`, `Read` and `AttributesOnly` in that order and reports which was granted first.
  - `probe sources`, run as a standard user on the laptop, prints interfaces found, the access that worked, or the error codes. **This is gate G-A.**
  - Device paths go to the canary sink and nowhere else.
- **Expected output.** `Interop/`, `Win32BatteryClassPort`, the first real answer to Q1.
- **Effort.** 6–8 h.
- **Depends on.** C0-02.

### C0-06 — Battery class source: every level, every call recorded

- **Objective.** Read everything the battery class can say about each battery and record every call, so that a gap is evidence and not a guess.
- **Acceptance criteria.**
  - Per interface: tag; BatteryInformation; granularity; temperature; estimated time (rate zero); device name; manufacture date; manufacturer name; unique ID; serial number; status with a zero timeout. Each level is independent: one failure never hides the rest.
  - Each call is recorded with API, level, outcome, native error, elapsed microseconds and the raw bytes.
  - `ERROR_INVALID_FUNCTION` on an optional level gives `NotReported`; any other error gives `Failed` and is kept, never swallowed.
  - Several batteries give one device each. Class (`systemBattery`, `ups`, `unknown`) comes from the capability bit and the hardware ID.
  - The handle interface offers the three read queries only, so no set request can be sent.
  - A recorded run replayed through `ReplayBatteryClassPort` yields identical readings.
  - Each call is bounded, and the whole source finishes within 10 seconds.
- **Expected output.** `BatteryClassSource`, the replay port, tests, a first real capture from the laptop.
- **Effort.** 12–14 h.
- **Depends on.** C0-03, C0-05.

### C0-07 — WinRT source

- **Objective.** Capture the WinRT view, aggregate and per battery, to compare with the battery class and to serve as the fallback if gate G-A fails.
- **Acceptance criteria.**
  - Aggregate report plus one report per battery found through the device selector. Null properties become `NotReported` [R5]. Status becomes `reportedStatus`.
  - Works from the unpackaged executable as a standard user (no package identity needed).
  - `voltage`, `temperature` and `cycleCount` are recorded as `Unsupported` because the report has no such property [R5].
  - Each WinRT battery is matched to a battery-class device by device ID in memory; if that fails, by ordinal.
- **Expected output.** `WinRtBatterySource`, tests with a fake report, a first real capture.
- **Effort.** 5–6 h.
- **Depends on.** C0-02.

### C0-08 — powercfg runner, report shape and scrub

- **Objective.** Run `powercfg /batteryreport /xml` safely, record the outcome and learn the report structure from real files, not from memory.
- **Acceptance criteria.**
  - Runner: no shell, fixed arguments, an output file in a Probe-owned temporary folder that is deleted afterwards even on cancel, a 60-second limit, the whole process tree killed on timeout. It records exit code, duration and size only; neither the path nor any output text is ever serialised.
  - Run as a standard user on at least two devices. The notes say whether it works without elevation, how long it takes and how large the file is. The exact option syntax is confirmed once with `powercfg /batteryreport /?` [R8].
  - `ReportShape` writes the element-name tree, counts, attribute names and the timestamp and duration formats, without values, into `docs/spikes/c0-powercfg-xml-structure.md`.
  - The scrubber is default-deny on leaf text (design section 6.3), with an allow-list built from observed files and one line of justification per entry. A unit test plants canaries in every leaf.
  - One scrubbed real report is committed as `samples/reports/*.xml` and passes `verify-dossier`. It does not come from a dossier (decision 3), so this task decides how the maintainer produces it. A person reads all of it before it is committed.
- **Expected output.** `Monogatari.Reports`: `PowercfgRunner`, `ReportShape`, `ReportScrubber`; the sample; the structure notes.
- **Effort.** 9–10 h.
- **Depends on.** C0-02.

### C0-09 — Environment source

- **Objective.** Record just enough about the machine to interpret the readings, and nothing else.
- **Acceptance criteria.**
  - Written: OS build and revision, OS and process architecture, `uiLanguage`, platform role, lid present, batteries-present flag, modern standby, manufacturer and model, token elevation.
  - Manufacturer and model come from the registry BIOS strings, not WMI. Vendor placeholder strings such as "System Product Name" become null. Confirm on both machines that the values exist.
  - A negative test lists every property written and fails if one is added without a schema change.
  - No WMI package, no new NuGet package.
- **Expected output.** `EnvironmentSource` in `Monogatari.Diagnostics`, tests with a fake registry.
- **Effort.** 4–5 h.
- **Depends on.** C0-02.

### C0-10 — Live behaviour: sampling and change-wait measurement

- **Objective.** Learn how fresh and how fine-grained the live values are, and whether change notifications work without polling. Cut first if time slips.
- **Acceptance criteria.**
  - `probe run --samples N --interval S` repeats the live reads and records offsets in milliseconds.
  - `probe watch --seconds N` uses the blocking status wait with a short timeout [R3], the power-setting notification and the WinRT update event [R7]. For each wake it records elapsed time since the last, which source woke, and what changed. It stops within one second of Ctrl+C.
  - On the laptop, a 10-minute watch across a plug and an unplug gives: typical wake interval, capacity step size, rate noise and whether a rate is reported while charging (Q5).
  - Hot-plug (UPS USB unplug and replug) is recorded if time allows.
  - Nothing in `watch` changes system state. Watch traces are Local-full only in v0.0.1 and are never part of a shareable dossier.
- **Expected output.** Sampling and watch code, the measured cadence in the findings (C0-18).
- **Effort.** 8–10 h.
- **Depends on.** C0-04, C0-06, C0-07.

### C0-11 — Dossier model, serialiser and summary

- **Objective.** Turn captures into the dossier JSON deterministically.
- **Acceptance criteria.**
  - Model and `System.Text.Json` source-generated context (no reflection). camelCase, stable order, UTF-8, LF, two-space indent, trailing newline. A custom converter writes each `ProbeValue` as the plain JSON value.
  - The same input gives byte-identical output (golden test). Reading either sample and writing it again gives identical bytes.
  - `summary.fieldAvailability` is computed, not typed.
  - Size at most 1 MB. When over, drop extra samples; never drop redaction data. (Schema 0.1 has no embedded report text.)
- **Expected output.** `Monogatari.Diagnostics/Dossiers/*`, golden files.
- **Effort.** 7–8 h.
- **Depends on.** C0-02.

### C0-12 — Redaction, canary and time shift

- **Objective.** Make Public mode safe by construction, and prove it with planted values.
- **Acceptance criteria.**
  - Rules R-01 to R-15 (design section 6) are implemented, driven by the catalogue's sensitivity. A field that is not in the catalogue cannot be written.
  - Raw buffers of identifier fields are zeroed at the same length.
  - Time shift uses one value from `RandomNumberGenerator` per file, never stored, intervals preserved, shifted dates checked to lie between 2015 and 2040.
  - Canary check scans the serialised text, hex-decoded buffers (ASCII, UTF-8 and UTF-16LE, case-insensitive) and the generic patterns in design section 6.4. A hit writes no file, exits with code 3 and names the JSON path and rule, never the value.
  - A property test builds 1,000 random captures with a planted canary in every string position; none leaks.
  - `local-full` writes `*.local.json`, which `.gitignore` excludes and the schema rejects.
- **Expected output.** `Monogatari.Diagnostics/Redaction/*`, tests, `.gitignore` entry.
- **Effort.** 13–14 h.
- **Depends on.** C0-06, C0-08, C0-11.

### C0-13 — Verifier

- **Objective.** One verification that the maintainer, CI and a user all run.
- **Acceptance criteria.**
  - `probe verify <file>` and `build/scripts/verify-dossier.ps1` both check: valid JSON of at most 1 MB; the schema; the scan patterns (the existing five plus SID, e-mail, UNC path, IPv4, long hex runs outside `rawHex`, and drive paths with either slash); self-consistency, meaning every recorded raw buffer decoded with the production decoders equals the stored parsed value; shifted dates between 2015 and 2040; the redaction block present with profile `public` and zero hits.
  - PowerShell's `Test-Json -SchemaFile` accepts the 2020-12 schema. If it does not, the script keeps its pattern scan and the schema check runs inside the Probe, and the task notes which keywords were the problem.
  - The negative cases in design section 8 are unit tests (GUID run ID, local-full profile, unknown field, serial value present, Available without value, path in detail, over-precise date, non-zero canary hits, value with redacted, redacted on NotReported, Stale without value, report text, embedded true).
  - CI `fixtures-scan` runs it on `samples/`.
- **Expected output.** `Monogatari.Diagnostics/Verification/*`, the updated script, tests.
- **Effort.** 5–6 h.
- **Depends on.** C0-03, C0-11.

### C0-14 — Probe command line

- **Objective.** A tool a non-developer can run safely and attach to an issue.
- **Acceptance criteria.**
  - Commands `run` (default), `preview <file>`, `verify <file>`, `sources`, `watch`. Options `--out`, `--samples`, `--interval`, `--no-powercfg`, `--profile public|local-full`.
  - `run` prints the exact text it writes, then writes `Monogatari-dossier-<yyyyMMdd>-public.json` in the current folder, or `--out`.
  - It prints a prefilled Device Report link and opens it only with `--open`. The link prefills `model` and `windows_build` on the real issue form; test it on the live form.
  - Exit codes follow design section 7. No network code (the compile-time ban from C0-02). Runs as a standard user. `--help` fits 25 lines. Works with redirected output. Safe on Ctrl+C.
- **Expected output.** `Monogatari.Probe/*`, CLI tests, README section "Run the Probe".
- **Effort.** 7–8 h.
- **Depends on.** C0-12, C0-13.

### C0-15 — Replay and golden tests, ARM64 run

- **Objective.** Make the parsing code testable on any machine and prove the layouts on ARM64 hardware.
- **Acceptance criteria.**
  - `Monogatari.Providers.Windows.Tests` (replay), `Monogatari.Diagnostics.Tests` (dossier, redaction, verifier) and `Monogatari.Reports.Tests` (scrubber) exist. Create each with its first test, because a test project with no tests fails under Microsoft Testing Platform.
  - Recorded dossiers replay through `ReplayBatteryClassPort`.
  - The whole test suite runs on `windows-11-arm`, which GitHub lists for public repositories [R11] [R12]. If the runner is not available, keep the ARM64 compile job and write the reason in the findings.
  - Struct size and offset tests pass on x64 and ARM64 (Q10).
- **Expected output.** Three test projects, replay fixtures, an ARM64 job in `ci.yml` or `nightly.yml`.
- **Effort.** 8–10 h.
- **Depends on.** C0-03, C0-06, C0-11, C0-12.

### C0-16 — Field runs: laptop

- **Objective.** Collect real evidence from a real laptop as a standard user.
- **Acceptance criteria.**
  - Appendix A is carried out: a standard account run; states AC and charging, AC and full, battery discharging, battery saver on and off, after resume from sleep; a 10-minute watch with a plug and an unplug; the vendor charge-limit toggle if the laptop has one, before and after; one elevated run for comparison.
  - Every run produces a Local-full dossier (private) and a Public dossier. Every Public dossier passes verify.
  - At least one dossier is read end to end by a person against what Windows itself shows (percent, health).
  - Surprises become issues; device-specific ones use the `device_report` form and the `needs-dossier` label.
- **Expected output.** Private notes, Public dossiers ready to commit as samples, issues.
- **Effort.** 6–8 h of work spread over several days.
- **Depends on.** C0-14.

### C0-17 — Field runs: desktop and UPS

- **Objective.** Cover the no-battery case and the UPS-as-battery case (H-13).
- **Acceptance criteria.**
  - Desktop with no battery: `batteryPresent` is false in PowerStatus and WinRT, the battery class reports no devices, and the powercfg behaviour is recorded.
  - Desktop with a USB UPS: whether the battery class lists it, with which fields; whether PowerStatus mistakes it for a system battery; results with the vendor software running and stopped; behaviour on unplug and replug.
  - Public dossiers pass verify.
- **Expected output.** Dossiers and notes feeding C0-18.
- **Effort.** 5–6 h.
- **Depends on.** C0-14.

### C0-18 — Findings and decisions

- **Objective.** Turn the evidence into the field-availability table and the decisions C1 needs.
- **Acceptance criteria.**
  - `docs/spikes/c0-field-availability.md` has, per device, per field and per source, Available, NotReported, Unsupported or Failed, with notes.
  - Every row of section 2 is marked confirmed or refuted, and Q1 to Q12 are answered.
  - ADRs written: access method and fallback chain (H-03), units and relative capacity (H-05), charge-limit behaviour (H-08), draft source precedence for reconciliation. The test-stack ADR is accepted or moved (section 6, decision 1).
  - At least one scrubbed real powercfg XML is committed.
  - A list of which fields the app can rely on for C1.
- **Expected output.** The findings document, four ADRs, committed samples.
- **Effort.** 10–12 h.
- **Depends on.** C0-08, C0-16, C0-17.

### C0-19 — Public kit completion (parallel, not data)

- **Objective.** Close the exit-criteria items about the public repository.
- **Acceptance criteria.**
  - Branch protection on `main`: pull request required, the four checks, up to date, linear history, no force pushes. (The first push needed a force push over the remote's initial commit; protection prevents a repeat.)
  - Fork pull requests need approval for first-time contributors. Discussions categories exist. Private vulnerability reporting is on.
  - The `device_report` form renders and accepts a `.json` upload. `docs/privacy.md` is current.
- **Expected output.** Repository settings, a checklist in a pull request.
- **Effort.** 2–3 h.
- **Depends on.** C0-00.

### C0-20 — Release v0.0.1 "Public Probe"

- **Objective.** Ship the Probe so that other people can run it and report.
- **Acceptance criteria.**
  - README section "Run the Probe": download, check the SHA-256, run as a normal user, preview, attach; what it never does.
  - `docs/privacy.md` changes from a design description to a description of behaviour, with the field list taken from the catalogue.
  - CHANGELOG entry.
  - The release workflow and `publish.ps1` are dry-run before the tag. Today they publish with `-r` and an implicit restore, which rewrites the lock files and skips locked mode; change them to restore once without `-r` and publish with `--no-restore`, and confirm that a self-contained publish still works.
  - win-x64 ZIP with a `.sha256` file; tag `v0.0.1`; GitHub release. The executable is unsigned, and the README says SmartScreen may warn.
  - The maintainer files the first Device Report from the laptop dossier.
- **Expected output.** A release, a tag and the first Device Report issue.
- **Effort.** 7–8 h.
- **Depends on.** C0-18, C0-19.

## 5. Risks

| Risk | Effect | Mitigation |
| --- | --- | --- |
| A standard user cannot open the battery device | The main source is unusable | Gate G-A at C0-05; WinRT as the fallback (audit 6.6) |
| CsWin32 cannot generate some battery names | Hand declarations needed | Checked first in C0-05; hand-written structs follow the documentation pages |
| Real devices differ in units and in empty fields | Decoders guess wrong | Raw bytes always kept; flags instead of corrections; many devices after the tag |
| Redaction misses something unforeseen | A personal value is published | Default deny by catalogue; schema; canary; preview before write; `fixtures-scan`; no automatic upload |
| powercfg XML varies by Windows build and language | Scrubber too strict or too loose | Built from real files; allow-list entries reviewed one by one |
| Only two devices before the tag | Thin evidence | Exit criteria need two; the tag opens community reports; the UPS adds variety |
| Solo schedule | C0 drags on | Cut order in section 3; each task has a test that proves it done |
| The release pipeline is untested | Tagging fails | Dry run in C0-20; lock-file and runtime-identifier rule in the handbook |
| ARM64 hosted runner unavailable | No native ARM64 test | Keep the compile job; record the reason |

## 6. Decisions needed from the maintainer

Defaults apply if you say nothing; each can be reversed by a one-line change.

1. **Test-stack pairing (AD-11).** The audit asks C0 to validate the Avalonia headless pairing. That is UI work. Default: move it to SP1 and accept ADR-0003 for the non-UI projects only.
2. **Manufacture date.** Default: keep year and month only (rule R-09), because the day adds identification and little value.
3. **Report inside the dossier.** Default: **off**. The dossier records outcome and size only, and schema 0.1 rejects report text. Turning it on is a separate, reviewed change (schema 0.2) made only after the C0-08 leaf-canary tests, the C0-12 redaction and canary tests and the C0-13 verifier tests pass, and a scrubbed real report has been read end to end. Until then a community dossier does not carry the report.
4. **ARM64 build in the release.** Default: not in v0.0.1, because no ARM64 hardware has run it. The ARM64 CI job stays.
5. **Network ban.** Default: ban `System.Net.Http` and sockets for the whole repository (C0-02), lifted by an ADR if an updater is ever wanted.
6. **WMI and SMBIOS.** Default: stay out of C0, as the audit says; revisit only if G-A fails.
7. **Watch traces.** Default: local only in v0.0.1 (C0-10).
8. **Synthetic samples.** Default: keep them in `samples/dossiers/` with the `synthetic-` prefix and `"synthetic": true`.

## Appendix A — Field protocol

**Prepare once.** Build or download the Probe. Create a local account of type Standard user. Put `Monogatari.Probe.exe` in a folder both accounts can read. In the standard account, `whoami /groups | findstr Administrators` must print nothing (an administrator account running without elevation would show the group as deny-only, which is a different test). Start a shell as that account by switching user, or with `runas /user:<account> cmd` (needs the Secondary Logon service).

**For each state.** Run `Monogatari.Probe.exe run --samples 5 --interval 5 --out <state>.json` and the same with `--profile local-full`. Write down what Windows shows for the same moment: battery percent, the plugged-in or on-battery line, and the battery health figure if your Windows version shows one.

| State | How to reach it |
| --- | --- |
| S1 | Plugged in and charging (below about 80 percent) |
| S2 | Plugged in, full, idle for ten minutes |
| S3 | Unplugged, screen on, light load |
| S4 | Unplugged, battery saver on, then off |
| S5 | After sleep and resume, on battery |
| S6 | Vendor charge limit on, then off, if the laptop has one; run before and after each change |
| S7 | `watch --seconds 600`: plug in at minute 3, unplug at minute 6 |
| S8 | One run from an elevated shell, for comparison only |

**Desktop.** Run once with no battery. Then, with the UPS cable connected: run with the vendor software running, stop it and run again, unplug the USB cable and run, plug it back and run.

**Afterwards.** Open each Public file in a text editor and read it. Run `verify`. Keep the Local-full files out of the repository.

## 7. References

Checked on 17 Dec 2026: R1, R9 and R10 were fetched in full; the others came back live in search results the same day.

- [R1] BATTERY_INFORMATION structure — https://learn.microsoft.com/en-us/windows/win32/power/battery-information-str
- [R2] BATTERY_STATUS structure — https://learn.microsoft.com/en-us/windows/win32/Power/battery-status-str
- [R3] BATTERY_WAIT_STATUS structure — https://learn.microsoft.com/en-us/windows/win32/power/battery-wait-status-str
- [R4] BATTERY_QUERY_INFORMATION structure — https://learn.microsoft.com/en-ie/Windows/Win32/power/battery-query-information-str
- [R5] BatteryReport class — https://learn.microsoft.com/en-us/uwp/api/Windows.Devices.Power.BatteryReport
- [R6] BatteryReport.DesignCapacityInMilliwattHours — https://learn.microsoft.com/en-us/uwp/api/windows.devices.power.batteryreport.designcapacityinmilliwatthours
- [R7] Get battery information (WinRT) — https://learn.microsoft.com/en-us/windows/uwp/devices-sensors/get-battery-info
- [R8] Powercfg command-line options — https://learn.microsoft.com/windows-hardware/design/device-experiences/powercfg-command-line-options
- [R9] GitHub REST API, dependency review — https://docs.github.com/en/rest/dependency-graph/dependency-review
- [R10] NuGet error NU1004 — https://learn.microsoft.com/en-us/nuget/reference/errors-and-warnings/nu1004 (the page covers framework and package changes; the runtime-identifier case was reproduced for this plan)
- [R11] GitHub-hosted runners reference — https://docs.github.com/actions/reference/github-hosted-runners-reference
- [R12] GitHub Actions now supports Windows on Arm runners for all public repos — https://blogs.windows.com/windowsdeveloper/2025/04/14/github-actions-now-supports-windows-on-arm-runners-for-all-public-repos/
