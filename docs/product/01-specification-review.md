# Battery Monogatari — Specification Review & Architecture Decisions

*Prepared for Rane Kun · 29 Nov 2026 · Review v1 · Supersedes the “Battery Requiem” specification · Revision 2, 3 Dec 2026: the repository is public from day one (see the Handbook, §11) · Revision 3, 15 Dec 2026: licence, repository owner and Windows scope confirmed; Chronicle milestone cards back in the MVP (see the Audit, AD-25 and AD-26)*

## 1. Verdict on one page

The vision holds up: a battery app whose identity is its *story* and its look, not another utility. The spec’s data model is optimistic, though, and a handful of requirements contradict each other or the platform. Nothing below kills the idea. It changes the shape of the build.

| ID | Spec said | Recommendation | Why |
| --- | --- | --- | --- |
| D1 | Windows 7 / 8 / 8.1 / Server | Windows 11 (Tier 1) plus Windows 10 22H2 (best effort). x64 everywhere, ARM64 on Windows 11. **Confirmed by the owner on 15 Dec 2026** | .NET 10’s supported list covers Windows 10/11 on the client side \[S1\]; Avalonia 12 treats Windows 11 24H2 as Tier 1 and Windows 10 22H2 as Tier 2 \[S14\] |
| D2 | “.NET 8+” | .NET 10 LTS | .NET 8’s end of support was 10 Nov 2026; .NET 10 is supported to Nov 2028 \[S2\] |
| D3 | “Modern Windows UI framework” | Avalonia 12 (Skia-drawn UI) with WPF as the fallback. WinUI 3 and Uno rejected for this app | One Skia renderer can draw the live UI *and* the exports (§6) |
| D4 | “Store history locally” | A headless collector process plus SQLite, separate from the UI | History cannot be collected while the UI is closed; Windows only offers a lifetime capacity table through the powercfg report \[S3\] |
| D5 | Parse `battery-report.html` | XML first (`powercfg /batteryreport /xml`), HTML as a secondary import | powercfg supports XML output \[S3\]; HTML layout and number formats are fragile |
| D6 | “Cross-check, resolve inconsistencies intelligently” | Provenance on every value, deterministic rules, independent plausibility checks | Most sources are views of one driver stack (§4) |
| D7 | 3 / 6 / 12-month predictions | Trend bands gated on data sufficiency; horizon never longer than the observed history | Few data points produce confident nonsense |
| D8 | Premium animation *and* “don’t drain the battery” | Render-policy tiers: Cinematic / Standard / Eco / Static | The monitor’s own animation is its largest controllable cost |
| D9 | Cells, firmware, raw ACPI, USB packs, phones | Cut or reframe (§3) | Not exposed by supported Windows APIs |
| D10 | Franchise-flavoured theme names and inspirations | Original names and original assets; trademark check before any commercial release | Evangelion, Lain and Ghost in the Shell are other people’s IP, and “Monogatari” is also a franchise title. Not legal advice |

**Honest scope check.** As written, the spec is a multi-year, multi-person product. A focused solo MVP (§8) is roughly 4–5 months of full-time work; the 1.0 defined here is roughly 8–9 months. Those are indicative estimates, not commitments (TDD §15).

**Priority conflict, resolved.** The spec says reliability comes first *and* that theme is the highest priority. I treat them as different kinds of goal. *Gates* decide whether we ship: never crash, every number carries provenance, no admin rights, no kernel drivers, data stays local. *Differentiators* decide why anyone cares: visual identity, the story layer, the report experience. A differentiator may be cut to protect a gate, never the reverse.

**One idea worth adopting: the Chronicle.** “Monogatari” means story. The strongest product idea hiding in the new name is a *Battery Chronicle*: a narrative timeline of this specific battery’s life (first seen, capacity milestones, recalibration events, best and worst streaks) told in the app’s voice. It reuses the data and rendering we are building anyway, and nothing else on Windows does it.

## 2. How to read this

Every data point is tagged **Guaranteed**, **Common**, **Device-dependent**, **Derived** or **Unavailable** (§4). Square-bracket tags such as \[S3\] point to pages I opened while writing; the list is in §11. Where I am giving judgement rather than a sourced fact I say so, and every threshold is a starting point to be validated by the spikes (SP1–SP9, §10).

## 3. Requirements that don’t survive contact with reality

Verdicts: **Cut** (drop), **Reframe** (keep the goal, change the mechanism), **Gate** (keep, but only under conditions), **Merge**, **Re-architect**, **Resolve**, **Add**.

