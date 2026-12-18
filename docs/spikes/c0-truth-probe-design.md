# C0 design — provider abstraction, dossier schema, redaction rules, sample output

Status: proposed, 17 Dec 2026. Companion to [c0-truth-probe-plan.md](c0-truth-probe-plan.md); task numbers (C0-nn), questions (Q1 to Q12) and references ([R1] to [R12]) are defined there. This is a design: the Probe does not exist yet, and section 7 lists which privacy checks run today.

**What has been checked.** The code in section 2 was compiled inside the real `Monogatari.Core` and `Monogatari.Providers.Windows` projects with the repository's `Directory.Build.props` (warnings as errors, SDK 10.0.116); the three third-party analyzers were not available offline, so expect a few more messages from them. The schema was validated against both samples and rejects the bad variants listed in section 8; PowerShell 7.4.6 `Test-Json` (on Linux) and Python `jsonschema` agree on them. The raw bytes in the laptop sample are decoded by the compiled decoder to the same values as the parsed fields. **Not checked:** anything that needs Windows, CsWin32 output, or the BannedSymbols syntax.

## 1. Principles

1. **Read only.** No source changes a setting or sends a set request. The device handle interface has the three read queries and nothing else.
2. **Raw first.** Every native call is kept with its bytes. Parsed values can be derived again from the bytes, and verification does exactly that.
3. **Failures are data.** An expected failure becomes an `Availability` value and a call outcome. Exceptions are for bugs.
4. **Default deny.** A field that is not in the catalogue cannot be written. Identifier fields never carry a value.
5. **No network, by the compiler.** The Probe and the providers cannot reference HTTP or socket types (C0-02).
6. **One catalogue** drives the code, the schema, the redaction and the field-availability table.
7. **Deterministic output.** The same capture gives the same bytes.

## 2. Battery provider abstraction

### 2.1 Layers and where they live

The allowed references come from the architecture test: Core references nothing; Providers.Windows and Reports reference Core; Diagnostics references Core, Providers.Windows and Reports; the Probe references Core, Providers.Windows and Diagnostics. CsWin32 is allowed in Providers.Windows and Diagnostics only.

```text
Monogatari.Probe            command line only
Monogatari.Diagnostics      ProbeRunner -> DossierBuilder -> Redactor -> Canary -> Serialiser -> file
                            EnvironmentReader (facts for the environment section), Verifier
 |-- IProbeSource implementations
 |     power-status      Providers.Windows   GetSystemPowerStatus
 |     battery-class     Providers.Windows   IBatteryClassPort -> Win32BatteryClassPort | ReplayBatteryClassPort
 |     winrt-battery     Providers.Windows   Windows.Devices.Power
 |     powercfg-report   Reports             runner, shape, scrub
Monogatari.Core             Reading<T>, Availability, SourceKind, Provenance (existing)
                            Probing: ProbeValue, FieldCatalogue, CallRecord, FieldReading, DeviceCapture,
                                     SourceCapture, IProbeSource, ProbeContext, ICanarySink
```

### 2.2 The product contract does not change

The `IBatteryProvider` of the technical design (section 4.1: discover, read static, watch) stays as the contract for the app and the collector. C1 implements it on the same ports and decoders, so nothing written in C0 is thrown away. `IProbeSource` is the **capture** contract: it returns everything a source can say, failures and raw bytes included, which the product contract deliberately hides.

### 2.3 Probe contracts (Monogatari.Core)

`Reading<ProbeValue>` reuses the existing `Reading<T>`. `Provenance.Detail` carries the API and level, for example `IOCTL_BATTERY_QUERY_INFORMATION/BatteryInformation`.

```csharp
namespace Monogatari.Core.Probing;

public abstract record ProbeValue
{
    private ProbeValue()
    {
    }

    public sealed record Whole(long Value) : ProbeValue;

    public sealed record Number(double Value) : ProbeValue;

    public sealed record Text(string Value) : ProbeValue;

    public sealed record Flag(bool Value) : ProbeValue;

    public sealed record Bits(IReadOnlyList<string> Values) : ProbeValue;
}
```

