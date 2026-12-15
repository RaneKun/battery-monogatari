# Battery Monogatari — Final Architectural Audit and Strict MVP

*Prepared for Rane Kun · 1 Dec 2026 · Audit v1 · Reviews the Specification Review, the PRD, the TDD and the five mockups*

**Revision 2 · 3 Dec 2026.** The repository is now public from day one on GitHub, with public issues, Discussions and releases. This revision adds decisions AD-15 to AD-24, re-costs the plan for the public-project work (+1.8 weeks on the MVP; §6 to §8), re-ranks the features (§7) and extends the debt and hardware tables. The licence recommendation and its trade-offs are in the Handbook (§11.2); it still needs your confirmation.

**Revision 3 · 15 Dec 2026.** The owner confirmed the open decisions: Apache-2.0 (AD-16), the repository `github.com/RaneKun/battery-monogatari`, which does not exist yet, and the Windows scope (AD-26). The owner also restored the Chronicle milestone cards to First Light and moved the live tray glyph to 1.0 to pay for part of them (AD-25). The MVP is now 26 features and 27.8 focused weeks (+0.5), 1.0 is 29 features and 42.3 weeks, and the total to 1.0 is unchanged at about 88 weeks. §1, §5 to §8 are updated and the ranking in §7 is recomputed with the same formula. The live glyph’s cost (0.5 of the old 1.5 weeks for the tray feature) and its ratings are my estimates, because the audit had not costed it separately.

## 1. Verdict

The definition is coherent in direction and mostly consistent in detail, but it is not ready to code against as written. The audit found **25 inconsistencies** (4 blockers, 12 major, 9 minor), **19 debt risks** and **24 places where real hardware is likely to disagree with the documents**. Three findings change the plan:

1. **The effort estimates were roughly 2× optimistic.** Costing every feature bottom-up, with tests, gives 27.8 focused weeks for the strict MVP (about 35 with integration and hardening) and a further 42.3 weeks for 1.0. The earlier documents said about 20 weeks for a *larger* MVP and about 37 for 1.0 (§7).
2. **The energy budgets can’t be verified the way the documents specify.** A battery gauge cannot resolve differences of tens of milliwatts (H-01), so the budgets are re-based on CPU time and wake-ups.
3. **Four design choices cost more than they earn for one developer:** two processes with two databases, a general chart framework, a theme-pack platform, and the toast, overlay and peripheral surface. All are deferred or simplified.

Where this audit disagrees with an earlier document, this audit wins.

### Decisions (AD)

| ID | Decision | Replaces |
| --- | --- | --- |
| AD-01 | One process for the MVP: the collector runs as a hosted service inside the app (tray-resident) with one SQLite file. Move it into its own executable only if the budgets in §4 fail | Review D4, TDD §2.2–2.3 |
| AD-02 | Two retention tiers in the MVP: raw samples for 14 days and hourly rollups kept. The 5-minute and daily tiers come later | Review §7.2, TDD §5.3 |
| AD-03 | The health trend reads `capacity_point` rows. A weekly job writes observed points (median full-charge capacity) before raw samples are pruned, and hourly rollups also store full-charge capacity | TDD §5.3, Appendix A |
| AD-04 | The MVP ships one theme through the full token engine. No theme packs, no user fonts, no crossfade, no Studio. The pack format is frozen only when Studio ships | Review U22, PRD FR-703/704, TDD §7 |
| AD-05 | The insight engine moves to 1.0. The MVP shows a plain health verdict and the first-run “Story so far” | PRD FR-206/505, Review §8 |
| AD-06 | MVP alerts are in-app banners and tray tooltips. Windows toast notifications wait for SP8 | PRD FR-801 |
| AD-07 | Budgets are re-based and measured with CPU time and wake-ups, not battery-gauge deltas (§4) | PRD §4/§10.1, Review §6.4, SP1, SP9 |
| AD-08 | Autostart: a per-user Run key first; a scheduled task only after it is verified to work without elevation; an MSIX startup task in the Store build | TDD §14 |
| AD-09 | Charts: four purpose-built renderers (level, health, sessions, heatmap) sharing small primitives. No general chart framework | Review §5, TDD §8.1 |
| AD-10 | `Monogatari.Diagnostics` (dossier builder, redaction, probe runner) is a library used by both the app and the Probe executable | TDD §2.1, §4.5 |
| AD-11 | Test stack: xunit.v3 on Microsoft Testing Platform (global.json opt-in). The Avalonia headless pairing is validated in C0 with documented fallbacks | TDD §13 |
| AD-12 | Battery identity: a salted HMAC of the serial or unique ID where reported, otherwise a fingerprint of manufacturer, name and design capacity. A replacement detector asks the user instead of merging silently | TDD §5.4 |
| AD-13 | Sleep drain is measured only as the capacity change across a gap event. Nothing is interpolated | PRD FR-404, TDD §5.1 |
| AD-14 | `BatteryReportModel` lives in Core, so the report parsers and the exporters both depend on Core only | TDD §2.1 |

### Decisions from the public-repository change (AD-15 to AD-24)

| ID | Decision | Replaces |
| --- | --- | --- |
| AD-15 | The repository is public from day one on GitHub, with Issues, Discussions and Releases switched on. `docs/product`, the ADRs and the roadmap are public too | Handbook §2.1 and §11, where visibility was open |
| AD-16 | Licence: Apache-2.0 for code and docs; CC0 1.0 for the contributed corpus in `samples/`; bundled fonts keep their own open licences; the name and logo are not licensed (`TRADEMARKS.md`). Trade-offs are in Handbook §11.2 \[S13, S14\]. **Confirmed by the owner on 15 Dec 2026** | Handbook §11, former open decision 1 |
| AD-17 | Contributions use DCO sign-off, not a CLA \[S15\] | New |
| AD-18 | Dossiers have two modes. **Public** (the default) removes serial numbers, unique IDs, computer and user names, paths and Bluetooth addresses, zeroes the matching raw buffers, shifts dates by a random offset, then runs a canary check. **Local-full** never leaves the machine | TDD §4.5, PRD FR-305 |
| AD-19 | The corpus lives in `samples/` as reviewable `.json` files, not zips. Maintainers run `verify-dossier`, and CI scans for personal data, before anything is committed | Handbook §2.2 and §7 |
| AD-20 | Intake runs through a GitHub issue form (`device_report.yml`) with an upload field and a required privacy checkbox; required fields only work in public repositories \[S16\]. The app opens a prefilled link in the browser and makes no network call itself | PRD §13 |
| AD-21 | CI is safe for forks: `pull_request`, never `pull_request_target` for untrusted code; read-only default permissions; manual approval for outside contributors’ workflow runs \[S17\]; signing and publishing only in a protected environment on tags | Handbook §5 |
| AD-22 | If PDF export ships, its library needs a licence that suits an open-source project, checked in SP7. QuestPDF’s terms need reading first | Review §5, Handbook §4 |
| AD-23 | The public documents name no personal hardware. The device lab is described by category until the owner adds models | TDD §13.2 |
| AD-24 | Community operations are scoped: about a week to a first response for device reports and bugs, no support SLA, a code of conduct, private vulnerability reporting and a `SECURITY.md` | New |