| # | Spec says | Verdict | Why | Instead |
| --- | --- | --- | --- | --- |
| U1 | Support Windows 7/8/8.1 and Server | Cut | Cannot coexist with “.NET 8+ and a modern UI framework”; the .NET 10 supported list is Windows 10/11 on the client \[S1\] | Tiered support (D1) |
| U2 | Start in under 2 s, minimal RAM, never drain the battery, plus permanent glow and CRT animation | Reframe | Continuous animation is the biggest controllable drain a battery monitor has | Render policy and measurable budgets (PRD §10); collector separate from the UI |
| U3 | Combine every source, cross-check, “resolve inconsistencies intelligently” | Reframe | WinRT, WMI and Win32 largely derive from one battery driver stack (my assessment), so agreement proves little; Microsoft does not document the `root\wmi` battery classes (my assessment, verify in SP2) | Provenance per value, deterministic priority, independent plausibility checks (§4.4) |
| U4 | Individual cell information | Cut | The battery class reports pack-level capacity, voltage and rate \[S6\] | Pack level only |
| U5 | Firmware version | Cut | No such field in the battery-class structures \[S4, S5\] | Driver and device-tree info instead |
| U6 | Raw ACPI, Power Framework and sensor data in Expert Mode | Reframe | No supported application-level API for ACPI battery methods or Power Framework internals (my assessment, verify in SP2) | Expert Mode shows raw battery-class structures, WMI instances, device tree, driver properties and powercfg output |
| U7 | Temperature in the hero panel, thermal trend and history | Gate | Temperature is optional; when a battery doesn’t support a level the call fails with ERROR\_INVALID\_FUNCTION \[S5\] | Show only when present; never in the hero |
| U8 | Cycle count, deep-discharge events, “aging metrics” | Gate | CycleCount is zero when there is no counter, which looks like a brand-new battery \[S4\]; Windows keeps no deep-discharge record | “Not reported” state; app-observed equivalents labelled “since first run” |
| U9 | Fast / slow / trickle charging | Reframe | No API exposes charger type or charge phase; rate is signed mW and some batteries report only discharge rates \[S6\] | Show charge power; infer phase from power versus state of charge, labelled Inferred |
| U10 | Estimated lifespan and 3/6/12-month forecasts | Gate | Needs long, clean history; gauge recalibrations create steps | Trend bands, horizon ≤ observed span, minimum points (§4.5) |
| U11 | “Charging efficiency” chart | Cut | Efficiency needs wall-side energy; Windows only reports the battery side | Charge Curve chart (power versus state of charge) |
| U12 | Manufacture date and battery age | Gate | Manufacture date is an optional information level \[S5\] | Fall back to first-seen date, labelled |
| U13 | Wear Level, Degradation %, Health %, capacity loss as separate metrics | Merge | One number four ways | One canonical Health % (full-charge ÷ design); “Wear” only in Expert |
| U14 | Daily, weekly, monthly and yearly history charts | Re-architect | Needs a collector that runs when the UI doesn’t, plus retention and rollups; yearly charts are empty for a year | Collector + SQLite (D4); instant backfill from the powercfg report, which covers the lifetime of the system \[S3\] |
| U15 | Parse `battery-report.html` | Reframe | HTML structure and number/date formats vary by Windows build and locale (my assessment; needs a corpus) | XML first, HTML import tested against fixtures (SP3) |
| U16 | USB battery packs, “USB power reporting” | Cut | No general Windows API for power-bank state or USB-PD contracts (my assessment) | USB UPS via the battery class where the driver exposes it (SP5) |
| U17 | Bluetooth and wireless peripherals, broadly | Reframe | Documented paths cover BLE devices with the GATT Battery Service \[S11\] and game controllers; many gaming mice and keyboards use vendor protocols Windows doesn’t surface | Best-effort Devices panel with a first-class “Not reported” state |
| U18 | Phones and tablets | Cut | I found no supported Windows API for a phone’s battery | Out of scope |
| U19 | Gaming-session detection | Reframe | Needs process and GPU heuristics and raises privacy questions | “High-load sessions” from sustained power draw; optional full-screen-D3D signal; opt-in app list later |
| U20 | Remaining runtime from Windows | Gate | The OS estimate is “not very accurate on some battery systems” and has no change notification \[S5\] | Own smoothed estimate plus the OS value, with a confidence indicator |
| U21 | Chemistry: Li-Ion, LiPo, NiMH, NiCd | Reframe | The class returns a four-character string such as LION or Li-I \[S4\]; WMI has a separate enumeration that includes Lithium Polymer \[S10\]; many systems fill neither precisely | Show as reported with its source; never claim LiPo unless reported |
| U22 | User-designed colours, fonts, gradients and glow; import/export | Gate | Imported themes are untrusted input; fonts carry licences; contrast and flicker need guardrails | Data-only theme packs, validator, contrast linter; no code or shaders from packs |
| U23 | “Accessible” plus CRT, glow and scanlines | Gate | Flicker and low contrast fight accessibility | Reduced motion, high contrast, no flicker by default, chart data tables (PRD §11) |
| U24 | Reliability first, but theme is the highest priority | Resolve | Two priority lists | Gates versus differentiators (§1) |
| U25 | Anime-themed notifications in three tones | Gate | Spam and duplication of Windows’ own alerts | Rate limits, quiet hours, additive to system alerts |
| U26 | Silent on privacy, updates, code signing, localisation, uninstall behaviour and no-battery PCs | Add | Missing from the spec | Added in the PRD and TDD |