```csharp
using Monogatari.Core.Readings;

namespace Monogatari.Core.Probing;

public enum SourceStatus
{
    Ok,

    Partial,

    NoDevices,

    Unsupported,

    AccessDenied,

    Failed,

    TimedOut,

    Skipped,
}

public enum CallOutcome
{
    Succeeded,

    NotSupported,

    AccessDenied,

    DeviceGone,

    Timeout,

    Failed,
}

public enum DeviceClass
{
    SystemBattery,

    Ups,

    Aggregate,

    Unknown,
}

[Flags]
public enum ReadingRemarks
{
    None = 0,

    UnitsAmbiguous = 1,

    ImplausibleValue = 2,

    RelativeUnits = 4,
}

public sealed record CallRecord(string Api, string? Level, CallOutcome Outcome, int? NativeError, TimeSpan Elapsed, ReadOnlyMemory<byte> Output);

public sealed record FieldReading(string Field, Reading<ProbeValue> Reading, ReadingRemarks Remarks = ReadingRemarks.None, int? CallIndex = null);

public sealed record DeviceCapture(string Handle, DeviceClass Class, string? HardwareId, IReadOnlyList<CallRecord> Calls, IReadOnlyList<FieldReading> Fields);

public sealed record ProbeNote(string Code, string? Field = null);

public sealed record SourceCapture(string SourceId, SourceStatus Status, IReadOnlyList<DeviceCapture> Devices, IReadOnlyList<ProbeNote> Notes, TimeSpan Elapsed);
```

```csharp
using Monogatari.Core.Readings;

namespace Monogatari.Core.Probing;

public enum CanaryKind
{
    BatterySerial,

    BatteryUniqueId,

    DevicePath,

    ComputerName,

    UserName,

    ProfilePath,

    Sid,
}

public interface ICanarySink
{
    public void Add(CanaryKind kind, string value);
}

public sealed record ProbeOptions(int SampleCount = 1, TimeSpan SampleInterval = default, bool IncludePowercfg = true);

public sealed record ProbeContext(TimeProvider Clock, ICanarySink Canaries, ProbeOptions Options);

public sealed record ProbeSourceDescriptor(string Id, SourceKind Kind, string DisplayName, TimeSpan Timeout, bool StartsProcess = false);

public interface IProbeSource
{
    public ProbeSourceDescriptor Descriptor { get; }

    public ValueTask<SourceCapture> CaptureAsync(ProbeContext context, CancellationToken cancellationToken);
}
```

Design choices worth knowing:

- `CallRecord.Output` holds the bytes **before** redaction. Redaction belongs to the dossier builder, so a local capture stays replayable.
- `DeviceCapture.Handle` never leaves memory. The dossier uses `d0`, `d1` and so on.
- Notes are codes from a fixed vocabulary, never text from Windows.
- `IncludePowercfg` decides whether powercfg runs. It never puts report text in the dossier (plan, section 6, decision 3).
- `ICanarySink` lives in Core so that Providers.Windows, which references only Core, can report the sensitive strings it sees.
- Names avoid the repository's analyzer rules: `Whole` and `Bits` instead of `Integer` and `Set` (reserved words in other .NET languages), `ReadingRemarks` instead of a name ending in `Flags`, and explicit `public` on interface members.

### 2.4 The port seam (Monogatari.Providers.Windows)

The only place the battery class source touches Windows. The Win32 adapter maps `BatteryInformationLevel` to the generated enum **by name**, so no numeric value is typed by hand. The replay adapter serves recorded buffers and native errors.