### Decisions from the owner’s confirmations of 15 Dec 2026 (AD-25, AD-26)

| ID | Decision | Replaces |
| --- | --- | --- |
| AD-25 | Chronicle milestone cards ship in First Light, on the Health screen under the chart: “First light” (first seen), “The first dip” (health crosses 90%), “A recalibration” (a capacity step of 3% or more within 24 hours) and “Worn in” (crosses 80%). Each card is built only from stored evidence, links to the data behind it, and a battery without that evidence shows none. “The long plateau” and the full timeline stay Later, because a stability rule is not defined yet. The live tray glyph moves to 1.0: the MVP keeps a static tray icon with the percentage in its tooltip. Cost: +1.0 week for the cards, −0.5 for the glyph, so the MVP grows by 0.5 | AD-05 in part, §5.1 (Chronicle cards), PRD §9.6 (full timeline in 1.0) |
| AD-26 | The repository is `github.com/RaneKun/battery-monogatari`, owned by the account `RaneKun`. It does not exist yet, so links to it return 404 until it is created. Windows 11 is Tier 1 and Windows 10 22H2 is best effort (Review D1, TDD §1); Windows 7, 8, 8.1 and Server are dropped completely | Handbook §11 (owner name), Review D1 and U1 (confirmation) |

## 2. Contradictions that still exist

**Blocker** means coding can’t start cleanly. **Major** will cause rework. **Minor** is local or cosmetic.