## 4. What Windows can and can’t tell you

### 4.1 Where battery data comes from

```
Battery hardware + embedded-controller firmware
        │  (ACPI / Smart Battery)
        ▼
Battery miniport driver → Battery class driver → Composite battery
        │
        ├─ DeviceIoControl battery IOCTLs               richest, most direct      [S4–S7]
        ├─ WinRT Windows.Devices.Power                  friendlier, fewer fields  [S8]
        ├─ GetSystemPowerStatus + power notifications   always present, coarse
        ├─ WMI (Win32_Battery, Win32_PortableBattery)   patchy                    [S10]
        └─ powercfg /batteryreport                      OS-generated, lifetime    [S3]
```

These are views of one stack, so agreement between them is weak evidence while disagreement is a useful signal. One mechanism matters for the architecture: the battery class can hold a request open until the power state changes, a capacity threshold is crossed, the battery tag changes or a timeout expires, which lets a monitor avoid fixed-interval polling \[S7\].

### 4.2 Five availability classes

| Class | Meaning | UI treatment |
| --- | --- | --- |
| Guaranteed | Always answerable, though “unknown” is a legitimate answer | Shown plainly |
| Common | Present on most modern laptops; capability-check per battery | Source chip on demand |
| Device-dependent | Depends on firmware, driver or OEM; absence is normal | “Not reported by this battery”, never blank or zero |
| Derived | Computed by the app from other values or history | “Derived” or “Inferred” chip, evidence one tap away |
| Unavailable | No supported Windows API | Not shown |

### 4.3 The data matrix