```csharp
namespace Monogatari.Providers.Windows.BatteryClass;

public enum BatteryInformationLevel
{
    BatteryInformation,

    BatteryGranularityInformation,

    BatteryTemperature,

    BatteryEstimatedTime,

    BatteryDeviceName,

    BatteryManufactureDate,

    BatteryManufactureName,

    BatteryUniqueId,

    BatterySerialNumber,
}

public enum BatteryAccess
{
    ReadWrite,

    Read,

    AttributesOnly,
}

public readonly record struct BatteryInterface(int Ordinal, string Path, string HardwareId);

public readonly record struct PortReply(bool Succeeded, int NativeError, int BytesReturned, TimeSpan Elapsed);

public readonly record struct TagReply(PortReply Reply, uint Tag);

public readonly record struct OpenReply(PortReply Reply, IBatteryClassHandle? Handle);

public readonly record struct EnumerateReply(PortReply Reply, IReadOnlyList<BatteryInterface> Interfaces);

public readonly record struct BatteryWait(uint TimeoutMilliseconds, uint PowerState, uint LowCapacity, uint HighCapacity);

public interface IBatteryClassHandle : IDisposable
{
    public TagReply QueryTag(uint timeoutMilliseconds);

    public PortReply QueryInformation(uint tag, BatteryInformationLevel level, int atRate, Span<byte> output);

    public PortReply QueryStatus(uint tag, BatteryWait wait, Span<byte> output);
}

public interface IBatteryClassPort
{
    public EnumerateReply EnumerateInterfaces();

    public OpenReply Open(BatteryInterface target, BatteryAccess access);
}
```

### 2.5 The decoder (Monogatari.Providers.Windows)

Pure code over byte spans, so recorded buffers decode the same on any machine.

```csharp
public static class BatteryClassDecoder
{
    public const int InformationSize = 36;   // BATTERY_INFORMATION
    public const int StatusSize = 16;        // BATTERY_STATUS

    public static bool TryDecodeInformation(ReadOnlySpan<byte> raw, out BatteryInformationRaw value);
    public static bool TryDecodeStatus(ReadOnlySpan<byte> raw, out BatteryStatusRaw value);
    public static IReadOnlyList<string> CapabilityNames(uint capabilities);
    public static IReadOnlyList<string> PowerStateNames(uint powerState);
}
```

Layouts, as the documentation gives them [R1] [R2] (little-endian, natural alignment):

| BATTERY_INFORMATION | Offset | Size |
| --- | --- | --- |
| Capabilities | 0 | 4 |
| Technology | 4 | 1 |
| Reserved | 5 | 3 |
| Chemistry | 8 | 4 |
| DesignedCapacity | 12 | 4 |
| FullChargedCapacity | 16 | 4 |
| DefaultAlert1 | 20 | 4 |
| DefaultAlert2 | 24 | 4 |
| CriticalBias | 28 | 4 |
| CycleCount | 32 | 4 |

| BATTERY_STATUS | Offset | Size |
| --- | --- | --- |
| PowerState | 0 | 4 |
| Capacity | 4 | 4 |
| Voltage | 8 | 4 |
| Rate (signed) | 12 | 4 |

Capability bits [R1]: `0x80000000` system battery, `0x40000000` capacity relative, `0x20000000` short term, `0x00000001` set-charge supported, `0x00000002` set-discharge supported. Power-state bits [R3]: `0x1` on line, `0x2` discharging, `0x4` charging, `0x8` critical.

### 2.6 How outcomes become Availability

The five existing `Availability` values are kept as they are (a contract test locks them).

| Situation | Call outcome | Availability |
| --- | --- | --- |
| A valid value came back | succeeded | Available |
| A documented "unknown" marker came back | succeeded | NotReported |
| Cycle count is zero (no counter) [R1] | succeeded | NotReported |
| An optional level answers `ERROR_INVALID_FUNCTION` | notSupported | NotReported |
| The API or class does not exist here, or the source has no such property | none | Unsupported |
| Windows refused access | accessDenied | Failed (and the source status is `accessDenied`) |
| The device vanished during the read | deviceGone | Failed |
| The call was too slow | timeout | Failed |
| Any other error | failed | Failed, native code kept |
| The value comes from an earlier sample | none | Stale (sampling and watch only) |

The `accessDenied` row is the direct evidence for Q1.

### 2.7 Sources in v0.0.1

| Source id | Kind | Reads | Needs | Limit |
| --- | --- | --- | --- | --- |
| `power-status` | PowerStatus | `GetSystemPowerStatus` | nothing | 2 s |
| `battery-class` | BatteryClass | SetupAPI enumeration, three read IOCTLs | access to the device (Q1) | 10 s |
| `winrt-battery` | WinRt | `Windows.Devices.Power` reports | nothing expected | 10 s |
| `powercfg-report` | ReportSnapshot | `powercfg /batteryreport /xml` | starts a process | 60 s |