| ID | Severity | Where | The conflict | Resolution |
| --- | --- | --- | --- | --- |
| B-01 | Blocker | PRD §6, FR-206/501/505/801/901 vs TDD §15 | The PRD’s MVP includes insights, the health trend chart, notifications and JSON/CSV export. The TDD’s MVP cut (M0–M4) schedules none of them: they sit in M5/M6 or nowhere | Re-plan around the strict MVP (§6) and the milestones in §8 |
| B-02 | Blocker | Review §1, TDD §15 vs §7 here | About 20 weeks for the MVP and about 37 for 1.0, against a bottom-up 27.8 weeks for a *smaller* MVP plus 42.3 more for 1.0 | Adopt the bottom-up numbers; earlier figures are superseded |
| B-03 | Blocker | TDD §5.3 vs Appendix A | `capacity_point` has an “observed” source but no job writes it, and rollups carry no full-charge capacity. Raw samples are pruned at 14 days, so the health trend would have no data after two weeks | AD-03 |
| B-04 | Blocker | PRD §4 and §10.1, Review §6.4, SP1, SP9 | Energy targets (20 mW; about 0.2 W Eco) are to be measured as battery-gauge discharge deltas, which cannot resolve them | AD-07 and H-01 |
| B-05 | Major | Review D4, TDD §2.2 | A separate collector process, a named pipe and two database files for a solo developer | AD-01 |
| B-06 | Major | Review §5 vs TDD §2.2 | The Review says one writer (the collector); the TDD lets the UI write report imports into `history.db` | AD-01: one process, one writer |
| B-07 | Major | TDD §2.1 vs §4.5 | Probe is an executable only, yet the same code must back the in-app dossier export | AD-10 |
| B-08 | Major | TDD §2.1 vs §4.3 | UPS is listed under Providers.Devices, but a UPS arrives through the battery class | A UPS is a BatteryClass battery. Devices means BLE, controllers and HID only |
| B-09 | Major | TDD §2.1 | Export depends on Reports (the parser) though it only needs the report model | AD-14 |
| B-10 | Major | Review U22, PRD FR-704, TDD §7.2 | Theme packs are “data only” yet may carry fonts, which are binary files parsed by native text code | AD-04: no fonts in packs |
| B-11 | Major | TDD §7.3 vs §8.2 | The theme crossfade captures the window to a bitmap, while §8.2 notes Avalonia’s render-target bitmap is software-rendered and avoided \[S7\] | Cut the crossfade; swap instantly |
| B-12 | Major | TDD §2.3, §5.4, PRD FR-606 vs the Details mockup | Serials are stored only as an HMAC, yet the mockup shows “••••7A41”. Raw report files kept under `imports\` contain the computer name and serials | The UI may show a masked live value that is never persisted. Delete raw reports after parsing unless the user keeps a scrubbed copy |
| B-13 | Major | TDD §14 | Autostart through a scheduled task is claimed to need no elevation, which was never verified | AD-08 |
| B-14 | Major | TDD §13 | The test stack assumed xUnit with Avalonia headless. xunit.v3 4.0 moved to Microsoft Testing Platform v2 and needs a global.json opt-in on .NET 10 \[S5, S9\], and the official headless adapter declares xunit.v3 extensibility 3.2.2 or later \[S6\] | AD-11 |
| B-15 | Major | PRD FR-603 vs Review §8 | The PRD’s MVP report viewer covers all five report sections, while the XML schema is still unknown (TDD §9) | MVP: installed battery, capacity history, parse status |
| B-16 | Major | PRD FR-706 vs Review §8–§9 | The PRD puts effect layers (scanlines, bloom) in the MVP; the Review treats them as a 1.0 quick win after the Skia pipeline exists | MVP: at most a static amber scanline overlay. Shader effects in 1.0 |
| B-17 | Minor | PRD FR-504 vs mockup | Heatmap “hour by weekday” against 3-hour blocks in the mock | 24×7 above 1000 px wide, 3-hour blocks below |
| B-18 | Minor | PRD and TDD vs mockup | “Charge sessions” chart against “Charging energy · 14 days” | Keep both: daily energy bars and a sessions list |
| B-19 | Minor | PRD FR-202, FR-1102 vs mockup | The hero lacks the runtime confidence indicator, and its aria-label omits runtime and health | Update the mockup and the spec together |
| B-20 | Minor | Mockups vs PRD §6 | The mockups show 1.0 features (Devices nav item and strip, heatmap, forecast band, Theme Studio, disagreement panel) | Label the mockups “1.0 target” and derive MVP screens (§6) |
| B-21 | Minor | PRD §8 | Charge-phase bands leave 0.05–0.2 C undefined and overlap Taper | Decision order: Taper, Trickle, Fast, Standard |
| B-22 | Minor | TDD §11.1 | View models are named `DashboardVm` while the naming rules require `DashboardViewModel` | Rename |
| B-23 | Minor | Mockups | Rule IDs (I-01 and so on) appear in the UI | Show category and title; keep IDs internal |
| B-24 | Minor | PRD §4 vs FR-1107 | “Every chart has a data-table alternative” is a metric, but FR-1107 is a 1.0 requirement | MVP: the health chart only |
| B-25 | Minor | PRD §13, TDD §13.2 | Gates require three devices; the lab is a laptop and a desktop with a UPS | MVP gate: two owned devices plus public dossiers from at least three OEMs |

## 3. Likely technical debt

| ID | Where it comes from | Why it becomes debt | Rule that limits it |
| --- | --- | --- | --- |
| TD-01 | General chart framework (TDD §8.1) | Axes, scales, hit-testing, accessibility and DST ticks grow into a library of their own | Four purpose-built renderers on shared primitives. No new chart type without a PRD entry |
| TD-02 | Theme platform (packs, Studio, validator, fonts) | A public file format is a promise to users | Keep the token model internal until Studio ships; version it from day one; no fonts or shaders in packs |
| TD-03 | Two processes, IPC, two databases | Cross-process state, pipe versioning, two migration paths | AD-01. Keep the collector a library so it can move out later |
| TD-04 | Avalonia custom visuals and composition handlers | Render-thread APIs sit at the framework’s sharp edge, and the 12.x line shipped a minor in April, July and November 2026 and patches in between \[S8\] | Hide them behind `IAnimatedSurface`; pin versions; upgrade on a branch with screenshot tests |
| TD-05 | powercfg parsers (XML now, HTML later) | Windows can change the format silently | Corpus fixtures from every build seen; store the parser version with each import; keep unknown elements instead of dropping them |
| TD-06 | `Reading<T>` plumbing everywhere | Ceremony in every view model | Provenance stops at the application layer; view models receive a small `MetricView`; enforce with an architecture test, not an analyzer |
| TD-07 | Insight rules with thresholds | Rule count and tuning grow without bound | Rules are data plus a small evaluator; thresholds live in one file with tests; no prose generation |
| TD-08 | Heuristics: charge phase, charge limit, learned ETA, forecasts | They look authoritative and are often wrong (H-10, H-11) | Feature flag, an “Experimental” label, never in the MVP |
| TD-09 | Voice modes times languages | Multiplies every string | One voice until a translator commits |
| TD-10 | Peripheral providers | Each device family needs hardware to test | One provider per release; no promise without a device in the lab |
| TD-11 | Packaging and updating | Signing, updaters and installers are a permanent chore | Store plus winget. Never hand-roll an updater |
| TD-12 | Accessibility of custom-drawn controls | Retrofitting automation peers costs more than building them | Every custom control ships with a peer and a table fallback |
| TD-13 | Dependency churn: Avalonia 12.x minors, SkiaSharp 3 versus 4, pre-1.0 CsWin32, xunit 4 on MTP | New versions arrive every few weeks | Central package management and lock files; one upgrade day a month; pin pre-1.0 packages exactly; a 7-day cooldown on new releases |
| TD-14 | Time handling (DST, clock jumps) | Bugs appear twice a year | UTC everywhere, `TimeProvider`, banned `DateTime.Now` |
| TD-15 | Single-battery assumptions | UI shortcuts leak into the schema | `BatteryId` on every row from day one; the UI has an “active battery” concept |
| TD-16 | Sleep accounting | Looks simple, is not (H-09) | Store gap events with before and after capacity; never interpolate |
| TD-17 | Expert raw dumps | Structure layouts vary by Windows build | Dump bytes plus parsed fields; the UI never depends on layout |
| TD-18 | Community operations (public issues, Discussions, device reports) | Maintainer time is the scarcest resource, and unanswered reports erode trust | Issue forms that demand the Windows build and a dossier, a first-response target of about a week, no support SLA, a stale-issue policy and good-first-issue labels |
| TD-19 | The public corpus in samples/ | Everything committed stays in git history, so a mistake is public and permanent | verify-dossier plus a CI scan before commit, review by eye, never merge unreviewed attachments, and a takedown note in docs/privacy.md |

## 4. Where real hardware may disagree with the documents

“Likelihood of failing” is my assessment. Every row has a test or a fallback.

| ID | Assumption in the documents | Why it may fail | Likelihood of failing | What to do |
| --- | --- | --- | --- | --- |
| H-01 | Energy budgets (collector 20 mW; Standard about 1 W; Eco about 0.2 W) are verified with battery-gauge discharge A/B tests | Gauge power readings are noisy and remaining capacity moves in coarse steps, so differences of tens of milliwatts vanish into the noise (my assessment) | High | Express budgets as CPU time per hour and wake-ups per second, measured with ETW or Windows Performance Recorder. For watts, use an external USB-C power meter at the charger or long, interleaved on/off runs. Keep the gauge as a sanity check only |
| H-02 | Collector 30 MB or less; UI 150 MB or less | A JIT-compiled .NET process with SQLite and logging usually starts well above 30 MB (my estimate; measure it) | Medium | Re-base for the MVP: app hidden 90 MB or less, window visible 200 MB or less. Revisit with NativeAOT in SP9 |
| H-03 | The app can open battery device interfaces as a standard user | Never verified; a driver or policy could require elevation | Unknown | C0: run Probe from a non-admin Windows account on every device. If it fails, WinRT becomes the primary source on that device |
| H-04 | Cycle count, temperature, manufacture date, serial number | Optional fields. A zero cycle count means “no counter” \[S1\] | High (documented) | “Not reported” states. Never plot zeros |
| H-05 | Unit detection between mAh and mWh | Microsoft’s hint that values below about 4,400 are probably mAh is a rule of thumb \[S2\] and can misread small mWh packs or large mAh packs | Medium | Convert only with a known design voltage. Otherwise flag `UnitsAmbiguous` and show health only when both values share units |
| H-06 | Charge power and time to full | Some batteries report only discharge rates \[S3\] | High (documented) | Fall back to capacity changes over windows of 5–10 minutes; hide the value when it is unreliable |
| H-07 | Power derived from capacity changes | Remaining capacity changes in coarse steps (my assessment) | Medium | Minimum windows and a confidence label |
| H-08 | Health % is always meaningful | Full-charge capacity can exceed design, jumps at gauge relearns and may behave differently under OEM charge limits (my assessment) | Medium | Show “100%+ (calibrating)”. In C0, toggle the laptop’s OEM charge-limit mode and record what each field does |
| H-09 | Continuous history | During sleep or Modern Standby the collector can’t sample, so sleep drain is visible only as a before and after difference | High | AD-13 |
| H-10 | Charge phase and learned time-to-full | Net battery power depends on system load and charger wattage, so the same percentage can show very different power (my assessment) | High | Later. Never ship without a load proxy |
| H-11 | Charge-limit detection | “Plugged in, not charging” also happens with low-wattage chargers, thermal throttling and calibration | Medium | Inferred label, exclusion rules, Later |
| H-12 | Bluetooth batteries | The documented path covers BLE devices that expose the Battery Service \[S4\]; many headsets report differently (my assessment) | Medium | SP4 before any promise. Ship BLE only |
| H-13 | UPS through the battery class | Not verified for a given model, and vendor software may own the HID device | Unknown | SP5 on the real UPS |
| H-14 | The tray icon as a main surface | Windows 11 can hide tray icons in overflow, and 16 px glyphs are cramped | High | Treat it as a bonus. The window carries the experience |
| H-15 | Autostart | Policy, user toggles and Windows’ startup settings can disable it; scheduled-task privilege is unverified | Medium | AD-08. Show collector status in the app |
| H-16 | Overlay widget | It can’t draw over exclusive full-screen games, and anti-cheat software may object to overlays (my assessment) | Medium | Later. Desktop only, hidden while a full-screen app runs |
| H-17 | Shader effects | Runtime shaders on software-rendered fallbacks (remote desktop, VMs, old GPUs) can be CPU-heavy | Medium | Probe the renderer at start and disable effects on software rendering |
| H-18 | The powercfg report as the backfill source | It fails or is empty without a battery or under policy, and the command reference describes the XML option but not its schema \[S10\] | Medium | Handle exit codes; fall back to observed-only history; corpus tests |
| H-19 | ARM64 support | Battery drivers and fields differ on ARM laptops | Medium | 1.0 validation on a real device |
| H-20 | “CI is green” means it works | GitHub runners have no battery, so tests prove parsing and logic, not hardware behaviour | Certain | Replay fixtures, a manual device matrix before every release and the public dossier corpus |
| H-21 | Time | Clock jumps, DST and resume bursts | High | UTC storage, `TimeProvider`, gap events |
| H-22 | Power loss at 0% | A hard power-off can interrupt a write | Medium | WAL, `synchronous=NORMAL`, flush on the critical-battery event. Accept losing the last seconds, never the file |
| H-23 | Battery identity | Missing serials hide battery replacements, and two identical batteries look the same | Medium | AD-12 |
| H-24 | Community-submitted dossiers are reliable | They come from unknown devices, can contain mistakes or tampering, and may still hold personal data despite redaction | Medium | Treat them as untrusted input: schema validation, size limits, canary and pattern scans, review by a maintainer, and record each fixture’s origin |

## 5. What to cut if this is a solo project

### 5.1 Cut from the MVP (they return in 1.0)

Insight engine and rules 1–12. Devices screen and dashboard strip. BLE batteries and UPS polish. Multi-battery UI. WinRT provider and disagreement badges. Report viewer sections beyond capacity history. Four extra themes. The shader effect layer. Eco and Cinematic render tiers. Heatmap, sessions, equivalent cycles and forecast bands. Windows toasts. Share card. The live tray glyph. HTML export. Database export and import. MSIX, Store and winget. ARM64 and Windows 10 validation. Japanese. The deep accessibility pass.

### 5.2 Defer past 1.0 (decide from real feedback)

Chronicle full timeline, overlay widget, Theme Studio, theme pack import and export, voice modes, learned time-to-full, charge-phase and charge-limit inference, a separate collector process, extra rollup tiers, report comparison, HTML report import, PDF export, auto-update, WMI and SMBIOS providers, game controllers, classic Bluetooth headsets, per-app energy (SRUM), OEM adapters, Windows 11 Widgets, game and app attribution.

### 5.3 Do not build

Cell-level data, firmware versions, raw ACPI evaluation, USB power banks and phones, the “charging efficiency” chart, custom fonts inside theme packs, the window-bitmap crossfade, HID batteries, a hand-rolled updater and a general chart framework.

### 5.4 Simplify

One process, one database, two retention tiers, x64 only, English only, a portable ZIP, one voice, a single-battery UI, an instant theme swap, tray tooltips instead of toasts, and purpose-built charts.

### 5.5 If the schedule slips: the cut order inside the MVP

1. First-run polish. 2. The dashboard sparkline. 3. Extra diagnostics on Details. 4. The report viewer UI (keep the backfill and show only the health chart). 5. The second render tier. 6. The Chronicle milestone cards, last of all because they carry the product’s identity. The live tray glyph is already deferred to 1.0 (AD-25). **Never cut:** provenance, the BatteryClass and PowerStatus providers, the collector with gap handling, the health chart, the hero and the token engine.

## 6. The strict MVP: First Light

### 6.1 Promise

“Open it, see how your battery is doing right now, see how it has aged since Windows was installed, and trust every number.”

### 6.2 In scope: 26 features, 27.8 focused weeks

| Area | Feature | Weeks |
| --- | --- | --- |
| Data | Repo foundations: CI, build props, analyzers, test infrastructure, architecture tests | 1.0 |
| Data | PowerStatus provider and power notifications | 0.5 |
| Data | BatteryClass provider (SetupDi, IOCTL wait loop, hot-plug) | 2.5 |
| Data | Provenance model, reconciliation flags, unit normalisation | 1.3 |
| Data | Battery identity and replacement detection | 0.5 |
| Memory | In-process collector, SQLite, raw plus hourly retention | 2.0 |
| Memory | Gap handling and sleep-drain accounting | 0.7 |
| Memory | Observed capacity-point job (weekly median) | 0.5 |
| Reports | powercfg XML generate, parse and capacity backfill | 2.0 |
| Reports | Report viewer lite (installed battery, capacity history, parse status) and privacy scrub | 1.0 |
| Face | App shell, navigation, design primitives | 1.5 |
| Face | Hero ring (Skia custom visual, state-reactive) | 2.0 |
| Face | Render policy (Static and Standard) and render clock | 0.7 |
| Face | Runtime estimate (smoothed power, OS blend, confidence) | 0.7 |
| Face | Dashboard 24 h sparkline | 0.5 |
| Face | Details screen (class chips, “Not reported”, diagnostics) | 1.0 |
| Face | Health trend chart (design line, 80% reference, imported versus observed) | 1.0 |
| Face | Chronicle milestone cards (first seen, health crossing 90% and 80%, capacity steps), each linked to its data | 1.0 |
| Face | Theme token engine, one built-in theme, contrast check | 1.5 |
| Face | Tray icon (static, with the percentage in its tooltip), autostart, single instance, settings | 1.0 |
| Face | First-run flow (scan, report, “Story so far”) | 0.7 |
| Face | Accessibility baseline (keyboard, focus, reduced motion, hero label) | 0.7 |
| Ship | Device dossier (Public mode), redaction preview, verify command, Submit-a-report flow, Probe CLI and JSON export | 1.7 |
| Ship | Public project kit: licence and notices, issue forms, Discussions, contribution, security and trademark policies, fork-safe CI | 1.0 |
| Ship | About screen: licences, version, repository links | 0.3 |
| Ship | Portable ZIP release (x64) and English localisation framework | 0.5 |

### 6.3 Screens, derived from the mockups

Navigation has five items: Dashboard, Details, Health, Reports, Settings.

| Mockup | MVP version |
| --- | --- |
| Main Dashboard | Hero ring, verdict card, runtime, power draw, 24 h sparkline, collector status. No Devices strip, no insight cards |
| Battery Details | Grouped table with class chips and “Not reported” states, provider health, “Export device dossier”. No disagreement panel |
| Analytics | One chart, Health evolution: design line, 80% reference, imported versus observed segments. No forecast band, sessions or heatmap. Chronicle milestone cards sit under the chart |
| Battery Report Viewer | Generate or import XML, installed battery, capacity history, parse status. No recent usage, usage history or estimates |
| Theme Studio | Not in the MVP. Settings holds autostart, render policy and export |
| Share Device Report (new) | A preview of exactly what will be shared and the list of removed fields, with Save file and Open GitHub form buttons. Public mode is the default |
| About (new) | Licence, version, links to the repository, issues and Discussions, and third-party notices |

### 6.4 Acceptance criteria

1. On a laptop, as a standard user, the app shows percent, state and power within 3 s of launch, plus voltage when the battery reports it.
2. Every value can show its source and class; absent fields read “Not reported by this battery”.
3. First run draws the health history from a generated powercfg XML report in 30 s or less, with no admin prompt.
4. With the window closed the collector keeps recording; after sleep and resume the charts show a gap, not a line across it.
5. The health chart shows the design line, the 80% reference and imported versus observed segments.
6. With the window hidden there are no animation timers, and average CPU stays within the budget below.
7. Keyboard-only navigation works with a visible focus ring, reduced motion is honoured, and the hero has a screen-reader label with state, runtime and health.
8. JSON export works. The device dossier defaults to Public mode, previews exactly what will be shared and passes the canary check.
9. A 72-hour soak on two devices ends with no crash and a clean database integrity check.
10. The portable ZIP runs from any folder without admin rights, and the README says where data lives.
11. From the app, a user can open the GitHub Device Report form with the model and Windows build prefilled and attach the dossier. The app itself makes no network request, and the README, LICENSE and NOTICE files are present.
12. The Health screen shows Chronicle milestone cards built only from stored evidence (first seen, health crossing 90% and 80%, capacity steps). Each card links to the data behind it, and a battery without that evidence shows none.

### 6.5 Re-based budgets

Proposals to validate in SP1 and SP9.

| Measure | Target | How measured |
| --- | --- | --- |
| Cold start to first paint | 2.5 s or less on the reference laptop | Stopwatch and profiler |
| Window hidden | Average CPU 0.3% or less and at most one wake-up per second | ETW or Windows Performance Recorder |
| Working set | Hidden 90 MB or less; visible 200 MB or less | Process counters |
| Database growth | 10 MB or less per year | File size after a simulated year |
| Stability | 72 hours on two devices without a crash | Soak script and logs |

### 6.6 Fallbacks and kill criteria

- If the BatteryClass provider can’t be opened as a standard user on a target device, WinRT becomes the primary source there, with fewer fields and a visible badge.
- If the powercfg XML schema proves unusable in the first week of C3, ship observed-only history and move the instant backfill to 1.0 alongside HTML import.
- If Avalonia fails the SP1 gate, switch to WPF before C4 starts. The core libraries are UI-independent, so only the shell and the hero change.

## 7. Every feature, ranked

Effort is focused weeks for one developer including tests. Impact is 1–5 (user and product value). Risk is 1–5 (hardware variance, unknowns, reliance on undocumented behaviour). In the three rank columns **#1 means the most effort, the highest impact or the highest risk**, and ties share a rank. The value rank sorts by priority score = 10 × impact ÷ (effort × (0.75 + 0.25 × risk)), so rank 1 is the best ratio. All three ratings are my judgement.

| Plan | Features | Focused weeks |
| --- | --- | --- |
| MVP (strict) | 26 | 27.8 |
| MVP integration and hardening buffer (about 25%) | n/a | about 7 |
| 1.0 additions | 29 | 42.3 |
| 1.0 buffer (about 25%) | n/a | about 11 |
| Later | 20 | 75.0 |
| Cut | 3 | 6.0 (never scheduled) |

That is about 88 focused weeks to 1.0 for one full-time developer, against the 37 weeks quoted earlier.

**How to read the ranking.** Value rank sequences work inside a plan; it does not decide membership. The BatteryClass provider is 47th on the ratio but everything depends on it. Cheap features marked Later still rank high (the Chronicle timeline, rollups); they wait for their dependencies, not for their value.

| Value rank | Feature | Plan | Effort (weeks, rank) | Impact (rank) | Risk (rank) |
| --- | --- | --- | --- | --- | --- |
| 1 | About screen: licences, version, repository links | MVP | 0.3 (#78) | 3 (#32) | 1 (#70) |
| 2 | PowerStatus provider and power notifications | MVP | 0.5 (#71) | 4 (#10) | 1 (#70) |
| 3 | Observed capacity-point job (weekly median) | MVP | 0.5 (#71) | 4 (#10) | 2 (#45) |
| 4 | Portable ZIP release (x64) and English localisation framework | MVP | 0.5 (#71) | 3 (#32) | 1 (#70) |
| 5 | First-run flow (scan, report, Story so far) | MVP | 0.7 (#62) | 5 (#1) | 2 (#45) |
| 6 | Dashboard 24 h sparkline | MVP | 0.5 (#71) | 3 (#32) | 2 (#45) |
| 6 | Release provenance: SBOM and build attestations | 1.0 | 0.5 (#71) | 3 (#32) | 2 (#45) |
| 8 | Runtime estimate (smoothed power, OS blend, confidence) | MVP | 0.7 (#62) | 4 (#10) | 2 (#45) |
| 8 | Accessibility baseline (keyboard, focus, reduced motion, hero label) | MVP | 0.7 (#62) | 4 (#10) | 2 (#45) |
| 8 | Device compatibility list generated from the public corpus | 1.0 | 0.7 (#62) | 4 (#10) | 2 (#45) |
| 11 | Battery identity and replacement detection | MVP | 0.5 (#71) | 3 (#32) | 3 (#23) |
| 11 | Details screen (class chips, Not reported, diagnostics) | MVP | 1 (#50) | 4 (#10) | 1 (#70) |
| 11 | Health trend chart (design line, 80% reference, imported vs observed) | MVP | 1 (#50) | 5 (#1) | 2 (#45) |
| 11 | PNG share card | 1.0 | 1 (#50) | 4 (#10) | 1 (#70) |
| 15 | Gap handling and sleep-drain accounting | MVP | 0.7 (#62) | 4 (#10) | 3 (#23) |
| 15 | Render policy (Static and Standard) and render clock | MVP | 0.7 (#62) | 4 (#10) | 3 (#23) |
| 17 | Equivalent cycles and deep-discharge counts | 1.0 | 0.7 (#62) | 3 (#32) | 2 (#45) |
| 17 | Windows 10 22H2 validation | 1.0 | 0.7 (#62) | 3 (#32) | 2 (#45) |
| 19 | Report viewer lite (installed battery, capacity history, parse status) and privacy scrub | MVP | 1 (#50) | 4 (#10) | 2 (#45) |
| 19 | Public project kit: licence and notices, issue forms, Discussions, contribution, security and trademark policies, fork-safe CI | MVP | 1 (#50) | 4 (#10) | 2 (#45) |
| 19 | Live tray glyph (percentage drawn into the tray icon) | 1.0 | 0.5 (#71) | 2 (#64) | 2 (#45) |
| 22 | Repo foundations: CI, build props, analyzers, test infra, architecture tests | MVP | 1 (#50) | 3 (#32) | 1 (#70) |
| 22 | Chronicle milestone cards | MVP | 1 (#50) | 3 (#32) | 1 (#70) |
| 24 | Database export, import, delete-all | 1.0 | 0.7 (#62) | 2 (#64) | 1 (#70) |
| 25 | Render tiers Eco and Cinematic, Battery Saver integration | 1.0 | 1 (#50) | 4 (#10) | 3 (#23) |
| 25 | Tray icon (static, percentage in the tooltip), autostart, single instance, settings | MVP | 1 (#50) | 4 (#10) | 3 (#23) |
| 27 | Chart interactions (crosshair, tooltips, keyboard stepping) | 1.0 | 1 (#50) | 3 (#32) | 2 (#45) |
| 27 | Usage heatmap | 1.0 | 1 (#50) | 3 (#32) | 2 (#45) |
| 29 | Theme token engine, one built-in theme, contrast check | MVP | 1.5 (#36) | 5 (#1) | 3 (#23) |
| 30 | App shell, navigation, design primitives | MVP | 1.5 (#36) | 4 (#10) | 2 (#45) |
| 30 | Insight engine with evidence UI (5 rules) | 1.0 | 1.5 (#36) | 4 (#10) | 2 (#45) |
| 32 | Provenance model, reconciliation flags, unit normalisation | MVP | 1.3 (#49) | 4 (#10) | 3 (#23) |
| 33 | In-process collector, SQLite, raw plus hourly retention | MVP | 2 (#19) | 5 (#1) | 2 (#45) |
| 33 | Four more built-in themes | 1.0 | 1.5 (#36) | 3 (#32) | 1 (#70) |
| 35 | Device dossier (public mode), redaction preview, verify command, report flow, Probe CLI and JSON export | MVP | 1.7 (#35) | 5 (#1) | 3 (#23) |
| 36 | USB UPS validation and polish | 1.0 | 1 (#50) | 3 (#32) | 4 (#7) |
| 37 | powercfg XML generate, parse and capacity backfill | MVP | 2 (#19) | 5 (#1) | 3 (#23) |
| 37 | Hero ring (Skia custom visual, state-reactive) | MVP | 2 (#19) | 5 (#1) | 3 (#23) |
| 39 | WinRT provider and disagreement badges | 1.0 | 1.5 (#36) | 3 (#32) | 2 (#45) |
| 39 | Japanese localisation | 1.0 | 1.5 (#36) | 3 (#32) | 2 (#45) |
| 41 | Insight rules 6 to 12 | 1.0 | 1.5 (#36) | 3 (#32) | 3 (#23) |
| 41 | Multi-battery UI (aggregate and per battery) | 1.0 | 1.5 (#36) | 3 (#32) | 3 (#23) |
| 41 | Report viewer: recent usage, usage history, estimates | 1.0 | 1.5 (#36) | 3 (#32) | 3 (#23) |
| 41 | ARM64 validation | 1.0 | 1.5 (#36) | 3 (#32) | 3 (#23) |
| 41 | Chronicle full timeline | Later | 3 (#8) | 5 (#1) | 2 (#45) |
| 46 | Voice modes, quiet hours, thresholds | Later | 2 (#19) | 3 (#32) | 2 (#45) |
| 47 | BatteryClass provider (SetupDi, IOCTL wait loop, hot-plug) | MVP | 2.5 (#14) | 5 (#1) | 4 (#7) |
| 47 | Scanline and bloom effect layer (SkSL, with fallback) | 1.0 | 2 (#19) | 4 (#10) | 4 (#7) |
| 47 | Windows toast notifications (basic) | 1.0 | 1.5 (#36) | 3 (#32) | 4 (#7) |
| 50 | MSIX, Store and winget | 1.0 | 2.5 (#14) | 4 (#10) | 3 (#23) |
| 50 | Rollups beyond hourly (5-minute, daily) | Later | 1.5 (#36) | 2 (#64) | 2 (#45) |
| 52 | Session detection and sessions chart | 1.0 | 2 (#19) | 3 (#32) | 3 (#23) |
| 53 | HTML report export | 1.0 | 2.5 (#14) | 3 (#32) | 2 (#45) |
| 54 | Devices screen and dashboard strip | 1.0 | 1.5 (#36) | 2 (#64) | 3 (#23) |
| 55 | BLE battery devices | 1.0 | 2 (#19) | 3 (#32) | 4 (#7) |
| 56 | Compare reports over time | Later | 2 (#19) | 2 (#64) | 2 (#45) |
| 57 | Accessibility deep pass (UIA peers, chart tables, 200% text) | 1.0 | 3 (#8) | 4 (#10) | 4 (#7) |
| 57 | Desktop overlay widget | Later | 3 (#8) | 4 (#10) | 4 (#7) |
| 59 | Classic Bluetooth headset batteries | Later | 2 (#19) | 3 (#32) | 5 (#1) |
| 60 | Forecast bands (gated) | 1.0 | 2.5 (#14) | 3 (#32) | 4 (#7) |
| 61 | Expert panels (raw structures, device tree, drivers) | 1.0 | 2 (#19) | 2 (#64) | 3 (#23) |
| 61 | Separate collector process and IPC | Later | 2 (#19) | 2 (#64) | 3 (#23) |
| 61 | Game controller batteries | Later | 2 (#19) | 2 (#64) | 3 (#23) |
| 64 | Theme pack import and export with validator | Later | 3 (#8) | 3 (#32) | 4 (#7) |
| 64 | Charge curve and learned time-to-full | Later | 3 (#8) | 3 (#32) | 4 (#7) |
| 64 | Charge phase, charge-limit and high-load inference | Later | 2 (#19) | 2 (#64) | 4 (#7) |
| 64 | Auto-update for direct downloads | Later | 3 (#8) | 3 (#32) | 4 (#7) |
| 64 | Theme crossfade via window bitmap | Cut | 2 (#19) | 2 (#64) | 4 (#7) |
| 69 | Custom fonts inside theme packs | Cut | 2 (#19) | 2 (#64) | 5 (#1) |
| 70 | Theme Studio editor | Later | 6 (#4) | 4 (#10) | 3 (#23) |
| 71 | HTML report import | Later | 4 (#6) | 2 (#64) | 4 (#7) |
| 71 | PDF export | Later | 4 (#6) | 2 (#64) | 4 (#7) |
| 71 | HID battery devices | Cut | 2 (#19) | 1 (#77) | 4 (#7) |
| 74 | WMI and SMBIOS providers | Later | 2.5 (#14) | 1 (#77) | 3 (#23) |
| 75 | Per-app energy (SRUM) | Later | 8 (#1) | 4 (#10) | 5 (#1) |
| 75 | Game and app attribution | Later | 6 (#4) | 3 (#32) | 5 (#1) |
| 77 | OEM adapters | Later | 8 (#1) | 3 (#32) | 5 (#1) |
| 77 | Windows 11 Widgets | Later | 8 (#1) | 3 (#32) | 5 (#1) |

**The extremes.** Most effort: per-app energy, OEM adapters and Widgets (8 weeks each), then Theme Studio and game attribution (6). Highest impact (5): the health trend chart, first-run flow, theme engine, collector, powercfg backfill, hero, BatteryClass provider, the public-mode device dossier and the Chronicle timeline. Highest risk (5): classic Bluetooth headsets, per-app energy, OEM adapters, Widgets, game attribution and custom fonts in packs. Best ratios: the About screen, PowerStatus, the capacity-point job, the portable ZIP, the first-run flow, the sparkline and the runtime estimate.

## 8. The first coding milestone and the plan

### 8.1 First milestone: C0 “Truth Probe” (6.7 focused weeks)

**Why this first.** What remains risky is data risk: what real batteries report, whether a standard user can read it, and what the powercfg XML looks like. The UI and the analytics are only worth building once those are known, and the Probe is the cheapest way to know.

**Scope**

1. **Repo foundations (1.0 week).** Repository, `global.json`, the `Directory.*` files, analyzers, `Monogatari.slnx`, Core, the architecture-test project, CI (build, format, test, vulnerability audit) and the test-stack choice (AD-11).
2. **PowerStatus provider (0.5).** `GetSystemPowerStatus` and power-setting notifications.
3. **BatteryClass read path (2.5).** CsWin32 declarations, SetupDi enumeration, opening the device, the tag, every information level with per-level error handling, the blocking status loop and hot-plug \[S1, S3\].
4. **Dossier and Probe (1.7).** `Monogatari.Diagnostics` and `Monogatari.Probe`: raw buffers in hex, parsed values, the WinRT report, power status, the powercfg XML and HTML reports, OS build, locale and architecture. Public mode strips personal fields, zeroes the matching raw buffers, shifts dates and runs the canary check; `verify-dossier` re-checks a file; the app shows a preview and opens a prefilled Device Report link.
5. **Public project kit (1.0).** `LICENSE`, `NOTICE`, `TRADEMARKS.md`, `README`, `CONTRIBUTING` with DCO, `CODE_OF_CONDUCT`, `SECURITY`, issue forms, Discussions categories, labels, branch and fork-workflow settings, and the fixtures scan in CI.
6. **Experiments on your hardware.** Run as a standard user. Record the laptop on AC, on battery and charging. Toggle the OEM charge-limit mode. Take a first look at the desktop UPS.

**Exit criteria** (all must be true)

- Probe runs as a standard user on at least two devices and writes dossiers in Public mode.
- Every public dossier passes `verify-dossier` and the canary check, and you have read at least one of them end to end before anything is posted.
- A written field-availability table per device replaces the assumptions in Review §4.3: cycle count, temperature, manufacture date, serial, charging rate, units.
- A real powercfg XML report is committed (scrubbed) with notes on its structure. It feeds C3.
- The BatteryClass read path is covered by replay tests built from the dossiers, and CI is green on x64 and compiles for ARM64.
- Decision records exist for standard-user access (H-03), unit handling (H-05), charge-limit behaviour (H-08), the test-stack pairing (AD-11) and the public repository and licence (ADR-0004).
- The public project kit is live: Apache-2.0 licence in place (confirmed 15 Dec 2026), issue forms working, branch rules and fork-workflow approval switched on.
- Tag v0.0.1 “Public Probe” and open the first Device Report issues.

### 8.2 The plan to First Light

| Milestone | Scope | Weeks | Exit criteria |
| --- | --- | --- | --- |
| C0 Truth Probe | As above | 6.7 | As above |
| SP1 Renderer gate | Avalonia against WPF: hero ring, one chart, one theme; CPU time, wake-ups, memory, cold start, a Narrator check | 1.0 | Gate G1: UI stack confirmed or switched |
| C1 Truth | Provenance, reconciliation flags, unit normalisation, identity and replacement detection | 1.8 | Fixtures from C0 pass; flags visible in Probe output |
| C2 Memory | In-process collector, SQLite schema and retention, gap handling, observed capacity-point job | 3.2 | 72-hour soak on the laptop; database and CPU budgets met |
| C3 Reports | powercfg XML generate and parse, backfill, viewer lite, privacy scrub | 3.0 | The corpus of real reports parses; first-run backfill in 30 s or less |
| C4 Face | Shell, hero, render policy, runtime estimate, sparkline, details, health chart, theme engine with one theme, static tray icon, autostart, settings, Chronicle milestone cards, first-run flow, accessibility baseline | 12.3 | Acceptance criteria 1–7 and 12 |
| C5 Ship | Portable ZIP and CI release, About screen, localisation framework, README, soak on two devices | 0.8 | Acceptance criteria 8–11 |
| Buffer | Integration and hardening across milestones | about 7 | n/a |

That is 28.8 weeks of work plus about 7 of buffer. Gates: **G1** after SP1 (UI stack), **G2** after C0 (data model and standard-user access), **G3** in the first week of C3 (is the XML schema usable?), **G4** before 1.0 (forecasts and packaging).

### 8.3 Calendar reality

At 40 focused hours a week that is roughly 8 months. At 15–20 hours a week it is roughly 16–22 months, and longer if C# and Avalonia are new to you (add 25–40%). If that is too long, the honest shortcut is not to cut First Light but to ship the C0 Public Probe first: about seven weeks of work that doubles as your public launch and gives you real device data and the report corpus that de-risks everything after it.

## 9. Sources

Opened while writing this audit or the earlier review.

- &#91;S1\] BATTERY\_INFORMATION — https://learn.microsoft.com/en-us/windows/win32/power/battery-information-str
- &#91;S2\] BatteryReport.FullChargeCapacityInMilliwattHours — https://learn.microsoft.com/en-us/uwp/api/windows.devices.power.batteryreport.fullchargecapacityinmilliwatthours
- &#91;S3\] BATTERY\_STATUS — https://learn.microsoft.com/en-us/windows/win32/Power/battery-status-str
- &#91;S4\] GattServiceUuids class — https://learn.microsoft.com/en-us/uwp/api/windows.devices.bluetooth.genericattributeprofile.gattserviceuuids
- &#91;S5\] xUnit.net Core Framework v3 4.0.0 release notes — https://xunit.net/releases/v3/4.0.0
- &#91;S6\] Avalonia.Headless.XUnit on NuGet — https://www.nuget.org/packages/Avalonia.Headless.XUnit
- &#91;S7\] Avalonia custom rendering — https://docs.avaloniaui.net/docs/graphics-animation/custom-rendering
- &#91;S8\] What’s new in Avalonia 12.2 — https://avaloniaui.net/blog/release-12-2
- &#91;S9\] Testing with dotnet test (MTP mode) — https://learn.microsoft.com/en-us/dotnet/core/testing/unit-testing-with-dotnet-test
- &#91;S10\] powercfg command-line options — https://learn.microsoft.com/en-us/windows-hardware/design/device-experiences/powercfg-command-line-options
- &#91;S11\] CIM\_Battery class — https://learn.microsoft.com/en-us/windows/win32/cimwin32prov/cim-battery
- &#91;S12\] Avalonia security incident update — https://avaloniaui.net/blog/security-incident-oct26

Added in revision 2:

- &#91;S13\] Licenses overview (MIT, Apache-2.0, GPL-3.0) — https://choosealicense.com/licenses/
- &#91;S14\] Apache License v2.0 and GPL compatibility — https://apache.org/licenses/GPL-compatibility.html
- &#91;S15\] Developer Certificate of Origin (Linux Foundation guidance) — https://bestpractices.linuxfoundation.org/ip/contribution-mechanisms-dco.html
- &#91;S16\] Syntax for GitHub’s form schema — https://docs.github.com/en/communities/using-templates-to-encourage-useful-issues-and-pull-requests/syntax-for-githubs-form-schema
- &#91;S17\] Approving workflow runs from forks — https://docs.github.com/en/actions/how-tos/manage-workflow-runs/approve-runs-from-forks