| Domain | Data point | Source | Class | Notes |
| --- | --- | --- | --- | --- |
| Identity | Battery present, platform role | GetSystemPowerStatus; PowerDeterminePlatformRole | Guaranteed | Desktops report no system battery; a USB UPS may still appear as a battery |
| Identity | Battery list (multi-battery) | Battery-class device interfaces; WinRT Battery | Common | Handle nulls: WinRT properties return null when the battery is absent or a value is unreported \[S8\] |
| Identity | Name | BatteryDeviceName \[S5\]; Win32\_Battery.Name | Common |  |
| Identity | Manufacturer | BatteryManufactureName \[S5\]; Win32\_PortableBattery | Common | WMI strings are sometimes junk codes (community reports) |
| Identity | Serial number, unique ID | BatterySerialNumber, BatteryUniqueID \[S5\] | Device-dependent | Unique ID is not meant for display \[S5\]; hash it |
| Identity | Chemistry, rechargeable, system battery | BATTERY\_INFORMATION \[S4\]; WMI enumeration \[S10\] | Common | Show as reported |
| Identity | Manufacture date | BatteryManufactureDate \[S5\] | Device-dependent |  |
| Identity | Firmware version, cell count, cell voltages | none | Unavailable |  |
| Capacity | Design capacity | DesignedCapacity \[S4\]; BatteryReport \[S8\] | Common | Units caveat in §4.4 |
| Capacity | Full-charge capacity | FullChargedCapacity \[S4\]; BatteryReport \[S8\] | Common | Win32\_Battery reports 0 when unsupported \[S10\] and is often blank in practice |
| Capacity | Remaining capacity | BATTERY\_STATUS.Capacity \[S6\] | Common | An “unknown capacity” sentinel exists \[S6\] |
| Capacity | Health % | full-charge ÷ design | Derived | See §4.5 |
| Capacity | Cycle count | BATTERY\_INFORMATION.CycleCount \[S4\]; powercfg report | Device-dependent | Zero means “no counter” \[S4\] |
| Capacity | Equivalent full cycles | Σ discharged energy ÷ full-charge capacity | Derived | Observed since first run only |
| Capacity | Lifetime capacity history | powercfg report \[S3\] | Common | Granularity is chosen by Windows |
| Capacity | Remaining life, forecasts | trend model | Derived | Gated (D7) |
| Capacity | Deep-discharge events | collector | Derived | Observed only |
| Electrical | Voltage | BATTERY\_STATUS.Voltage, mV \[S6\] | Common | Unknown-voltage sentinel \[S6\] |
| Electrical | Charge or discharge power | BATTERY\_STATUS.Rate \[S6\]; BatteryReport \[S8\] | Common | Positive charging, negative discharging; some batteries report discharge only \[S6\] |
| Electrical | Current | ≈ 1000 × mW ÷ mV | Derived |  |
| Electrical | Internal resistance, gauge state of health | none | Unavailable |  |
| Thermal | Battery temperature | BatteryTemperature, tenths of a kelvin \[S5\] | Device-dependent | Unsupported levels fail with ERROR\_INVALID\_FUNCTION \[S5\]; often absent on laptops (verify in SP2) |
| Thermal | Thermal trend | history of the above | Derived | Only if temperature exists |
| Thermal | CPU, GPU and skin temperatures | vendor drivers | Unavailable | Out of scope: no kernel drivers |
| Charging | AC online, charging, discharging, critical | BATTERY\_STATUS.PowerState \[S6\]; GetSystemPowerStatus | Guaranteed |  |
| Charging | Percent | capacities, or GetSystemPowerStatus | Guaranteed |  |
| Charging | OS runtime estimate | BatteryEstimatedTime \[S5\] | Common | Inaccurate on some systems; no change notification \[S5\] |
| Charging | Time to full | CIM\_Battery.TimeToFullCharge \[S10\]; own model | Device-dependent, then Derived | The property is documented but often empty in practice (verify in SP2); learn from history |
| Charging | Charger type, wattage | none | Unavailable |  |
| Charging | Charge phase; OEM charge limit active | power versus state of charge; plateau detection | Derived | Inferred, never asserted |
| Context | Battery Saver, power mode | GetSystemPowerStatus; power-setting notifications | Common |  |
| Context | Sleep, resume, shutdown gaps | power broadcast notifications | Guaranteed | Needed to mark gaps in history |
| Peripherals | BLE device battery | GATT Battery Service and Battery Level \[S11\] | Device-dependent | The device must expose it |
| Peripherals | Classic Bluetooth headsets | Windows-surfaced battery property | Device-dependent | Undocumented path; SP4 |
| Peripherals | Game controllers | Windows.Gaming.Input, XInput | Device-dependent | SP4 |
| Peripherals | USB UPS | battery class via a HID UPS driver | Device-dependent | SP5 |
| Peripherals | Vendor wireless mice and keyboards | vendor protocols | Unavailable |  |
| Peripherals | Phones, power banks | none | Unavailable |  |
| System | Per-app energy use | SRUM via `powercfg /srumutil` \[S3\] | Device-dependent | Elevation needs validating; Future |

### 4.4 What “cross-check” should mean

1. **Normalise units first.** Capacity and rate are mWh and mW unless the relative-units flag is set \[S4\]. Some devices report mAh, and Microsoft suggests values below about 4,400 are probably mAh \[S9\].
2. **Per-field source priority** (battery class, then WinRT, then WMI, then a powercfg snapshot), with the winning source recorded.
3. **Plausibility bounds.** Wide guard rails on voltage, power and capacity. Out-of-range values are flagged, never silently “fixed”.
4. **Conservation check.** Integrate power over 5–10 minutes and compare it with the change in remaining capacity. This is independent of any single API. Starting tolerance ±15%; a violation raises a “gauge inconsistent” flag.
5. **Disagreement badge** when two independent static sources differ by more than 2% (for example battery class versus a powercfg snapshot).
6. **Never invent.** Absent stays absent.

### 4.5 Health, forecasts and honesty

Health % is full-charge capacity divided by design capacity. Microsoft’s WMI documentation describes end of life as typically below 80% of design capacity \[S10\], which gives us a cited reference line and four plain-language bands: 90% and above Excellent, 80–89% Good, 70–79% Worn, below 70% Heavily worn.

Forecasting rules: show a trend only with at least 8 capacity points spanning at least 28 days; forecast only with at least 12 points; never project further ahead than the observed span (hard cap 12 months); always draw a band and label it “Estimated trend”. Detect and annotate recalibration steps (jumps of 3% or more within 24 hours) instead of smoothing them away. Every threshold here is a starting value to be tuned in SP6.

## 5. The ideal stack