`EnvironmentReader` is not a source: it returns the facts for the `environment` section. **Not in v0.0.1:** WMI, SMBIOS, peripherals, the aggregate system battery state call, HTML report parsing.

### 2.8 Runner rules

- Sources run one after another in the order above, slowest last, each with its own timeout and the run's cancellation token.
- The runner catches any exception from a source and records source status `failed` with the note code `runner.exception`. No message, type name or stack is kept.
- Sampling: the first pass reads everything; later passes read live fields only.
- Time comes from `TimeProvider`. `BannedSymbols.txt` already bans direct use of the system clock.
- A source reports every sensitive string it sees to `ICanarySink` as it goes.

### 2.9 Replay

`ReplayBatteryClassPort` is built from the `calls` of a dossier, by level and sample, and returns the recorded bytes and native errors. It serves the provider tests, the verifier's self-consistency check and, later, the app's `ReplayProvider`. A capture that goes into a dossier and out through replay must give the same readings; C0-15 tests that.

## 3. Field catalogue

27 fields. This table defines the 27-field contract. The JSON schema enforces the corresponding value kinds. C0-02 must keep the C# FieldCatalogue consistent with this contract; automatic generation is not yet implemented.

The powercfg report is kept as a report in v0.0.1 and is not decoded into fields. "Expected from" is a prediction (see the plan's table), not a result.

| Id | Kind | Unit | Treatment | Meaning | Expected from |
| --- | --- | --- | --- | --- | --- |
| `batteryPresent` | Flag |  | Public | A battery is present | power-status, battery-class, winrt-battery |
| `capabilities` | Bits |  | Public | Battery class capability bits, by name | battery-class |
| `capacityUnit` | Text |  | Public | Units of the capacity fields: mWh or relative | battery-class (derived) |
| `technology` | Text |  | Public | Primary (nonrechargeable) or secondary (rechargeable) | battery-class |
| `chemistry` | Text |  | Public | Four-character chemistry code, as returned | battery-class |
| `manufacturer` | Text |  | Public | Battery manufacturer name | battery-class |
| `deviceName` | Text |  | Public | Battery model name | battery-class |
| `manufactureDate` | Text |  | Coarsened | Year and month only (YYYY-MM) | battery-class |
| `uniqueId` | Text |  | Identifier | Battery unique ID string; removed in Public mode | battery-class |
| `serialNumber` | Text |  | Identifier | Battery serial number; removed in Public mode | battery-class |
| `designCapacity` | Whole | mWh | Public | Capacity when new | battery-class, winrt-battery |
| `fullChargeCapacity` | Whole | mWh | Public | Capacity when fully charged now | battery-class, winrt-battery |
| `remainingCapacity` | Whole | mWh | Public | Capacity remaining now | battery-class, winrt-battery |
| `defaultAlert1` | Whole | mWh | Public | Manufacturer low-battery level | battery-class |
| `defaultAlert2` | Whole | mWh | Public | Manufacturer warning level | battery-class |
| `criticalBias` | Whole | mWh | Public | Bias subtracted so that zero means critical | battery-class |
| `cycleCount` | Whole | cycles | Public | Charge/discharge cycles (zero means no counter) | battery-class |
| `powerState` | Bits |  | Public | onLine, discharging, charging, critical | battery-class |
| `acOnline` | Flag |  | Public | Mains power is connected | power-status |
| `voltage` | Whole | mV | Public | Present voltage | battery-class |
| `rate` | Whole | mW | Public | Signed: positive charging, negative discharging | battery-class, winrt-battery |
| `temperature` | Number | degC | Public | Battery temperature | battery-class |
| `estimatedRuntime` | Whole | s | Public | Estimated remaining run time | battery-class, power-status |
| `chargePercent` | Whole | % | Public | Charge percentage as the source reports it | power-status |
| `batteryFlag` | Bits |  | Public | PowerStatus battery flag bits, by name | power-status |
| `batterySaver` | Flag |  | Public | Battery saver is on | power-status |
| `reportedStatus` | Text |  | Public | Status word from the WinRT battery report | winrt-battery |

## 4. Dossier schema 0.1

File: `docs/schemas/dossier.schema.json` (JSON Schema 2020-12). Every object has `additionalProperties: false`, so a new field needs a schema change.

| Key | Contents |
| --- | --- |
| `schema` | `name` is `monogatari.dossier`, `version` matches `0.1.x` |
| `synthetic` | `true`, only in hand-written samples |
| `runId` | 16 random hex characters; not from the machine, and not a GUID (the scan forbids GUIDs) |
| `generator` | tool, version, .NET runtime string, process architecture |
| `run` | shifted start time, duration, options (`samples`, `intervalMs`, `powercfg`), token (`elevated`, `elevationType`) |
| `environment` | OS family, build, revision, architecture; `uiLanguage`; `platformRole`; manufacturer and model (nullable); `modernStandby`, `lidPresent`, `batteriesPresent` (nullable) |
| `sources` | one entry per source: id, kind, status, duration, notes (codes) |
| `devices` | `d0`, `d1`, ...: class, `hardwareId` without instance part, which sources saw it |
| `observations` | per source, device and sample: millisecond offset, `calls` (API, level, outcome, native error, microseconds, `rawHex`), and `fields` keyed by catalogue id |
| `reports.powercfg` | attempted, outcome, exit code, duration, XML size, `embedded` (always `false` in 0.1; there is no field for the report text), HTML size |
| `summary` | batteries found; for each field, the sources that returned an Available value |
| `redaction` | profile (`public` only), rules version, time shift flag, ledger of rule counts, canary counts |

A reading is `availability` plus, when Available or Stale, exactly one of `value` or a `redacted` rule id (never both; other availabilities carry neither), and optionally `unit`, `flags`, `detail` (API and level names or a short fixed phrase, under a restricted pattern) and `call` (the index into the observation's calls).

**What the schema enforces.** The field list is closed. Identifier fields (`serialNumber`, `uniqueId`) can never carry a value. `manufactureDate` must be `YYYY-MM`. Available and Stale need exactly one of `value` or `redacted`; NotReported, Unsupported and Failed have neither. `detail` cannot hold a backslash, a drive-letter path or a leading slash (other path shapes are left to the pattern scan). `rawHex` is lowercase hex. Report text cannot be included: `embedded` must be `false`. `redaction.profile` can only be `public`, and `canary.hits` can only be 0, so a file labelled local-full or reporting a canary hit never validates. The schema checks shape and labels, not whether a string is personal, and it enforces each field's declared value kind: Flag as boolean, Bits as an array of strings, Text as string, Whole as integer, and Number as number. Field-type restrictions apply when a value is present; redacted and unavailable readings retain their existing rules. These structural checks do not establish semantic correctness or privacy safety.

**When it is enforced.** Only when someone runs a validator by hand. Neither `verify-dossier.ps1` nor CI applies the schema until C0-13 (section 7).

**What verification adds** (C0-13, planned): the schema check; the extra scan patterns; every raw buffer decoded again and compared with the stored value; the plausibility of shifted dates; the redaction block.

**Versioning.** 0.x is unstable. A change that adds a field raises the minor number; a pattern or wording relaxation raises the patch number. The verifier accepts only the minor version it knows, and old files are migrated by a script, not by a promise. At 1.0 the schema follows semantic versioning.

## 5. Unit and plausibility rules

| Rule | Detail |
| --- | --- |
| Unit | The relative bit makes `capacityUnit` `relative` and adds `relativeUnits`; otherwise capacities are mWh [R1]. |
| Unknown values | The documented unknown markers for capacity, voltage, rate and time give NotReported. The constants come from the generated Win32 names, not from literals in our code. |
| Cycle count | Zero gives NotReported, because zero means no counter [R1]. |
| Probable mAh | Not relative and a capacity below about 4,400 sets `unitsAmbiguous` (technical design 4.2). Revisit with real data in C0-18. |
| Plausibility | Starting values from the technical design: pack voltage 2,500 to 30,000 mV; absolute power at most 400,000 mW; capacity 1,000 to 400,000 mWh; percent 0 to 100. A violation sets `implausibleValue`; the value stays as read. |
| Rate sign | Positive means charging and negative means discharging [R2]. A device that reports only magnitudes (H-06) is recorded as read and described in the findings, not corrected. |
| Strings | The name levels return UTF-16LE; the length comes from the bytes returned; a trailing NUL is trimmed; an odd-length buffer is Failed with a note code. Chemistry is four bytes: printable ASCII is kept, anything else becomes `?`. The documentation labels the chemistry column "Unicode" for a four-byte array [R1]; the raw bytes will settle it. |
| Dates | Manufacture date arrives as day, month and year and is written as year and month (R-09). |
| PowerStatus unknowns | A percent of 255 and a time of minus one are the unknown markers; both give NotReported. Confirm in C0-04. |

## 6. Redaction rules

**Status: planned.** Nothing in this section is implemented yet. C0-08 builds the report scrub; C0-12 builds the other rules, the canary check and the time shift.

### 6.1 Profiles

- **`public`** (the default). Everything below. The only profile the schema accepts and the only one the issue form is meant for.
- **`local-full`.** Keeps identifiers and finer dates for debugging on your own machine (it skips R-01, R-02, R-05, R-08, R-09 and R-10). The rules that say "never collected" still hold, so it still contains no paths, names or error text. It is written to `*.local.json`; the schema rejects it, and C0-12 adds the `.gitignore` entry (there is none today). The Probe prints a warning every time, and nothing offers it for upload.

### 6.2 Rules

Rule ids appear in `redaction.ledger` and in `redacted`. "Row" refers to the table in the technical design, section 17.1.

| Rule | What | Action |
| --- | --- | --- |
| R-01 | Battery serial number (`serialNumber`, any source) | Remove the value, set `redacted`, zero the matching raw bytes at the same length. Row: serial numbers. |
| R-02 | Battery unique ID (`uniqueId`) | Same as R-01. Row: unique IDs. |
| R-03 | Computer name, user name, domain, SIDs | Never collected as data. Held in memory as canaries; any occurrence in the output aborts the write. Row: computer and user names. |
| R-04 | Paths of every kind (drive letter, profile, UNC, temp), and the Probe's own output path, command line and arguments | Never serialised. A pattern hit aborts the write. Row: paths. |
| R-05 | Device interface paths and device instance IDs | In memory only. The dossier keeps `hardwareId` (enumerator and device ID, instance part dropped) and the refs `d0`, `d1`. |
| R-06 | System, board and chassis serial numbers, SMBIOS UUID, Windows product and machine IDs | Never collected. The GUID pattern is forbidden anywhere. Row: system serial number and UUID. |
| R-07 | Bluetooth and HID addresses, personal device names | Never collected in C0. The MAC pattern is forbidden. A UPS keeps vendor and product ID only, because its instance part can contain a serial number. Row: Bluetooth addresses and personal device names. |
| R-08 | Timestamps | `run.startedAt` and every timestamp inside a report move by one random offset per file; millisecond offsets are unchanged. Row: timestamps. |
| R-09 | Manufacture date | Year and month only. |
| R-10 | Free text in reports | Default-deny scrub (6.3). Row: free text inside reports. |
| R-11 | OS error text, exception messages, stack traces | Never serialised. Only the numeric native error and fixed-vocabulary note codes. |
| R-12 | Device manufacturer and model | Kept. Vendor placeholder strings such as "System Product Name" become null. Length at most 80. A value equal to a canary aborts the write. |
| R-13 | Raw buffers | Numeric structures kept as hex. Text levels kept only for Public fields. Identifier buffers zeroed (R-01, R-02). |
| R-14 | Anything the Probe was not told to read | Not collected: no process list, installed software, network data, environment variables, time zone, keyboard layouts, disks or graphics. The environment record is a fixed set of fields, and a test fails if one is added without a schema change. |
| R-15 | Locale | Only the UI language tag. No region formats, no time zone. |

The ledger counts only rules that changed or removed something in this file (R-01, R-02, R-05, R-08, R-09, R-10, R-12).

### 6.3 powercfg report scrub (R-10)

The scrub applies to report files committed to `samples/reports/`, and to embedded text if that is ever enabled (plan, section 6, decision 3). The structure of the report is unknown until real files have been read, so the scrub works on **leaf values**, not on element names:

1. Parse with a reader that refuses DTDs and resolves no entities, with a size cap.
2. Keep every element and attribute name: the structure is what the corpus is for.
3. Keep a leaf value only if it matches the safe grammar (integer, decimal, boolean, ISO 8601 duration, ISO 8601 timestamp, which R-08 shifts) or sits on the allow-list. Replace any other value with `<text>`.
4. Allow-list entries are element paths such as the battery's manufacturer or chemistry. Each is added only from an observed file, with one line of justification in the pull request. Serial-number and ID elements are never allowed.
5. Write the result canonically and scan it with the canary check like everything else.
6. A unit test puts every canary in every leaf and asserts that none survives outside allow-listed paths.

### 6.4 Canary check

- **Collected values:** computer name, user name and domain, profile and temp paths, SIDs, battery serial and unique ID, device paths and instance IDs.
- **Search:** case-insensitive and ordinal, in the serialised text, and in every `rawHex` buffer decoded as ASCII, UTF-8 and UTF-16LE. Values shorter than four characters are searched only in free-text positions (`detail`, notes, report text, model strings), so that a number cannot trigger a false hit.
- **Generic patterns:** the five in `verify-dossier.ps1` (drive-letter path, user-profile path, Linux home path, MAC-like string, GUID) plus SID (`S-1-5-21-...`), UNC path, e-mail address, IPv4 address, and hex runs of 32 characters or more outside `rawHex`.
- **On a hit:** no file is written, the exit code is 3, and the message names the JSON path and the rule. The value is never printed.
- **Recorded:** `redaction.canary.checked` is the number of values searched; `hits` must be 0 in a shareable file.

### 6.5 Time shift

One offset per file, uniform between minus 365 and plus 365 days with a random time of day, from `RandomNumberGenerator`. It is never stored. The verifier checks that shifted dates lie between 2015 and 2040.

## 7. Verification and exit codes

| Protection | Today | Planned |
| --- | --- | --- |
| File size at most 1 MB; `.json` parses | `verify-dossier.ps1`, run by CI `fixtures-scan` | |
| Patterns: drive-letter path (backslash, or forward slash into `users`, `windows` or `program files`), user-profile path, Linux home path, MAC-like string, GUID | `verify-dossier.ps1`, run by CI `fixtures-scan` | |
| Schema validation | Manual only | C0-13 |
| Serial numbers, unique IDs, computer and user names | **Not detected** (the schema only prohibits `value` on the two identifier fields) | C0-12 (redaction, canary) |
| SID, UNC path, e-mail, IPv4, long hex runs, other forward-slash drive paths | **Not detected** | C0-12, C0-13 |
| Zeroed identifier buffers, time shift, report scrub | None | C0-08, C0-12 |
| Raw bytes against stored values, shifted-date range, redaction block | None | C0-13 |

A pass from today's script does not show that a file is redacted. Until C0-12 and C0-13 are done, commit no real dossier, and commit the C0-08 report only after a person has read all of it.

When C0-13 is done, `probe verify` and `verify-dossier.ps1` will run the same checks, in this order: size and JSON validity; schema; scan patterns; self-consistency of raw bytes against stored values; shifted-date range; redaction block (profile `public`, hits 0).

| Exit code | Meaning |
| --- | --- |
| 0 | Dossier written and verified. Failed sources are described inside the file. A machine with no battery is a normal result. |
| 2 | Usage error |
| 3 | The canary or verification failed; nothing was written |
| 4 | The output file could not be written |
| 5 | Cancelled by the user |
| 10 | `verify` found a problem in the file (details printed) |

## 8. Sample output

Two hand-written files, both marked `"synthetic": true`. Every value is invented, and the battery vendor is fictional.

- `samples/dossiers/synthetic-laptop-unplugged.json` — a laptop on battery, run as a standard user. Four sources, three of which return battery data. Shows: an Available value with its call index; a NotReported value (temperature, `ERROR_INVALID_FUNCTION`); a redacted identifier with zeroed raw bytes; WinRT recording `Unsupported` for fields it has no property for; the access note `battery-class.access.read-write`; the aggregate battery as device `d1`.
- `samples/dossiers/synthetic-desktop-no-battery.json` — a desktop with no battery and powercfg switched off. Shows: the battery class finding no devices; PowerStatus reporting no battery; WinRT returning a report whose values are NotReported; a skipped source.

Excerpt from the laptop sample:

```jsonc
// observations[1] of synthetic-laptop-unplugged.json, abridged
{
  "source": "battery-class",
  "device": "d0",
  "sample": 0,
  "tMs": 41,
  "calls": [
    ...,
    {"api": "IOCTL_BATTERY_QUERY_INFORMATION", "level": "BatteryInformation", "outcome": "succeeded", "nativeError": null, "elapsedUs": 118, "rawHex": "00000080010000004c494f4e70110100d4f80000710c0000e218000000000000d6000000"},
    {"api": "IOCTL_BATTERY_QUERY_INFORMATION", "level": "BatteryTemperature", "outcome": "notSupported", "nativeError": 1, "elapsedUs": 61},
    ...,
    {"api": "IOCTL_BATTERY_QUERY_INFORMATION", "level": "BatterySerialNumber", "outcome": "succeeded", "nativeError": null, "elapsedUs": 97, "rawHex": "0000000000000000000000000000000000000000000000000000"},
    ...
  ],
  "fields": {
    ...,
    "designCapacity": {"availability": "Available", "value": 70000, "unit": "mWh", "detail": "IOCTL_BATTERY_QUERY_INFORMATION/BatteryInformation", "call": 1},
    "temperature": {"availability": "NotReported", "detail": "IOCTL_BATTERY_QUERY_INFORMATION/BatteryTemperature", "call": 2},
    "serialNumber": {"availability": "Available", "detail": "IOCTL_BATTERY_QUERY_INFORMATION/BatterySerialNumber", "call": 8, "redacted": "R-01"},
    ...
  }
}
```

How the samples were checked: both validate against the schema (run by hand); neither triggers any pattern in `verify-dossier.ps1`; the BATTERY_INFORMATION and BATTERY_STATUS bytes in the laptop sample decode, with the compiled decoder, to the stored values; the redacted buffers are all zero; deliberately broken variants are rejected (GUID run ID, local-full profile, unknown field, serial value present, Available without value, path in `detail` with either slash, date with a day, canary hits not zero, value together with `redacted`, `redacted` on NotReported, Stale without value, report text, `embedded` true).

## 9. Assumptions and open points

- Every cell marked H in the plan's prediction table is a hypothesis until a field run says otherwise.
- The `platformRole` names come from recall of the Windows platform-role enumeration, not from a page; C0-09 checks them against the real enum.
- The registry BIOS strings and the power-capability fields are expected to exist on both test machines; C0-09 confirms.
- PowerShell 7.4.6 on Linux accepts the 2020-12 schema with `Test-Json`; PowerShell 7.6.11 on Windows 11 also validates both synthetic dossiers successfully; C0-13 will integrate schema validation into the automated verification pipeline. The fallback is written there.
- Whether CsWin32 generates every battery name is confirmed first thing in C0-05.
- The syntax of the new `BannedSymbols.txt` lines is checked when C0-02 builds with the real analyzers.

**Where C0 deliberately narrows the technical design.** These apply to v0.0.1 only.

- TDD 4.5 puts the powercfg XML and HTML in the dossier. C0 records outcome and sizes only, until decision 3 of the plan is reversed.
- TDD 4.5 also lists WMI instances and device-tree entries. C0 collects neither, beyond `hardwareId`.
- TDD 17.1 lets Local-full keep computer and user names and profile paths. C0 never collects them into any file.
- TDD 4.3 gives powercfg 30 seconds. The Probe allows 60, because Q8 measures how long it takes.

## 10. Starter code

The starter code supplied with this design (`c0-starter-code.zip`, not committed itself) holds the files the code blocks above come from, in their repository paths: `src/Monogatari.Core/Probing/*.cs` (including the generated `FieldCatalogue.cs`) and `src/Monogatari.Providers.Windows/BatteryClass/*.cs`. C0-02, C0-03 and C0-05 commit them. They are a starting point, not finished work: they have no tests yet.
