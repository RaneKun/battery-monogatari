# Battery Monogatari — Technical Design Document

*Prepared for Rane Kun · 29 Nov 2026 · TDD v0.1 (draft for review) · Implements the PRD; decisions D1–D10 come from the Specification Review*

**Revision 2 · 3 Dec 2026.** The repository is public from day one on GitHub. This revision changes how dossiers are redacted (§4.5 and the new §17), generalises the device lab (§13.2), extends the threat model (§12.2) and adds §17 on the public repository and community pipeline. Where this document conflicts with the Final Architectural Audit, the audit wins.

**Revision 3 · 15 Dec 2026.** The owner confirmed Apache-2.0 (§17.5) and the repository `github.com/RaneKun/battery-monogatari`, which does not exist yet. The Chronicle milestone cards are back in the MVP (new §6.4) and the live tray glyph moves to 1.0 (§11.4); see audit AD-25 and AD-26. Where this document conflicts with the Final Architectural Audit, the audit still wins.

## 1. Purpose, scope and decisions in force

This document says how to build what the PRD specifies. It is written for one developer plus reviewers, so it favours explicit rules over open options. Source tags \[S#\] use the Review’s numbering; SP# are the spikes in Review §10.

| Area | Decision |
| --- | --- |
| Platform | Windows 11 24H2 or later (Tier 1, x64 and ARM64); Windows 11 22H2/23H2 and Windows 10 22H2 on x64 best effort \[S14\]; no Windows 7, 8, 8.1 or Server |
| Runtime | .NET 10 LTS, C# 14 \[S2\] |
| UI | Avalonia 12.x with MVVM and compiled bindings; WPF is the fallback if SP1 fails \[S12\] |
| Data | Battery-class provider first, WinRT and power-status fallbacks, provenance on every value |
| History | Headless collector process, SQLite (WAL), retention with rollups |
| Reports | `powercfg /batteryreport /xml` first, HTML import second \[S3\] |
| Rendering | In-house Skia chart kit drives screen, SVG, PDF and PNG; render-policy tiers |
| Safety | No kernel drivers, no elevation, local-only data, data-only theme packs |
| IP | Original names and assets; no franchise material |

## 2. Solution structure and process model

### 2.1 Projects

```
Monogatari.sln
├─ src/
│  ├─ Monogatari.Core               net10.0   models, units, provenance, metric definitions
│  ├─ Monogatari.Analytics          net10.0   pure, deterministic algorithms
│  ├─ Monogatari.Themes             net10.0   token model, validation, built-in themes
│  ├─ Monogatari.Charts             net10.0   chart kit, hero renderer, effects (SkiaSharp)
│  ├─ Monogatari.Reports            net10.0   report model, XML and HTML parsers
│  ├─ Monogatari.Export             net10.0   JSON, CSV, HTML, PDF, PNG renderers
│  ├─ Monogatari.Storage            net10.0   SQLite schema, migrations, queries, rollups
│  ├─ Monogatari.Providers.Windows  net10.0-windows10.0.19041.0   battery class, WinRT, power status, WMI, SMBIOS
│  ├─ Monogatari.Providers.Devices  net10.0-windows10.0.19041.0   BLE, controllers, HID, UPS
│  ├─ Monogatari.Collector          headless WinExe   providers + storage + rollup jobs
│  ├─ Monogatari.App                Avalonia WinExe   views, view models, shell, tray, overlay
│  └─ Monogatari.Probe              console           device dossier tool
└─ tests/   one test project per library, plus provider replay tests and App headless tests
```

**Dependency rules**, enforced by an architecture test. Core depends on nothing. Analytics, Themes, Reports and Storage depend on Core only. Charts depends on Core and SkiaSharp. Export depends on Core, Charts, Themes and Reports. Providers depend on Core and Windows interop. Collector depends on Providers, Storage, Analytics and Core. App may depend on everything; nothing depends on App. Every library except the providers must build as plain `net10.0`, so their tests run anywhere.

### 2.2 Processes

| Process | Role | Lifetime |
| --- | --- | --- |
| Monogatari.Collector | Sole writer of samples, sessions, events and rollups; runs the rollup jobs | Per-user autostart at logon; single instance; no admin rights |
| Monogatari.App | The UI. Subscribes to providers directly for live data, reads history read-only, writes only settings, themes, insight state and report imports | Started by the user; single instance |

They coordinate through SQLite in WAL mode and a small named pipe (`Ping`, `GetStatus`, `ReloadSettings`, `FlushNow`). If the UI is open and the collector is not, the UI shows a banner and can start it.

### 2.3 Files

Data lives in `%LOCALAPPDATA%\Monogatari\`: `history.db` (collector writes), `app.db` (UI writes), `settings.json`, `logs\`, `imports\` and `themes\`. Portable mode uses a `data\` folder next to the executable when a `portable.flag` file exists. Two database files mean each process has one writer and no cross-process write contention. Report imports are the one UI write into `history.db`, using short `BEGIN IMMEDIATE` transactions with a busy timeout.

## 3. Platform, toolchain and conventions

- **Target frameworks.** Libraries on `net10.0`. Windows-bound projects on `net10.0-windows10.0.19041.0` (Windows SDK projections for WinRT). Runtime identifiers `win-x64` and `win-arm64`.
- **Language.** C# 14, nullable enabled, warnings as errors, Roslyn analyzers and an `.editorconfig`.
- **Packages.** Central Package Management, `packages.lock.json` with locked restore in CI, package-source mapping, NuGet signature validation and an SBOM per build. Pin Avalonia and SkiaSharp together and upgrade them deliberately \[S12, S13\].
- **Publishing.** ReadyToRun with trimming for the UI; evaluate NativeAOT for the collector (SP9); self-contained folder builds for x64 and ARM64.
- **Versioning.** SemVer for the app; independent schema versions for the database, theme packs, JSON export and report model.
- **Composition.** `Microsoft.Extensions.DependencyInjection` and `Microsoft.Extensions.Logging`; no static singletons outside the composition root.
- **Logging.** Rolling local files, no network sinks, serial numbers and paths scrubbed.

## 4. Battery Provider Layer

### 4.1 Contract and data model

```csharp
public enum Availability { Available, NotReported, Unsupported, Failed, Stale }
public enum SourceKind { BatteryClass, WinRt, PowerStatus, Wmi, Smbios, ReportSnapshot, Derived, Peripheral }

public readonly record struct Provenance(SourceKind Source, string Detail, DateTimeOffset At);
public readonly record struct Reading<T>(T? Value, Availability Availability, Provenance Provenance);

public sealed record BatterySample(
    BatteryId Id, DateTimeOffset At, PowerState State,
    Reading<long> RemainingMwh, Reading<long> FullChargeMwh,
    Reading<int> VoltageMv, Reading<int> RateMw,
    Reading<int> CycleCount, Reading<double> TemperatureC);

public interface IBatteryProvider
{
    string Key { get; }
    ProviderCapabilities Capabilities { get; }
    ValueTask<IReadOnlyList<BatteryDescriptor>> DiscoverAsync(CancellationToken ct);
    ValueTask<BatteryStatic> ReadStaticAsync(BatteryId id, CancellationToken ct);
    IAsyncEnumerable<BatterySample> WatchAsync(BatteryId id, WatchOptions options, CancellationToken ct);
}
```

Rules: no exception crosses a provider boundary for an expected failure (it becomes `Availability.Failed` plus a diagnostic); readings are immutable; units are normalised at the provider edge while the raw values are kept for the Probe tool.

### 4.2 Battery-class provider (primary)

1. **Enumerate** battery device interfaces with SetupDi (through CsWin32) and keep each device path.
2. **Open** the device path with the least access that works for a standard user (confirm in SP2).
3. **Tag.** Query the battery tag; every later query carries it. A mismatch returns ERROR\_FILE\_NOT\_FOUND, which means the battery changed, so re-query the tag \[S5, S7\].
4. **Static information.** Query each information level independently: battery information (capabilities, technology, chemistry, designed and full-charge capacity, alerts, cycle count), device name, manufacturer, unique ID, serial number, manufacture date, temperature and estimated time. ERROR\_INVALID\_FUNCTION means “not reported” and is recorded as such \[S4, S5\].
5. **Watch.** Probe status support with a zero timeout and confirm capacity is not the unknown sentinel, then loop on the blocking status request with a wait structure that wakes on a power-state change, a capacity step of about 1% or the heartbeat timeout \[S6, S7\].
6. **Normalise.** Honour the relative-units capability flag \[S4\]; treat capacities below about 4,400 as probable mAh and set `UnitsAmbiguous` unless a design voltage allows a safe conversion \[S9\].
7. **Hot-plug.** Subscribe to device-interface arrival and removal for the battery class and re-discover.
8. **Resilience.** A per-battery circuit breaker: three consecutive failures open it for 30 s, then one half-open probe.

### 4.3 Other providers

| Provider | Source | Role | Notes |
| --- | --- | --- | --- |
| WinRT | Battery aggregate and per-battery reports with the update event \[S8\] | Fallback and cross-check | Fields are nullable; no voltage |
| Power status | GetSystemPowerStatus and power-setting notifications | The always-on floor of the Guaranteed class | Defines what the app can always show |
| WMI | Win32\_Battery, Win32\_PortableBattery, optional root\\wmi battery classes | Identity and cross-checks | Lazy, with timeouts, never on the hot path; root\\wmi classes are undocumented so they are never primary |
| SMBIOS | Raw firmware table, portable-battery record | Identity cross-check | Often sparse |
| BLE batteries | GATT Battery Service and Battery Level \[S11\] | Peripherals | Needs a paired device that exposes the service |
| Controllers, HID | Windows.Gaming.Input, XInput, HID | Peripherals | SP4 decides coverage |
| UPS | Battery class through a HID UPS driver | Peripherals | SP5 |
| Powercfg | `powercfg /batteryreport /output [tmp].xml /xml` \[S3\], 30 s timeout, no elevation | Feeds the report parser | Never blocks the UI |

### 4.4 Reconciliation

A pure function turns the readings from all providers into one `ReconciledSnapshot`.

- **Priority:** battery class, then WinRT, then WMI, then SMBIOS, then a report snapshot. The winner and the losers are kept in the provenance.
- **Plausibility bounds** (starting values): pack voltage 2.5–30 V; absolute power at most 400 W; capacity 1–400 Wh; percent 0–100. Violations set `ImplausibleValue` and the value is shown as “Check this reading”, not corrected.
- **Conservation check:** every 5–10 minutes compare integrated power with the change in remaining capacity; beyond ±15% set `GaugeInconsistent`.
- **Disagreement:** two independent static sources differing by more than 2% set `SourcesDisagree`.
- **Staleness:** a reading older than three heartbeats is `Stale`.

### 4.5 Probe tool and replay

`Monogatari.Probe` runs every provider once and writes a **device dossier**: raw buffers in hex, parsed values, WMI instances, power status, powercfg XML and HTML, the battery-class device-tree entries, OS build, locale and CPU architecture. In Public mode, the default for anything shared, serials, unique IDs, computer and user names, paths and Bluetooth addresses are removed rather than hashed; Local-full keeps them on the machine (§17). The same code backs the in-app “Export device dossier” action. A `ReplayProvider` plays dossiers back and a `SyntheticProvider` scripts discharge and charge curves, so the UI, the tests and the screenshots do not need hardware.

## 5. Data collection

### 5.1 Collector lifecycle

Start under a single-instance mutex, migrate the database, discover batteries, subscribe and run. On suspend and resume write `gap` events with the duration; on shutdown flush; on a system-time change write an event and keep timestamps monotonic. The UI may ask the collector to flush before it queries recent data.

### 5.2 Sampling policy

| State | What triggers a sample | Heartbeat | Notes |
| --- | --- | --- | --- |
| Discharging | Capacity step of about 1% or a power-state change (blocking wait) \[S7\] | 60 s | Power and voltage change continuously, so the heartbeat records them |
| Charging | Same | 60 s |  |
| Plugged, full or idle | Power-state change | 5 min |  |
| After resume | Immediately, plus a gap marker | n/a |  |
| UI visible | The UI subscribes separately for live display | 1 s | Not stored |

Writes are batched into one transaction per minute, so the average is well under one write per second.

### 5.3 Retention and rollups

Raw samples are kept 14 days, 5-minute rollups 180 days, hourly rollups 3 years and daily rollups indefinitely. Jobs run every 15 minutes (raw to 5-minute), hourly (to hourly) and nightly (to daily, plus pruning), with an incremental vacuum weekly. Rollup columns: minimum, average and maximum state of charge, average power, energy in and out, seconds charging, discharging and idle, temperature minimum, average and maximum, sample count and gap seconds. Back-of-envelope size at a 60 s cadence: about 1.2 MB raw, 2.5 MB of 5-minute rollups, 1.3 MB hourly and a few tens of kilobytes a year of daily rows. That is roughly 6 MB after the first year, against the 15 MB budget.

### 5.4 Integrity and privacy

SQLite runs with WAL, `foreign_keys=ON`, a `busy_timeout` of 5 s and `synchronous=NORMAL`. On start run a quick integrity check and back the file up before any migration; migrations are numbered scripts tracked by `user_version`. Serial numbers and unique IDs are stored only as a salted HMAC (`battery.key_hash`). The computer name is never stored. The schema is in Appendix A.

## 6. Analytics layer

### 6.1 Principles

Pure functions over immutable inputs, no I/O, time passed in as a parameter, deterministic output (seeded wherever resampling is used) and golden-dataset tests for every algorithm.

### 6.2 Algorithms

| Area | Method | Starting parameters |
| --- | --- | --- |
| Cleaning | Drop samples flagged `ImplausibleValue` or `Stale`; normalise units | n/a |
| Sessions | State machine over samples and gap markers: discharging, charging, plugged idle; merge toggles shorter than 2 min; discard sessions shorter than 5 min | 2 min merge, 5 min minimum |
| Energy | Trapezoidal integration of power between samples, never across gaps | Conservation tolerance ±15% |
| Capacity series | Weekly median of full-charge capacity from observed and imported points; flag steps | A step is 3% or more within 24 h |
| Trend | Theil–Sen slope on weekly medians with a seeded bootstrap interval | 1,000 resamples; gating per Review §4.5 |
| Charge curve | Power versus state of charge in 2% bins per session; median curve over the last 10 sessions | Linear fallback below 3 sessions |
| Time to full | Sum over the remaining bins of energy ÷ median power, scaled by a damped ratio of current to curve power | Re-estimated each minute |
| Runtime | Exponential moving average of discharge power (3 min time constant) with an outlier clamp, blended with the OS value by data age | Confidence from the coefficient of variation over 5 min: high under 0.15, medium under 0.35 |
| Phase, limit, dwell, load, deep discharge | Rules from PRD §8 | Tunable in SP6 |
| Heatmap | Discharge energy by weekday and hour from rollups, converted from UTC to the user’s time zone at query time (DST-aware) | n/a |

### 6.3 Insight engine

Rules produce `Insight { RuleId, Severity, Text, Evidence }`. Text comes from the active voice pack, so no sentence is generated at run time. Evidence lists the metrics, the window and the data points. Dismissals are stored by rule and window in `app.db`.

| Rule | Fires when | Statement template |
| --- | --- | --- |
| I-01 | Always | Battery health is {band} ({health}%). |
| I-02 | At least 8 capacity points over at least 28 days | Full-charge capacity moved from {a} Wh to {b} Wh in {n} days ({pct}%). |
| I-03 | On AC at 95% or above (or at the detected limit) for 8 h or more on at least 4 of the last 7 days | Plugged in at {pct}% for {h} h on {k} of the last 7 days. |
| I-04 | A charging session spans 22:00 to 06:00 on at least 5 of the last 7 nights | Charged overnight on {k} of the last 7 nights. |
| I-05 | At least 3 high-load sessions in 7 days | {n} heavy-load sessions ({w} W or more for 10+ min) this week. |
| I-06 | Temperature reported at 45 °C or above for 5 minutes or more | Battery temperature reached {t} °C on {date}. |
| I-07 | Observed state of charge at or below 5% | The battery reached {pct}% on {n} occasions in 30 days. |
| I-08 | Plateau rule in PRD §8 | A charge limit appears to be active at {pct}%. |
| I-09 | Capacity step of 3% or more within 24 h | The capacity reading changed by {d}% on {date}, typical of a recalibration. |
| I-10 | Cycle count zero or not reported | This battery doesn’t report a cycle count. |
| I-11 | `UnitsAmbiguous` flag set | Capacity units for this battery are ambiguous; values may be in mAh. |
| I-12 | `SourcesDisagree` flag set | Two sources disagree about {field} by {pct}%. |

All thresholds are starting values for SP6. Statements describe observations; none gives charging advice.

### 6.4 Chronicle milestone cards (MVP, audit AD-25)

The cards are one pure function in `Monogatari.Analytics/Chronicle`: `MilestoneDetector.Detect` takes a single battery’s capacity points (observed and imported), its first-seen time and its replacement events, and returns an ordered list of `Milestone` records. It has no clock, no randomness and no I/O.

| Card | Rule | Evidence shown |
| --- | --- | --- |
| First light | The earlier of the first observed sample and the first imported report point | The date and the source (observed or report) |
| The first dip | The first capacity point at which health falls below 90% | That point, its health value and its source |
| A recalibration | A capacity step of 3% or more within 24 hours, as flagged by the capacity series in §6.2 | The two points either side of the step |
| Worn in | The first capacity point at which health falls below 80% | That point and its health value |

Each card carries the ids of the capacity points it came from and opens the matching place on the health chart. A card appears only when its evidence exists, so a battery that never fell below 90% has no “first dip”. Health uses the same formula and design capacity as the health chart, and a replacement event starts a new battery history. Card text comes from the resource file in the single MVP voice with the date and values filled in; nothing is generated. “The long plateau” and the full timeline wait until a stability rule is defined (audit §5.2).

Tests: a golden dataset for each card kind, a history that never crosses 90%, a history with two recalibrations, and a history built from a replayed dossier. The output must be identical on every run.

## 7. Theme engine

### 7.1 Token architecture

| Layer | Examples | Rule |
| --- | --- | --- |
| Primitive | Palette colours, font families, size scale, radii, durations, easings, blur radii | Raw values, referenced only by semantic tokens |
| Semantic | `surface.base`, `surface.raised`, `text.primary`, `text.muted`, `accent.primary`, `accent.secondary`, `state.charging`, `state.discharging`, `state.warn`, `state.critical`, `state.ok`, `chart.series[0..7]`, `glow.primary` | What views, charts and exports actually use |
| Component | `hero.ring.track`, `hero.ring.progress`, `card.border`, `chart.grid` | Optional overrides that default to semantic tokens |
| Effects | `fx.scanlines {enabled, opacity, spacing}`, `fx.bloom {strength}`, `fx.grain {amount}`, `fx.vignette {strength}` | Parameters for built-in effect shaders only |
| Motion | Profile (cinematic, standard, eco), durations, easings | Scaled by the render tier and the OS animation setting |

### 7.2 Theme pack format (`.mtheme`)

A zip containing `theme.json` (schema version, id, name, author, licence, tokens, typography, effects, motion, chart palette), `preview.png`, optional `fonts/` (at most four files of 2 MB each) and a `LICENSE.txt`, which is required whenever fonts are present. Appendix B has an example.

Validation runs on import and, for built-in themes, at build time:

- Size cap 5 MB. JSON schema validation. Every colour parses. No URLs anywhere. No executable content. Fonts identified by magic bytes. Unknown keys rejected.
- Contrast linter: `text.primary` and `text.muted` on `surface.base` at least 4.5:1; accents against surfaces at least 3:1.
- Photosensitivity guard: any animated token at or below 3 Hz; effect opacity caps (scanlines at most 0.25, grain at most 0.08).
- Packs carry parameters for built-in effects. They never carry code or shaders.

### 7.3 Runtime application

`ThemeService.Apply(theme)` builds an Avalonia resource dictionary of dynamic resources, updates the immutable `ChartTheme` used by the chart kit and the `ExportTheme` used by exporters, then crossfades: capture the window to a bitmap, overlay it, apply the theme and fade the bitmap out over 250 ms (skipped in the Static tier). Fonts load from the pack, and every font has a fallback stack that includes a CJK-capable system font for Japanese.

### 7.4 Built-in themes

Names are original (Review D10). Hex values are the starting palette.

| Theme | Mood | Base | Surface | Text | Muted | Accents | Effects |
| --- | --- | --- | --- | --- | --- | --- | --- |
| Neon Tokyo | Purple, cyan and pink on near-black | #0B0714 | #140C26 | #EDE7FF | #9A8FC0 | Cyan #22E5FF, pink #FF3EA5, violet #8B5CFF | Soft bloom, light grain |
| Amber Terminal | Black with amber phosphor | #0A0600 | #120B02 | #FFB000 | #B37A00 | Amber #FFD060, alert #FF5A1F | Scanlines (off in Eco and Static), bloom |
| Sakura Night | Deep navy and cherry blossom | #0C1226 | #121A36 | #FDEFF5 | #A9B1D6 | Cherry #FFB7D1, rose #FF7FAE, blue #7FA3FF | Soft gradients, light grain |
| Tactical Green | Black and green with angular brackets | #020805 | #07130C | #3DFF8A | #2FB868 | Alert #FF8A00 | Optional scanlines |
| Midnight Synthwave | Purple sunset and neon grid | #0A0620 | #140A33 | #F3E9FF | #B3A4DD | Sunset #FF6A00 to #B100FF, blue #3D7BFF | Grid, bloom |

My own calculation of the muted token against the base colour gives about 6.7:1 (Neon Tokyo), 5.5:1 (Amber Terminal), 8.8:1 (Sakura Night), 7.9:1 (Tactical Green) and 8.8:1 (Midnight Synthwave). The linter re-checks every build.

### 7.5 Theme Studio

A `ThemeDraft` edit model with a command stack for undo and redo. The live preview renders a miniature dashboard from the draft. The linter runs on every change (debounced by 200 ms) and shows contrast and photosensitivity results. Actions: duplicate a built-in, save, export `.mtheme`, import, reset. Edits never touch the active theme until the user applies them.

### 7.6 Accessibility overrides

OS high-contrast mode switches to a generated system-colour theme with every effect off. Reduced motion zeroes the motion tokens. Text scaling is handled in layout, not in tokens.

## 8. Visualization engine

### 8.1 The chart kit

`Monogatari.Charts` draws to an `SKCanvas` and knows nothing about Avalonia. A chart is a `ChartModel` (series, scales, annotations) plus a `ChartTheme` and a `ChartAnimator`.

- **Series types:** area (gradient fill, glow stroke), line and step, band (forecast), bars (sessions), heatmap, radial (ring and gauge), timeline (state bands).
- **Layout:** margins, DST-aware time axes, legends, annotation lanes for recalibration steps and gaps.
- **Interaction:** a hit-test map built while drawing powers the hover crosshair, tooltips and keyboard stepping.
- **Effects:** glow by drawing the stroke into a layer with a blur filter and compositing it; bloom, scanlines and grain through SkiaSharp runtime shaders (SkSL) parameterised by the theme.

### 8.2 Render targets

| Target | How | Used by |
| --- | --- | --- |
| Live UI | A custom-drawn Avalonia control using a custom draw operation with direct SkiaSharp access, plus a render-thread custom visual for animated content \[S15\] | Dashboard, Analytics, Reports |
| SVG | `SKSvgCanvas` | HTML export |
| PDF | A SkiaSharp PDF page canvas, or the canvas hook in the PDF layout library | PDF export |
| Bitmap | An `SKSurface` | PNG share card, tray glyphs |

Exports never go through Avalonia’s render-target bitmap, which renders in software \[S15\].

### 8.3 Performance rules

Cache static layers (grid, axes) as `SKPicture` and re-record only when size or theme changes. Downsample series to at most twice the pixel width. Reuse paints and paths and avoid allocations on the render path. Custom draw operations bypass the scene-graph cache, so keep their regions small \[S15\]. Animated content requests the next frame only when the render policy allows it \[S15\].

### 8.4 The hero battery

Layers from back to front: ambient glow, ring track, progress arc (gradient plus glow), 20 segment ticks, energy-flow particles (Cinematic and charging only), centre text (percent, state, runtime) and the verdict chip. The renderer takes an immutable `HeroState` and owns no timers.

| State | Cinematic | Standard | Eco | Static |
| --- | --- | --- | --- | --- |
| Idle or discharging | Glow breathes under 0.25 Hz | Same at 30 fps | Static glow | Static glow |
| Charging | Flow along the ring, pulse near 0.5 Hz, particles | Flow, no particles | Slow flow at 15 fps | Static |
| Low | One alert pulse, then steady amber | Same | Same | Steady amber |
| Critical | One pulse, then steady red; never a repeating flash | Same | Same | Steady red |
| Full | Settle, then still | Same | Same | Still |

### 8.5 Chart catalogue

| Chart | Data | Notes |
| --- | --- | --- |
| Battery level timeline | Samples or rollups | Area with state bands; gaps drawn as gaps |
| Capacity decay (Health evolution) | Capacity points | Stepped line, design line, 80% reference \[S10\], forecast band when allowed |
| Thermal history | Temperature rollups | Only when temperature is reported |
| Charge sessions | Sessions | Bars or a Gantt strip |
| Usage heatmap | Rollups | Weekday by hour; sequential palette from the theme |
| Charge curve | Sessions | Power versus state of charge; replaces the spec’s “charging efficiency” |
| Discharge profile | Samples | Power over time with high-load markers |
| Health ring | Latest capacity | The hero’s companion |

Every chart provides a data-table alternative and keyboard stepping (PRD §11).

## 9. Report parser

### 9.1 Pipeline

Acquire, detect, parse, normalise, validate, merge.

- **Acquire.** Generate with `powercfg /batteryreport /output [tmp].xml /xml` \[S3\], or import a file by drag and drop or the file picker.
- **Detect.** Sniff XML versus HTML from the first bytes; record the root element, Windows build and locale when present.
- **Parse XML.** `XDocument` with DTD processing prohibited, no external resolver and a character cap. Element names must come from real files captured in SP3. **Do not code them from memory.**
- **Parse HTML.** AngleSharp with scripting and resource loading off. Locate sections by structure (heading order, table shape), not by localised text. Infer decimal and thousands separators and date formats from the report’s own values, and handle unit tokens (mWh, mAh, %, dashes for unknown).
- **Normalise** to `BatteryReportModel`: `Meta` (generated at, Windows build, locale), `System`, `Batteries[]`, `RecentUsage[]`, `UsageHistory[]`, `CapacityHistory[]`, `RuntimeEstimates[]`.
- **Validate.** Unit sanity, monotonic periods, section completeness. Output `ParseResult { Model, Sections, Warnings, Errors }`; partial results are valid.
- **Merge.** Capacity history becomes `capacity_point` rows with source `imported_report`, deduplicated by battery key and period start. Usage rows go to `report_usage` for the viewer and are never mixed into live samples.

### 9.2 Limits and safety

Files up to 20 MB, element depth up to 64, a 5 s time budget, a worker task with cancellation. The computer name is hashed on import unless the user opts to keep it.

### 9.3 Why XML first

powercfg documents an XML output option \[S3\], which avoids scraping localised markup. The XML schema is not formally documented, so treat it as semi-stable and lean on the corpus tests. The HTML parser exists mainly for reports generated on other machines.

### 9.4 Corpus

SP3 collects XML and HTML reports from at least ten combinations of Windows build, locale and OEM, scrubbed by a tool in the repository. They become golden fixtures with snapshot tests. The parser version is stored with every import so older imports can be re-parsed.

### 9.5 Viewer view models

Summary cards, a capacity history chart (full versus design), a recent-usage timeline (battery versus AC), a usage-history table with bars, runtime estimates and a status line, “Parsed N of M sections”.

## 10. Export engine

### 10.1 Pipeline

`ExportRequest { Kind, Range, Theme, Redaction, Include }` goes to a `ReportBuilder`, which produces a `ReportDocument` (title, summary, sections, tables, chart specifications), which goes to an `IExportRenderer`.

### 10.2 Renderers

| Format | Approach | Notes |
| --- | --- | --- |
| JSON | `System.Text.Json`, source-generated, versioned schema | Includes provenance and flags; stable ordering |
| CSV | `samples.csv`, `capacity.csv`, `sessions.csv` | UTC ISO-8601 timestamps; units in headers |
| HTML | One file; theme tokens become CSS variables; charts as inline SVG; print stylesheet | No external requests |
| PDF | Page layout in the PDF library, with chart canvases drawn by the chart kit as vectors | Fonts embedded; licence check in SP7 |
| PNG card | Skia bitmap, presets 1200×630 and 1080×1080 | The share card |

### 10.3 Determinism and tests

Fixed fonts, an injected clock and stable ordering. Snapshot tests for JSON, CSV, HTML and SVG; PDFs compared by text extraction, page count and a rasterised image diff; PNGs by pixel diff with tolerance.

### 10.4 Redaction and accessibility

Serial numbers, unique IDs, computer name and user-profile paths are masked by default; “include raw” is an explicit choice. HTML uses semantic headings, real tables and alt text. PDF tagging depends on the library (SP7).

## 11. UI architecture and render policy

### 11.1 Layers

Views (AXAML) bind to view models (CommunityToolkit.Mvvm, compiled bindings \[S12\]) that call services behind interfaces. A navigation service owns screen changes. Code-behind is limited to view-only logic.

| Screen | View model | Key services |
| --- | --- | --- |
| Dashboard | `DashboardVm` | `BatteryHub`, `InsightService`, render policy |
| Details and Expert | `DetailsVm`, `ExpertVm` | `BatteryHub`, `DossierService` |
| Analytics | `AnalyticsVm` | `HistoryQuery`, `AnalyticsService` |
| Reports | `ReportsVm` | `ReportService`, `HistoryQuery` |
| Devices | `DevicesVm` | `DeviceHub` |
| Themes | `ThemeStudioVm` | `ThemeService`, linter |
| Settings | `SettingsVm` | `SettingsService`, `CollectorClient` |
| First run | `OnboardingVm` | All of the above |
| Overlay, tray | `OverlayVm`, `TrayVm` | `BatteryHub`, render policy |

### 11.2 Data flow

`BatteryHub` merges the provider streams into immutable `LiveSnapshot` values published on a channel. View models subscribe and marshal to the UI thread. `HistoryQuery` runs asynchronously with cancellation and shows skeletons while it works. Error and empty states follow PRD §9.3.

### 11.3 Render policy service

Inputs: power source and Battery Saver (from the power-status provider), window state and focus, occlusion (approach to be validated in SP8), the OS animation setting and the user’s override. Output: a `RenderTier` and a frame cap, with 3 s of hysteresis so the tier doesn’t flap. A single `IRenderClock` ticks at the tier’s cap or stops; no control owns its own animation timer. Animated content requests frames only when the clock ticks \[S15\].

### 11.4 Shell, tray and overlay

- **Shell.** A custom title bar through the themeable window decorations \[S12\]. No translucency by default, because it costs GPU.
- **Tray.** Avalonia’s tray support (validate in SP8) with glyphs drawn by Skia at 16, 20, 24 and 32 px. The MVP uses a static icon and puts the percentage in the tooltip; the live glyph is 1.0 (audit AD-25).
- **Overlay.** A borderless, transparent window with optional click-through via extended window styles, hosting the hero in a reduced-complexity mode. It remembers its position per monitor and hides while a full-screen app is active (shell notification-state query; validate in SP8).

### 11.5 Notifications and start-up

A notification service over Windows app notifications (the exact API is chosen in SP8), voice packs from resources, per-event cooldowns, quiet hours and Do Not Disturb respect. Start-up plan: lazy-load heavy screens, defer analytics until after first paint, paint the dashboard from the last cached snapshot, and ship ReadyToRun builds.

## 12. Cross-cutting concerns

### 12.1 Errors and diagnostics

Expected failures are values (`Availability`, `ParseResult`), not exceptions. A global handler logs and shows a non-blocking banner. The collector has a crash-loop guard: after five crashes in ten minutes it stops restarting and surfaces a notice. Logs roll over seven files of 5 MB with serials scrubbed, and “Export diagnostics bundle” combines logs, provider health and a redacted dossier.

### 12.2 Threat model

| Threat | Mitigation |
| --- | --- |
| Malicious theme pack | Data-only format, schema validation, size caps, no URLs, no code or shaders |
| Malicious or malformed report file | DTDs and external entities prohibited, size and depth limits, time budget, isolated worker |
| Tampered update | Signed releases, hash verification, opt-in checks |
| Compromised dependency | Lock files, pinned versions, signature validation, SBOM; the vendor incident is a reminder \[S13\] |
| Local malware reading history | History is not encrypted but holds no secrets (hashed IDs only); the privacy note says so plainly |
| Over-collection | Local only, no telemetry, redacted exports |
| Personal data in a public device report | Public mode by default, full preview, canary check, verify-dossier, CI scan and maintainer review before any commit (§17) |
| Malicious pull request or workflow change | pull\_request triggers only, read-only default permissions, approval for outside contributors’ runs, secrets only in a protected release environment |
| Repackaged or tampered builds | Official releases with checksums (SBOM and attestations in 1.0), a trademark policy and one clear download page |
| A poisoned or mistaken dossier in the corpus | Schema validation, size limits, pattern scans, review by a maintainer, and the origin of each fixture recorded |

### 12.3 Accessibility, localisation and settings

- **Accessibility.** Custom-drawn controls (hero, charts) need explicit automation peers with descriptive names and a data-table view; Narrator checks in SP8; theme-specific focus visuals; text-scaling tests.
- **Localisation.** Resource files for strings and voice packs, `CultureInfo` for numbers and dates, Japanese in 1.0 with a system CJK font fallback.
- **Settings.** `settings.json` with a schema version and migrations; defaults chosen so a missing file is fine.

## 13. Testing strategy and device lab

### 13.1 Test layers

| Layer | What | Tooling |
| --- | --- | --- |
| Unit | Core, Analytics, Themes, Reports | xUnit v3 and an assertion library with a permissive licence |
| Golden and snapshot | Reports, exports, charts rendered to SVG | Snapshot-testing library |
| Provider replay | Recorded dossiers through the real parsing code | `ReplayProvider` |
| Fuzz | Report parser and theme importer | Mutation corpus in CI |
| UI | Every screen in every theme, headless, with screenshot diffs \[S15\] | Avalonia headless platform |
| Performance | Hot paths; the SP1 and SP9 harness | BenchmarkDotNet, performance counters |
| Soak | 72 hours on three devices | Scripted run with log checks |
| Accessibility | Automated contrast checks; manual Narrator script | Theme linter, checklist |

### 13.2 Device lab

What the maintainer can test today, and the gaps (public device reports fill the rest):

| Device | What it covers | Notes |
| --- | --- | --- |
| Reference laptop (a recent Intel laptop with a battery) | Modern laptop battery-class path, power-saver transitions, any OEM battery-care behaviour, report generation | The reference laptop for SP1 and SP9 |
| Desktop PC with a USB UPS | The “no system battery” desktop role and the UPS path (SP5) | Confirms the desktop UI |
| Two Bluetooth headsets (over-ear and earbuds) | Bluetooth headset battery paths (SP4) | The question is whether Windows surfaces a battery value at all |
| Gaps | A second laptop brand (Lenovo, Dell or HP), an ARM64 laptop, a Windows 10 22H2 machine | Fill through public device reports and the dossier tool |

### 13.3 Continuous integration

GitHub Actions on Windows runners: build x64 and ARM64, run every test, locked restore, SBOM, artefacts, a nightly fuzz run and a weekly dependency review.

## 14. Packaging, distribution and updates

- **Portable ZIP** for x64 and ARM64, with a `portable.flag` file for portable mode.
- **MSIX** for the Store, with a startup task for the collector, and a winget manifest for the signed installer or ZIP.
- **Autostart when unpackaged:** a per-user scheduled task at logon (no elevation, allowed to run on battery), with an HKCU Run key as the fallback.
- **Signing:** Store-signed for the Store build; for direct downloads choose a signing option available in your region (SP8).
- **Updates:** the Store handles its own. Direct builds do an opt-in check against GitHub Releases, verify the hash and signature, apply on the next start and keep the previous version for rollback. Never silent.
- **Uninstall** removes autostart and asks whether to keep or delete data.
- **Antivirus friendliness:** no drivers, no packers, no injection, deterministic builds and proactive false-positive submissions.

## 15. Delivery plan

| Milestone | Scope | Effort (focused weeks, one developer) | Exit criteria |
| --- | --- | --- | --- |
| M0 Spikes | SP1–SP9 and gates G1–G4 | 3 | Written findings; UI stack, data model and packaging decisions confirmed |
| M1 Core and providers | Core models, battery-class, WinRT and power-status providers, reconciliation, Probe, replay | 4 | Dossiers from three devices; provider replay tests green |
| M2 Collector and storage | Collector, schema, sampling, rollups, retention | 3 | 72 h soak on the reference laptop; database and energy budgets met |
| M3 Shell, themes, hero, details | Navigation, theme engine with two themes, hero, details and diagnostics, render policy, tray | 6 | Narrator reads the shell and hero; theme swap in 300 ms or less; SP1 targets hold in the real app |
| M4 Reports | Generate and import XML, viewer, first-run backfill | 4 | Corpus pass rate met; first-run story within 30 s |
| **MVP cut** | M0–M4 | **20** | PRD §13 gates on three devices |
| M5 Analytics | Sessions, charge curves, heatmap, 12 insight rules, forecast gating | 6 | Golden tests green; G3 decided |
| M6 Output and extras | HTML, PDF and PNG export, notification voices, overlay, Theme Studio, peripherals and UPS, Chronicle full timeline (the milestone cards ship in the MVP, audit AD-25) | 6 | `.mtheme` validation; export snapshots stable |
| M7 Hardening | Accessibility audit, Japanese, performance pass, packaging, two beta rounds | 5 | PRD §13 gates in beta on four laptop brands |
| **1.0** | M0–M7 | **37** |  |

These are indicative estimates, not commitments. They assume focused full-time work; add 25–40% if C# and Avalonia are new to you, and expect calendar time to stretch if you work part-time (my assessment). **Cut lines if you fall behind:** defer Theme Studio, PDF export, the overlay, HTML import and forecasts, in that order.

Gates: G1 after SP1 (UI stack), G2 after SP2 and SP3 (data model and parser), G3 after SP6 (forecasts in 1.0 or not), G4 after SP8 (packaging).

## 16. Open technical questions

1. WMI access: `System.Management` or the CIM API, and whether either is acceptable under NativeAOT (SP2, SP9).
2. Which Windows notification API works best unpackaged (SP8).
3. Tray icon behaviour on Avalonia: dynamic glyphs and DPI changes (SP8).
4. Which SkiaSharp major to pin alongside Avalonia 12 \[S12\].
5. PDF library choice and licence (SP7).
6. Automation peers for custom-drawn controls (SP8).
7. A reliable way to detect window occlusion for the render policy (SP8).
8. Time-zone and DST handling in the heatmap.
9. The real powercfg XML schema across Windows builds (SP3).
10. NativeAOT for the collector together with SQLite (SP9).

## 17. Public repository and community pipeline

The repository is public from day one on GitHub. Everything in it, every issue and every release asset is public, so privacy is enforced by construction and verified before anything is committed.

### 17.1 Dossier modes and redaction

| Field | Public mode (default) | Local-full |
| --- | --- | --- |
| Battery serial number, unique ID | Removed; the matching raw buffers are zeroed | Kept |
| Computer name, user name, profile paths | Removed or replaced with a fixed token | Kept |
| System serial number and UUID (SMBIOS, later) | Removed | Kept |
| Bluetooth and HID addresses, personal device names | Removed; only the device class and the reported battery value remain | Kept |
| Timestamps in reports and history | Shifted by one random offset per file; intervals preserved | Kept |
| Locale, Windows build, architecture | Kept, because the corpus needs them | Kept |
| Battery manufacturer, name, chemistry, capacities, cycle count | Kept | Kept |
| Free-text fields inside reports | Replaced with a fixed token | Kept |

### 17.2 Scrub pipeline

1. Collect everything into an in-memory dossier model and record a **canary set**: every sensitive value found (serials, names, paths, addresses).
2. Apply the field rules above and zero the raw buffers that carry removed fields.
3. Shift dates by a random offset that is never stored.
4. Serialise to one deterministic, pretty-printed JSON file (UTF-8, stable key order, 1 MB limit).
5. **Canary check.** Search the serialised text, including hex-decoded buffers, for every canary value and for generic patterns (drive paths, user folders, MAC-like strings, GUIDs). Any hit aborts the export and says why.
6. The in-app preview is built from the same serialised text that will be written.
7. `verify-dossier` repeats steps 4 and 5 on any file and also checks the schema version, the size and the plausibility of the shifted dates.

Local-full skips steps 2, 3 and 5 and is never offered for upload.

### 17.3 Intake and corpus governance

- **Form.** The `device_report.yml` issue form asks for the model, the Windows build, what is unusual, an upload of the dossier and a required privacy checkbox. Required fields and the upload element exist in GitHub’s form schema, and required fields only work in public repositories \[S22\].
- **Triage.** A maintainer runs `verify-dossier`, reads the file, labels the issue (`type:device-report`, `device:<oem>`) and either asks the reporter to regenerate it or adds it to `samples/dossiers/` in a pull request. Nothing from an attachment is committed unreviewed.
- **Naming and licence.** `samples/dossiers/<oem>-<model>-<windows-build>-<language>.json`, licensed CC0 1.0 through `samples/LICENSE`. A reporter’s GitHub handle is credited only on request, in `docs/device-lab/credits.md`.
- **Compatibility list.** `docs/device-lab/compat.md` is generated from the corpus by a CI script (1.0).
- **Mistakes.** If personal data turns up after posting, remove the attachment or comment, rewrite history only if it reached `main`, and tell the reporter that GitHub may keep cached copies. `docs/privacy.md` says this plainly.

### 17.4 Fork-safe CI and releases

Details are in Handbook §5. In short: workflows use `pull_request`, never `pull_request_target`, for untrusted code; default permissions are read-only; runs from outside contributors need maintainer approval \[S23\]; secrets exist only in the protected release environment; releases are built from tags on `main`; ZIPs ship with SHA-256 checksums, and 1.0 adds an SBOM and build attestations.

### 17.5 Licences and notices

| Material | Licence |
| --- | --- |
| Source code and documentation | Apache-2.0 (confirmed by the owner on 15 Dec 2026) |
| `samples/` (dossiers and reports) | CC0 1.0 |
| Bundled fonts | Their own open licences, listed in `assets/LICENSES.md` |
| Name and logo | Not licensed; see `TRADEMARKS.md` |
| Third-party packages | Their own licences, listed in `THIRD-PARTY-NOTICES.md`, generated at release time |

If a PDF library is added, check its licence against this table first (SP7).

### 17.6 Public documentation hygiene

The documents in `docs/product` are public. They carry no personal hardware inventory, no real names beyond the owner’s chosen handle and no unreleased security detail. Review them before each release.

## Appendix A. SQLite schema (history.db)

```sql
PRAGMA journal_mode = WAL;
PRAGMA foreign_keys = ON;

CREATE TABLE battery (
  id             INTEGER PRIMARY KEY,
  key_hash       BLOB    NOT NULL UNIQUE,      -- salted HMAC of serial or unique ID
  provider       TEXT    NOT NULL,
  name           TEXT, manufacturer TEXT, chemistry TEXT,
  design_mwh     INTEGER,                      -- normalised; NULL if not reported
  units_flags    INTEGER NOT NULL DEFAULT 0,   -- relative units, probable mAh
  first_seen_utc INTEGER NOT NULL,             -- unix seconds
  last_seen_utc  INTEGER NOT NULL
);

CREATE TABLE sample (
  battery_id    INTEGER NOT NULL REFERENCES battery(id),
  ts_utc        INTEGER NOT NULL,
  state         INTEGER NOT NULL,              -- bit flags: online, discharging, charging, critical
  remaining_mwh INTEGER, full_mwh INTEGER, voltage_mv INTEGER, rate_mw INTEGER,
  temp_dk       INTEGER,                       -- tenths of a kelvin; NULL if not reported
  flags         INTEGER NOT NULL DEFAULT 0,    -- ImplausibleValue, GaugeInconsistent, ...
  PRIMARY KEY (battery_id, ts_utc)
) WITHOUT ROWID;

CREATE TABLE capacity_point (
  battery_id       INTEGER NOT NULL REFERENCES battery(id),
  period_start_utc INTEGER NOT NULL,
  period_end_utc   INTEGER NOT NULL,
  full_mwh         INTEGER NOT NULL,
  design_mwh       INTEGER,
  source           TEXT NOT NULL CHECK (source IN ('observed', 'imported_report')),
  PRIMARY KEY (battery_id, period_start_utc, source)
) WITHOUT ROWID;

CREATE TABLE session (
  id            INTEGER PRIMARY KEY,
  battery_id    INTEGER NOT NULL REFERENCES battery(id),
  kind          TEXT NOT NULL CHECK (kind IN ('charging', 'discharging', 'plugged_idle')),
  start_utc     INTEGER NOT NULL,
  end_utc       INTEGER NOT NULL,
  start_soc_x10 INTEGER, end_soc_x10 INTEGER,
  energy_mwh    INTEGER, avg_mw INTEGER, peak_mw INTEGER,
  flags         INTEGER NOT NULL DEFAULT 0
);
CREATE INDEX session_time ON session (battery_id, start_utc);

CREATE TABLE event (
  ts_utc       INTEGER NOT NULL,
  battery_id   INTEGER,
  type         TEXT NOT NULL,                  -- gap, resume, time_change, collector_start, ...
  payload_json TEXT
);

-- rollup_5m, rollup_1h and rollup_1d share this shape
CREATE TABLE rollup_5m (
  battery_id       INTEGER NOT NULL REFERENCES battery(id),
  bucket_start_utc INTEGER NOT NULL,
  soc_min_x10 INTEGER, soc_avg_x10 INTEGER, soc_max_x10 INTEGER,
  avg_mw INTEGER, energy_in_mwh INTEGER, energy_out_mwh INTEGER,
  secs_charging INTEGER, secs_discharging INTEGER, secs_idle INTEGER,
  temp_min_dk INTEGER, temp_avg_dk INTEGER, temp_max_dk INTEGER,
  samples INTEGER, gap_secs INTEGER,
  PRIMARY KEY (battery_id, bucket_start_utc)
) WITHOUT ROWID;

CREATE TABLE report_import (
  id INTEGER PRIMARY KEY, imported_utc INTEGER NOT NULL, source_hash BLOB,
  windows_build TEXT, locale TEXT, parser_version TEXT,
  status TEXT NOT NULL, warnings_json TEXT
);

CREATE TABLE report_usage (
  import_id INTEGER NOT NULL REFERENCES report_import(id),
  battery_id INTEGER, start_utc INTEGER NOT NULL, state TEXT, source TEXT,
  capacity_pct_x10 INTEGER, capacity_mwh INTEGER
);
```

`app.db` holds `theme` (id, name, JSON, built-in flag, created time) and `insight_state` (rule, window key, dismissed time).

## Appendix B. Theme pack example (`theme.json`)

```json
{
  "schemaVersion": 1,
  "id": "neon-tokyo",
  "name": "Neon Tokyo",
  "author": "Battery Monogatari",
  "license": "CC0-1.0",
  "tokens": {
    "surface.base": "#0B0714",
    "surface.raised": "#1C1238",
    "text.primary": "#EDE7FF",
    "text.muted": "#9A8FC0",
    "accent.primary": "#22E5FF",
    "accent.secondary": "#FF3EA5",
    "state.charging": "#3CF2B0",
    "state.warn": "#FFC857",
    "state.critical": "#FF4D6D"
  },
  "typography": { "display": "Orbitron", "body": "Inter", "mono": "JetBrains Mono" },
  "effects": {
    "scanlines": { "enabled": false },
    "bloom": { "strength": 0.35 },
    "grain": { "amount": 0.04 }
  },
  "motion": { "profile": "standard" },
  "chart": { "series": ["#22E5FF", "#FF3EA5", "#8B5CFF", "#3CF2B0", "#FFC857", "#7FA3FF", "#FF7FAE", "#B6FF3D"] }
}
```

Orbitron, Inter and JetBrains Mono are candidate bundled fonts under open licences; check each licence file when bundling.

## Sources

Numbers follow the Review’s source list. All opened on 29 Nov 2026.

- &#91;S2\] .NET support policy — https://dotnet.microsoft.com/en-us/platform/support/policy
- &#91;S3\] powercfg command-line options — https://learn.microsoft.com/en-us/windows-hardware/design/device-experiences/powercfg-command-line-options
- &#91;S4\] BATTERY\_INFORMATION — https://learn.microsoft.com/en-us/windows/win32/power/battery-information-str
- &#91;S5\] BATTERY\_QUERY\_INFORMATION — https://learn.microsoft.com/en-us/windows/win32/power/battery-query-information-str
- &#91;S6\] BATTERY\_STATUS — https://learn.microsoft.com/en-us/windows/win32/Power/battery-status-str
- &#91;S7\] BATTERY\_WAIT\_STATUS — https://learn.microsoft.com/en-us/windows/win32/power/battery-wait-status-str
- &#91;S8\] BatteryReport class — https://learn.microsoft.com/en-us/uwp/api/Windows.Devices.Power.BatteryReport
- &#91;S9\] BatteryReport.FullChargeCapacityInMilliwattHours — https://learn.microsoft.com/en-us/uwp/api/windows.devices.power.batteryreport.fullchargecapacityinmilliwatthours
- &#91;S10\] CIM\_Battery class — https://learn.microsoft.com/en-us/windows/win32/cimwin32prov/cim-battery
- &#91;S11\] GattServiceUuids class — https://learn.microsoft.com/en-us/uwp/api/windows.devices.bluetooth.genericattributeprofile.gattserviceuuids
- &#91;S12\] Avalonia 12 announcement — https://avaloniaui.net/blog/avalonia-12
- &#91;S13\] Avalonia security incident update — https://avaloniaui.net/blog/security-incident-oct26
- &#91;S14\] Avalonia supported platforms — https://docs.avaloniaui.net/docs/supported-platforms
- &#91;S15\] Avalonia custom rendering — https://docs.avaloniaui.net/docs/graphics-animation/custom-rendering

Added in revision 2:

- &#91;S19\] Licenses overview (MIT, Apache-2.0, GPL-3.0) — https://choosealicense.com/licenses/
- &#91;S20\] Apache License v2.0 and GPL compatibility — https://apache.org/licenses/GPL-compatibility.html
- &#91;S21\] Developer Certificate of Origin (Linux Foundation guidance) — https://bestpractices.linuxfoundation.org/ip/contribution-mechanisms-dco.html
- &#91;S22\] Syntax for GitHub’s form schema — https://docs.github.com/en/communities/using-templates-to-encourage-useful-issues-and-pull-requests/syntax-for-githubs-form-schema
- &#91;S23\] Approving workflow runs from forks — https://docs.github.com/en/actions/how-tos/manage-workflow-runs/approve-runs-from-forks