| Layer | Pick | Why | Alternative |
| --- | --- | --- | --- |
| Runtime | .NET 10 LTS, C# 14 | Supported to Nov 2028 \[S2\] | .NET 11, which the same page lists to Nov 2028 |
| UI | Avalonia 12.x | Skia-drawn UI with direct canvas access for custom controls \[S15\]; Avalonia 12 targets .NET 10 and SkiaSharp 3.0 and shipped in April 2026 \[S12\] | WPF on .NET 10 |
| MVVM | CommunityToolkit.Mvvm with compiled bindings (the Avalonia 12 default \[S12\]) | Source-generated and trim-friendly | ReactiveUI |
| Win32 and WinRT interop | CsWin32 for SetupDi and DeviceIoControl; Windows TFM projections for WinRT battery and Bluetooth | Typed calls instead of hand-written P/Invoke | Hand-rolled P/Invoke |
| Storage | SQLite in WAL mode via Microsoft.Data.Sqlite | One writer (the collector), many readers (the UI) | LiteDB |
| Charts | In-house Skia chart kit | One renderer drives screen, SVG, PDF and PNG | LiveCharts2 or ScottPlot: faster start, but glow and exports differ |
| Effects | SkiaSharp runtime shaders (SkSL) for scanlines, bloom and grain | Theme-selectable layers | Pre-rendered overlay textures |
| Parsing | System.Xml.Linq for XML, AngleSharp for HTML | Standard, no native dependencies | HtmlAgilityPack |
| Exports | System.Text.Json (source-generated), CSV, HTML templates, PDF via QuestPDF over a Skia canvas, PNG via Skia | Check QuestPDF’s licence terms against an open-source project before committing | PDFsharp (MIT) |
| Notifications | Windows app notifications | Validate unpackaged behaviour (SP8) |  |
| Packaging | MSIX (Store), portable ZIP, winget |  | MSI |
| Testing | xUnit v3, snapshot tests, Avalonia headless platform, BenchmarkDotNet | Avalonia documents headless, offscreen rendering with the Skia renderer \[S15\] |  |
| Supply chain | GitHub Actions, central package management, lock files, NuGet signature validation | Avalonia disclosed a security incident on 22–23 Oct 2026: an attacker reached its website CMS, 39 NuGet publish attempts were rejected, no tampering was found and it says no customer action is needed (investigation ongoing) \[S13\]. Pin and verify regardless |  |

Two stack-wide rules. First, ship ReadyToRun builds with trimming for the UI and evaluate NativeAOT for the collector (SP9); the UI and collector share the same provider and storage libraries. Second, no kernel drivers and no elevation. Hardware-monitor libraries that load a ring-0 driver trade away user trust and antivirus friendliness for data this app does not need (my assessment).

## 6. Choosing the UI framework

### 6.1 What the evidence says

Cells marked \* are my assessment, not a sourced fact.

|  | WinUI 3 | WPF | Avalonia | Uno Platform |
| --- | --- | --- | --- | --- |
| Where it is (Nov 2026) | Windows App SDK 2.x; stable 2.6.5 shipped 2 Nov 2026 \[S16\] | Ships with .NET; the Fluent theme arrived in .NET 9, a release focused on visual capability \[S17\] | Avalonia 12 shipped April 2026 \[S12\] | Uno 7; Skia is the default renderer \[S18\] |
| OS floor | Compatible to Windows 10 1809, but Microsoft supports it only on Windows releases still in support \[S16\] | Windows 10/11 on .NET 10 \[S1\] | Windows 11 24H2 Tier 1; Windows 10 22H2 Tier 2 \[S14\] | The Windows App SDK head follows WinUI; the Skia desktop head uses a Win32 shell \[S18\] |
| Servicing rhythm | Each major gets about 12 months (2.0 ends 29 Apr 2027) and majors can arrive every six months \[S16\] | Follows the .NET cadence \[S2\] | Frequent minors; the 11-to-12 major took 1,007 days \[S12\] | Vendor-driven; 7.0 removed the native renderers \[S18\] |
| Rendering model | Native WinUI composition | WPF DirectX pipeline\* | Skia canvas, with direct access through ICustomDrawOperation \[S15\] | Skia on the desktop head, native WinUI on the Windows App SDK head \[S18\] |
| Custom effects | GPU compositor effects; custom pixel shaders need Direct2D or D3D interop\* | HLSL pixel shaders on any element\* | Skia shaders and render-thread custom visuals \[S15\] | Skia canvas element \[S18\] |
| Animation cost | Compositor-driven, lowest app CPU\* | UI-thread animation clock on an older pipeline\* | Render-thread composition animations \[S15\]; the vendor says animation processing is disabled for invisible visuals \[S12\] | Skia immediate mode with repaint control \[S18\] |
| Accessibility | Native UI Automation, strongest\* | Mature UI Automation\* | Needs validating with Narrator (SP8)\* | Vendor lists accessibility and IME as work in progress \[S18\] |
| One renderer for screen and exports | Awkward seam\* | Awkward seam\* | Native fit \[S15\] | Good on the Skia head \[S18\] |

### 6.2 Scoring

Scores are 1–5, weights sum to 100, and both are my judgement. The weights encode what this app is: a visual-identity product with exports that must match the screen.

| Criterion | Weight | WinUI 3 | WPF | Avalonia | Uno |
| --- | --- | --- | --- | --- | --- |
| Visual ceiling and custom rendering | 20 | 4 | 4 | 5 | 4 |
| Animation energy cost | 10 | 5 | 2 | 3 | 3 |
| Windows integration | 10 | 5 | 4 | 3 | 3 |
| Runtime theming | 10 | 3 | 4 | 5 | 4 |
| One renderer for screen and exports | 10 | 2 | 2 | 5 | 4 |
| Startup and memory | 8 | 3 | 4 | 3 | 3 |
| Accessibility | 8 | 5 | 4 | 3 | 3 |
| Ecosystem and learning resources | 8 | 3 | 5 | 4 | 3 |
| Longevity and vendor risk | 8 | 3 | 3 | 4 | 3 |
| Distribution and updates | 4 | 4 | 4 | 3 | 3 |
| Development velocity | 4 | 3 | 5 | 4 | 3 |
| **Weighted score (out of 100)** | **100** | **74** | **73** | **80** | **68** |

The gap is small. Re-weight toward Windows integration and accessibility and WinUI 3 overtakes Avalonia; re-weight toward development speed and WPF does. That is why the recommendation below is conditional.

### 6.3 Recommendation, and when it flips

**Avalonia 12 on .NET 10, conditional on spike SP1.** Its decisive advantage is architectural: the chart kit, the hero visual and the shader layers are written once against Skia and then drive the live UI, SVG, PDF and PNG exports. Its costs are real: less native polish, accessibility that must be proven, and a smaller Windows-specific ecosystem.

- **Why not WinUI 3.** It is the best Windows citizen, but this app deliberately avoids the platform look, so that strength buys little. Custom shader work needs interop (my assessment), and the Windows App SDK’s short servicing windows mean you must keep moving \[S16\].
- **Why not WPF.** It is the safest, fastest to start and best documented. It is also at maintenance pace, its animation and effects pipeline is the oldest of the four (my assessment), and charts plus exports sit behind a Skia seam. **Choose WPF if SP1 shows Avalonia missing the energy or stability targets, or if you value time-to-first-pixel over the unified renderer.**
- **Why not Uno.** Multi-platform reach is a cost this app doesn’t need. On Windows it is either native WinUI with no Skia, or the Skia head with its listed accessibility and IME gaps \[S18\].

### 6.4 SP1 pass criteria (proposed, tune after measuring)

- Cold start to first paint at most 2 s on the reference laptop; hidden or minimised window at roughly 0% CPU.
- Standard render tier adds at most about 1 W over an idle baseline and Eco at most about 0.2 W, measured as extra discharge on battery over 10 minutes.
- Narrator reads the shell navigation, the hero verdict and one chart’s data table.
- Runtime theme swap under 300 ms with no layout jump.
- No blocking bug in tray, autostart, notifications or high-DPI behaviour.

## 7. Recommended architecture

### 7.1 Shape

```
┌──────────────────────── Monogatari (Avalonia UI process) ────────────────────────┐
│ Views · ViewModels · Theme engine · Motion & render policy · Tray · Overlay        │
├────────────────────────────────────────────────────────────────────────────────────┤
│ Application services: BatteryHub · History · Reports · Insights · Notifications    │
├──────────────┬──────────────┬───────────────┬──────────────┬───────────────────────┤
│ Analytics    │ Report       │ Export engine │ Chart kit    │ Theme model           │
│ (pure logic) │ parser       │               │ (Skia)       │ (data only)           │
├──────────────┴──────────────┴───────────────┴──────────────┴───────────────────────┤
│ Core: models · units · provenance · metric definitions (no dependencies)            │
├───────────────────────────────┬────────────────────────────────────────────────────┤
│ Storage (SQLite, WAL)         │ Provider layer: BatteryClass · WinRT · PowerStatus │
│                               │ · WMI · SMBIOS · Peripherals · UPS                 │
└───────────────────────────────┴────────────────────────────────────────────────────┘

Monogatari.Collector (headless, per user, autostart)
  = Provider layer + Storage + Core + rollup jobs ──writes──► SQLite ◄──reads── UI
```

### 7.2 Component decisions

**UI.** Avalonia 12 with MVVM. One shell window with a left rail, a tray icon and an optional overlay window. Screens: Dashboard, Details, Analytics, Reports, Devices, Themes, Settings, plus an Expert drawer. A render-policy service sets frame caps and effect tiers from power source, Battery Saver, window visibility and the OS animation setting. The hero is a custom-drawn Skia control.

**Battery providers.** One contract (`IBatteryProvider`). Every value is a `Reading<T>` carrying value, availability, source and timestamp. The battery-class provider is primary and uses the blocking wait \[S7\]; WinRT and power-status providers are fallbacks; WMI and SMBIOS supply identity and cross-checks; peripherals are separate providers. Each provider is isolated behind timeouts and a circuit breaker so one bad driver cannot take the app down.

**Data collection.** A headless collector reuses the provider and storage libraries. Event-driven with an adaptive heartbeat, gap markers on sleep, shutdown and clock changes, SQLite in WAL mode. Retention: raw samples 14 days, 5-minute rollups 180 days, hourly rollups 3 years, daily rollups kept.

**Analytics.** A pure, deterministic library with a written metric dictionary: sessions, charge curves, learned time-to-full, trend and forecast gating, rule-based insights with evidence. No machine learning and no generated text. The spec’s “avoid hallucinations” becomes “nothing is generated”.

**Theme engine.** Three token layers (primitive, semantic, component) plus effect layers and motion profiles. `.mtheme` packs are data only (JSON, fonts, preview) and validated on import. The same tokens feed the UI, the charts and the exports.

**Report parser.** Acquire (generate XML through powercfg, or import a file), detect format and Windows build, map to one `BatteryReportModel`, validate, then merge into history with the provenance “ImportedReport”. Partial results with warnings, never a crash.

**Export engine.** `ReportModel` to renderers for JSON, CSV, HTML, PDF and a PNG share card. All share the chart kit and theme tokens, output is deterministic for snapshot tests, and redaction of serials and computer name is on by default for shared files.

## 8. Feature matrix

| Area | Feature | MVP | 1.0 | Future |
| --- | --- | --- | --- | --- |
| Data | Battery-class provider with WinRT and power-status fallbacks; provenance on every value | ✓ |  |  |
| Data | Multiple batteries | list view | aggregate plus per-battery detail |  |
| Data | WMI and SMBIOS cross-checks, disagreement badges | Expert only | ✓ |  |
| Data | USB UPS shown as a battery | if exposed | polished |  |
| Data | BLE batteries, game controllers |  | ✓ |  |
| Data | OEM adapters (vendor WMI for temperature and cycles) |  |  | ✓ |
| Data | Per-app energy (SRUM) |  |  | ✓ |
| History | Headless collector, SQLite, retention | ✓ |  |  |
| History | Instant backfill from the powercfg XML report | ✓ |  |  |
| History | Day and week charts | ✓ |  |  |
| History | Month and year charts, rollups |  | ✓ |  |
| History | Database export and import, delete-all |  | ✓ |  |
| Dashboard | Hero: percent, state, runtime, health verdict | ✓ |  |  |
| Dashboard | State-reactive animation and render policy (Cinematic, Standard, Eco, Static) | ✓ |  |  |
| Dashboard | Devices strip |  | ✓ |  |
| Dashboard | Insight cards with evidence | 5 rules | 12 rules |  |
| Details | Grouped details with class chips and “Not reported” states | ✓ |  |  |
| Details | Diagnostic mode (raw values, provider health) | ✓ |  |  |
| Details | Expert panels (WMI, device tree, drivers, powercfg output) |  | ✓ |  |
| Details | Device dossier export (redacted) | ✓ |  |  |
| Analytics | Health trend | ✓ |  |  |
| Analytics | Sessions, charge curves, heatmap, learned time-to-full |  | ✓ |  |
| Analytics | Forecast bands (gated) |  | ✓ |  |
| Analytics | High-load session markers |  | ✓ |  |
| Analytics | Game and app attribution |  |  | ✓ |
| Reports | Generate a report in-app (XML) and import XML | ✓ |  |  |
| Reports | HTML import |  | ✓ |  |
| Reports | Compare reports over time |  | ✓ |  |
| Themes | Token engine, runtime swap, two themes (Neon Tokyo, Amber Terminal) | ✓ |  |  |
| Themes | Three more built-ins, Theme Studio, `.mtheme` import and export, contrast linter |  | ✓ |  |
| Themes | Theme sharing hub |  |  | ✓ |
| Story | Chronicle | basic milestone cards |  | full narrative timeline |
| Story | PNG share card |  | ✓ |  |
| Shell | Tray icon (static, percentage in the tooltip), autostart, single instance | ✓ |  |  |
| Shell | Live themed tray glyph |  | ✓ |  |
| Shell | Desktop overlay widget |  | ✓ |  |
| Shell | Windows 11 Widgets board |  |  | ✓ |
| Notifications | Low, critical, full and health-update alerts in one voice | ✓ |  |  |
| Notifications | Three voices, thresholds, quiet hours |  | ✓ |  |
| Export | JSON and CSV | ✓ |  |  |
| Export | HTML and PDF |  | ✓ |  |
| Platform | Keyboard navigation, reduced motion, high contrast, English strings | ✓ |  |  |
| Platform | Accessibility audit, localisation (Japanese first) |  | ✓ |  |
| Platform | Portable ZIP | ✓ |  |  |
| Platform | MSIX and Store, winget, auto-update |  | ✓ |  |

## 9. Biggest impact for the least effort

Impact is visual and UX impact on a 1–5 scale. Effort is S (days), M (one to three weeks) or L (a month or more) for one developer. Both are judgement.

| Rank | Feature | Impact | Effort | Why |
| --- | --- | --- | --- | --- |
| 1 | Health ring with a plain-language verdict | 5 | S | A beginner understands the battery’s condition in a second; the 80% reference line is Microsoft’s own \[S10\] |
| 2 | Instant history from the powercfg report | 5 | M | “Your battery’s story so far” on first launch instead of an empty chart; the parser is needed anyway \[S3\] |
| 3 | Hero battery with state-reactive motion | 5 | M | The screen everyone screenshots: charging pulse, low-battery alert glow, calm idle |
| 4 | Theme token engine, two flagship themes, crossfade swap | 5 | M | Delivers “theme first” early; every later screen inherits it |
| 5 | Render-policy tiers | 4 | S | Invisible, but a battery app that respects the battery earns trust |
| 6 | Tray icon with a themed live percentage | 4 | S | Constant presence for very little code |
| 7 | Insight cards with “why am I seeing this” | 4 | S | Turns numbers into meaning; rule-based, so it stays honest |
| 8 | PNG share card (“battery passport”) | 4 | S | Reuses the chart kit and themes; a natural sharing loop |
| 9 | Scanline and bloom effect layer | 4 | S–M | Gives Amber Terminal its soul; cheap once the Skia pipeline exists |
| 10 | Desktop overlay widget | 5 | M | “Wallpaper Engine of battery monitoring” in one feature; reuses the hero |
| 11 | Chronicle | 5 | M | The brand-defining feature; needs the events pipeline |

**Poor ratio, defer:** the full Theme Studio editor (impact 4, effort L), PDF export (3, M–L), forecasts (3, M, plus a credibility risk), per-app energy via SRUM (4, L), Windows 11 Widgets (3, L), OEM adapters (3, L), HTML report import (2, M).

## 10. Spikes, gates and the decisions I need

Run these before committing the build plan. Each is small and ends in a written finding.

| Spike | Question it answers | Output | Gate |
| --- | --- | --- | --- |
| SP1 | Does Avalonia meet the energy, start-up and accessibility targets against WPF (WinUI 3 optional)? | Measured table and a go/no-go | G1: UI stack |
| SP2 | Which fields do real batteries expose: temperature, cycle count, dates, WMI root classes? | Raw dumps from at least three devices via a Probe tool | G2: data model |
| SP3 | How stable are the powercfg XML and HTML across Windows builds and locales? | Fixture corpus and schema map | G2 |
| SP4 | What do Bluetooth devices, controllers and HID devices report? | Probe results and a compatibility note |  |
| SP5 | Does a USB UPS appear through the battery class, and what happens on power loss? | Probe results |  |
| SP6 | Do the trend and forecast thresholds hold up on real history? | Tuned thresholds | G3: forecasts in 1.0? |
| SP7 | Do Skia SVG and PDF output and the PDF layout library hit fidelity targets, and is the licence acceptable? | Sample reports |  |
| SP8 | Do tray, autostart, notifications, single-instance, quiet-hours detection and Narrator work unpackaged and packaged? | Checklist | G4: packaging |
| SP9 | What does the collector cost in energy? | Discharge A/B result |  |

**Decisions I need from you**

1. Decided (15 Dec 2026): Windows 7, 8 and 8.1 are dropped (D1).
2. Run `powercfg /batteryreport /output battery-report.xml /xml` and the plain `powercfg /batteryreport` on your laptop and share both files. They unblock SP3 and give the parser real data.
3. Decided: the repository is public and open source from day one on GitHub under Apache-2.0 (confirmed 15 Dec 2026, Handbook §11.2). Monetisation and a Store listing are still open.

## 11. Sources

All opened on 29 Nov 2026.

- &#91;S1\] .NET 10 supported OS versions — https://github.com/dotnet/core/blob/main/release-notes/10.0/supported-os.md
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
- &#91;S16\] Windows App SDK release channels — https://learn.microsoft.com/windows/apps/windows-app-sdk/release-channels
- &#91;S17\] What’s new in WPF for .NET 9 — https://learn.microsoft.com/dotnet/desktop/wpf/whats-new/net90
- &#91;S18\] Uno Platform Skia renderer — https://platform.uno/docs/articles/features/using-skia-rendering.html
