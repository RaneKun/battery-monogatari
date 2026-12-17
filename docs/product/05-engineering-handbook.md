# Battery Monogatari — Engineering Handbook

*Prepared for Rane Kun · 1 Dec 2026 · v1 · Applies the Final Architectural Audit (decisions AD-01 to AD-14). Versions and facts were checked on 1 Dec 2026 · Revision 2, 3 Dec 2026: the repository is public from day one (§2.1, §11) · Revision 3, 15 Dec 2026: licence, owner and Windows scope confirmed, ADR-0004 accepted, C0 notes for CI and the test layout (§2.3, §5.1, §11)*

## 1. Principles for a project that lives for years

1. **Boring, verified tools.** Every dependency is a liability with an owner and a reason.
2. **Reproducible builds.** A pinned SDK, central package versions, lock files and deterministic output.
3. **Small changes.** Pull requests under about 400 changed lines, merged within three days.
4. **Tests at the seams.** Replay fixtures for hardware, snapshots for exports, golden data for analytics.
5. **Decisions are written down.** Any choice that would take more than a day to reverse gets an ADR.
6. **Privacy by default.** Fixtures are redacted, logs carry no serial numbers, nothing leaves the machine unasked.
7. **Gates over heroics.** CI blocks bad formatting, warnings, vulnerable packages and architecture violations.
8. **One source of truth.** The product documents live in `docs/product` and change with the code.

## 2. Repository

### 2.1 Hosting and settings

- GitHub, one monorepo called `battery-monogatari` under the account `RaneKun` (`github.com/RaneKun/battery-monogatari`, not created yet), default branch `main`.
- Branch protection on `main`: pull request required; the checks `build-test`, `build-arm64`, `analyze` and `review` must pass; branch up to date; linear history; no force pushes; conversations resolved. Squash merge only, branches deleted on merge.
- Security settings on: secret scanning with push protection, Dependabot alerts and security updates, private vulnerability reporting. `SECURITY.md` exists.
- The repository is public from day one, with Issues, Discussions and Releases switched on (§11). GitHub-hosted Windows on Arm runners are available to public repositories \[S13\], so the ARM64 test job can run on one.

### 2.2 Exact repository layout

```
battery-monogatari/
├─ .github/
│  ├─ workflows/
│  │  ├─ ci.yml
│  │  ├─ codeql.yml
│  │  ├─ dependency-review.yml
│  │  ├─ nightly.yml
│  │  └─ release.yml
│  ├─ ISSUE_TEMPLATE/
│  │  ├─ bug_report.yml
│  │  ├─ config.yml
│  │  ├─ device_report.yml
│  │  └─ feature_request.yml
│  ├─ CODEOWNERS
│  ├─ dependabot.yml
│  └─ PULL_REQUEST_TEMPLATE.md
├─ assets/
│  ├─ fonts/                 open-licence fonts, each with its LICENSE file
│  ├─ icons/                 app and tray icon sources (SVG)
│  └─ themes/                built-in theme token files
├─ build/
│  └─ scripts/               bootstrap.ps1, publish.ps1, measure-cpu.ps1, scrub-dossier.ps1
├─ docs/
│  ├─ adr/                   0001-use-avalonia.md, 0002-single-process-mvp.md, ...
│  ├─ device-lab/            devices.md, field-availability.md
│  ├─ product/               spec-review.md, prd.md, tdd.md, audit.md, handbook.md, mockups/
│  ├─ spikes/                sp1-renderer.md, sp2-battery-capture.md, ...
│  └─ privacy.md
├─ samples/
│  ├─ dossiers/              redacted device dossiers (zip)
│  └─ reports/               redacted powercfg XML and HTML corpus
├─ src/                      see §2.3
├─ tests/                    see §2.3
├─ .editorconfig
├─ .gitattributes
├─ .gitignore
├─ BannedSymbols.txt
├─ CHANGELOG.md
├─ CODE_OF_CONDUCT.md
├─ CONTRIBUTING.md
├─ Directory.Build.props
├─ Directory.Build.targets
├─ Directory.Packages.props
├─ global.json
├─ LICENSE                   Apache-2.0, confirmed (§11.2)
├─ Monogatari.slnx
├─ NOTICE
├─ nuget.config
├─ README.md
├─ SECURITY.md
├─ SUPPORT.md
└─ TRADEMARKS.md
```

Build output stays in each project’s `bin/` and `obj/`; CI writes test results and packages to a git-ignored `artifacts/` folder. `dotnet new sln` creates the `.slnx` format by default on the .NET 10 SDK \[S6\].

### 2.3 Exact source and test layout

```
src/
├─ Monogatari.Core/                    net10.0
│  ├─ Batteries/       BatteryId, BatteryStatic, BatterySample, PowerState
│  ├─ Metrics/         MetricView, MetricClass, HealthBand, formulas
│  ├─ Readings/        Reading<T>, Availability, SourceKind, Provenance
│  ├─ Reports/         BatteryReportModel and its parts
│  ├─ Units/           unit types and normalisation
│  └─ Abstractions/    IBatteryProvider and other small contracts
├─ Monogatari.Analytics/               net10.0   Trend/, Runtime/, Health/ (Sessions/, Insights/ in 1.0)
├─ Monogatari.Charts/                  net10.0   Primitives/, Renderers/, Hero/ (Effects/ in 1.0)
├─ Monogatari.Collector/               net10.0-windows10.0.19041.0
│  ├─ Hosting/         CollectorHost, CollectorService
│  ├─ Sampling/        SamplingPolicy, GapDetector
│  └─ Rollups/         HourlyRollup, CapacityPointJob, Retention
├─ Monogatari.Diagnostics/             net10.0-windows10.0.19041.0   DossierBuilder, Redaction, ProbeRunner
├─ Monogatari.Export/                  net10.0   Json/, Csv/ (Html/, Png/ in 1.0)
├─ Monogatari.Providers.Devices/       (1.0)     Ble/, Controllers/, Hid/
├─ Monogatari.Providers.Windows/       net10.0-windows10.0.19041.0
│  ├─ BatteryClass/    SetupDi enumeration, IOCTL calls, wait loop
│  ├─ PowerStatus/     GetSystemPowerStatus and notifications
│  ├─ WinRt/           (1.0)
│  └─ Interop/         NativeMethods.txt for CsWin32
├─ Monogatari.Reports/                 net10.0   PowercfgRunner/, XmlParser/ (HtmlParser/ later)
├─ Monogatari.Storage/                 net10.0   Schema/, Migrations/, Queries/
├─ Monogatari.Themes/                  net10.0   Tokens/, Validation/, BuiltIn/
├─ Monogatari.App/                     net10.0-windows10.0.19041.0   Avalonia, WinExe
│  ├─ Assets/          fonts and icons
│  ├─ Composition/     dependency injection and start-up
│  ├─ Controls/        HeroRing and chart surfaces
│  ├─ Localization/    Strings.resx
│  ├─ Services/
│  ├─ Shell/           MainWindow, tray, single instance
│  ├─ Styles/          control styles and token dictionaries
│  ├─ ViewModels/
│  └─ Views/           Dashboard/, Details/, Health/, Reports/, Settings/, FirstRun/
└─ Monogatari.Probe/                   net10.0-windows10.0.19041.0   console, thin wrapper over Diagnostics

tests/
├─ Monogatari.Analytics.Tests/
├─ Monogatari.App.Tests/               Avalonia headless, screenshot tests
├─ Monogatari.Architecture.Tests/      dependency rules
├─ Monogatari.Collector.Tests/
├─ Monogatari.Core.Tests/
├─ Monogatari.Diagnostics.Tests/       dossier redaction, canary check, verify-dossier
├─ Monogatari.Export.Tests/            snapshot tests
├─ Monogatari.Providers.Tests/         replay of samples/dossiers
├─ Monogatari.Reports.Tests/          fixtures from samples/reports
└─ Monogatari.Storage.Tests/
```

### 2.4 Allowed project references

`Monogatari.Architecture.Tests` fails the build when a project references anything not listed here. It reads the `.csproj` files, so it needs no assembly loading. Revision 3 note on folder names: the Core folder is `Readings/`, not `Provenance/`, because a namespace called `Provenance` would clash with the type `Provenance` (error CS0118 inside sibling Core namespaces, and analyzer CA1724).

| Project | May reference |
| --- | --- |
| Core | nothing |
| Themes, Analytics, Storage, Reports | Core |
| Charts | Core, SkiaSharp |
| Export | Core, Charts, Themes |
| Providers.Windows, Providers.Devices | Core |
| Diagnostics | Core, Providers.Windows, Reports |
| Collector | Core, Providers.Windows, Storage, Analytics |
| App | all of the above except Probe |
| Probe | Core, Providers.Windows, Diagnostics |
| each test project | its subject project and Core; Architecture.Tests may load every assembly |

Two hard rules sit on top. No Avalonia types outside `Monogatari.App`. No Win32 or WinRT calls outside `Providers.*`, `Diagnostics`, `Collector` and `App/Shell`.

### 2.5 Files that exist because the repository is public

- `LICENSE` (Apache-2.0, confirmed) and `NOTICE` for attribution, plus `THIRD-PARTY-NOTICES.md` generated at release time.
- `TRADEMARKS.md`: the name and logo are not covered by the code licence, forks must rename, and plain factual references are fine.
- `SUPPORT.md`: where to ask (Discussions), what a bug report needs, the response target, and a plain statement that there is no support SLA.
- `CONTRIBUTING.md` (DCO sign-off with `git commit -s` \[S16\]; an issue first for anything larger than a small fix), `CODE_OF_CONDUCT.md`, and `SECURITY.md` (private vulnerability reporting; no vulnerabilities in public issues).
- `.github/ISSUE_TEMPLATE/` with `bug_report.yml`, `device_report.yml`, `feature_request.yml` and `config.yml` (§11.3).
- `docs/privacy.md` (what a device report contains, that posts are public and effectively permanent, how to ask for removal), `docs/community/triage.md` (the weekly routine and the labels), `docs/device-lab/compat.md` (generated) and `docs/device-lab/credits.md` (opt-in).
- `samples/LICENSE` (CC0 1.0), `samples/dossiers/*.json` (reviewable JSON, not zips) and `samples/reports/` (scrubbed powercfg reports).
- `assets/LICENSES.md`: every bundled font, icon and image with its source and licence.
- `build/scripts/verify-dossier.ps1`: a wrapper for the `verify-dossier` command that CI and maintainers run.

## 3. Root configuration files

Copy these verbatim. Items marked “C0” need a version looked up on the day you start.

### 3.1 `global.json`

```json
{
  "sdk": {
    "version": "10.0.100",
    "rollForward": "latestFeature",
    "allowPrerelease": false
  },
  "test": {
    "runner": "Microsoft.Testing.Platform"
  }
}
```

The `test.runner` entry opts the solution into Microsoft Testing Platform mode on the .NET 10 SDK, which xunit.v3 4.0 expects \[S5, S7\]. In that mode every test project must use the platform, and the command becomes `dotnet test --solution` \[S7\].

### 3.2 `nuget.config`

```xml
<?xml version="1.0" encoding="utf-8"?>
<configuration>
  <packageSources>
    <clear />
    <add key="nuget.org" value="https://api.nuget.org/v3/index.json" />
  </packageSources>
  <packageSourceMapping>
    <packageSource key="nuget.org">
      <package pattern="*" />
    </packageSource>
  </packageSourceMapping>
</configuration>
```

Once the build works, turn on signature validation: set `signatureValidationMode` to `require` and add nuget.org’s repository signing certificate to `trustedSigners`, copying the fingerprint from NuGet’s documentation rather than from memory.

### 3.3 `Directory.Build.props`

```xml
<Project>
  <PropertyGroup>
    <LangVersion>latest</LangVersion>
    <Nullable>enable</Nullable>
    <ImplicitUsings>enable</ImplicitUsings>
    <Deterministic>true</Deterministic>
    <EnforceCodeStyleInBuild>true</EnforceCodeStyleInBuild>
    <GenerateDocumentationFile>true</GenerateDocumentationFile>
    <NoWarn>$(NoWarn);CS1591</NoWarn>
    <AnalysisLevel>latest-recommended</AnalysisLevel>
    <TreatWarningsAsErrors Condition="'$(ContinuousIntegrationBuild)' == 'true'">true</TreatWarningsAsErrors>
    <RestorePackagesWithLockFile>true</RestorePackagesWithLockFile>
    <NuGetAudit>true</NuGetAudit>
    <NuGetAuditMode>all</NuGetAuditMode>
    <NuGetAuditLevel>low</NuGetAuditLevel>
    <MinVerTagPrefix>v</MinVerTagPrefix>
  </PropertyGroup>
  <PropertyGroup Condition="'$(ContinuousIntegrationBuild)' == 'true'">
    <WarningsAsErrors>$(WarningsAsErrors);NU1901;NU1902;NU1903;NU1904</WarningsAsErrors>
  </PropertyGroup>
  <ItemGroup>
    <AdditionalFiles Include="$(MSBuildThisFileDirectory)BannedSymbols.txt" />
  </ItemGroup>
</Project>
```

Revision 3 note: `GenerateDocumentationFile` and the `CS1591` suppression were added on 15 Dec 2026 after a compile check with SDK 10.0.116. With `EnforceCodeStyleInBuild` and IDE0005 set to `warning` in `.editorconfig`, the compiler reports the error `EnableGenerateDocumentationFile` on every build unless documentation generation is on \[S19\]. `CS1591` (missing XML comment on a public member) is suppressed so that turning documentation on does not add warnings; public types in libraries should still have a one-line summary.

The four `NU190x` codes are NuGet’s vulnerability warnings. Making them errors in CI is what blocks a vulnerable package; no separate audit step is needed.

### 3.4 `Directory.Build.targets`

```xml
<Project>
  <PropertyGroup Condition="$(MSBuildProjectName.EndsWith('.Tests'))">
    <IsPackable>false</IsPackable>
    <OutputType>Exe</OutputType>
    <NoWarn>$(NoWarn);CA1707</NoWarn>
  </PropertyGroup>
  <ItemGroup Condition="$(MSBuildProjectName.EndsWith('.Tests'))">
    <PackageReference Include="xunit.v3.mtp-v2" />
    <PackageReference Include="Shouldly" />
    <Using Include="Xunit" />
    <Using Include="Shouldly" />
  </ItemGroup>
</Project>
```

### 3.5 `Directory.Packages.props`

Revision 3: this is the file in the C0 scaffold. It lists only the packages C0 uses, with versions looked up on 15 Dec 2026; the others in §4 are added with their milestones, and their 1 Dec versions must be re-checked on the day.

```xml
<Project>
  <PropertyGroup>
    <ManagePackageVersionsCentrally>true</ManagePackageVersionsCentrally>
    <CentralPackageTransitivePinningEnabled>true</CentralPackageTransitivePinningEnabled>
  </PropertyGroup>

  <!-- Versions below were looked up on 15 Dec 2026 (see docs/product/05-engineering-handbook.md, section 4).
       Add a package only through a pull request that states its licence, size, maintenance status and alternatives.
       Later milestones add Avalonia, SkiaSharp, CommunityToolkit.Mvvm, Microsoft.Data.Sqlite, Verify.XunitV3 and
       Serilog; take their versions from the Handbook and re-check them on the day they are added. -->

  <ItemGroup Label="Platform">
    <PackageVersion Include="Microsoft.Windows.CsWin32" Version="0.3.371" />
  </ItemGroup>

  <ItemGroup Label="Tests">
    <PackageVersion Include="xunit.v3.mtp-v2" Version="4.0.4" />
    <PackageVersion Include="Shouldly" Version="4.3.0" />
  </ItemGroup>

  <!-- Applied to every project. The two Roslyn analyzers are held on the long-standing releases on purpose: the
       newer lines (BannedApiAnalyzers 5.x, Threading analyzers 18.x) track newer Roslyn than the pinned SDK
       guarantees. Dependabot will propose newer versions and CI will show whether they load. -->
  <ItemGroup Label="Applied to every project">
    <GlobalPackageReference Include="MinVer" Version="8.0.0" PrivateAssets="all" />
    <GlobalPackageReference Include="Meziantou.Analyzer" Version="3.0.344" PrivateAssets="all" />
    <GlobalPackageReference Include="Microsoft.CodeAnalysis.BannedApiAnalyzers" Version="3.3.4" PrivateAssets="all" />
    <GlobalPackageReference Include="Microsoft.VisualStudio.Threading.Analyzers" Version="17.14.15" PrivateAssets="all" />
  </ItemGroup>
</Project>
```

### 3.6 `BannedSymbols.txt`

```
P:System.DateTime.Now;Use TimeProvider
P:System.DateTime.UtcNow;Use TimeProvider
P:System.DateTime.Today;Use TimeProvider
P:System.DateTimeOffset.Now;Use TimeProvider
P:System.DateTimeOffset.UtcNow;Use TimeProvider
M:System.Threading.Thread.Sleep(System.Int32);Use Task.Delay with a TimeProvider
M:System.Threading.Thread.Sleep(System.TimeSpan);Use Task.Delay with a TimeProvider
M:System.Environment.Exit(System.Int32);Return from Main or stop the host
```

### 3.7 `.editorconfig`

Comments sit on their own lines because inline comments are not reliably parsed.

```ini
root = true

[*]
charset = utf-8
end_of_line = lf
insert_final_newline = true
trim_trailing_whitespace = true
indent_style = space
indent_size = 4

[*.{csproj,props,targets,slnx,axaml,xaml,json,yml,yaml,resx,xml}]
indent_size = 2

[*.md]
trim_trailing_whitespace = false

[*.cs]
# Namespaces and usings
csharp_style_namespace_declarations = file_scoped:warning
csharp_using_directive_placement = outside_namespace:warning
dotnet_sort_system_directives_first = true
dotnet_diagnostic.IDE0005.severity = warning

# Modifiers and style
dotnet_style_require_accessibility_modifiers = always:warning
csharp_style_var_for_built_in_types = false:suggestion
csharp_style_var_when_type_is_apparent = true:suggestion
csharp_style_var_elsewhere = false:suggestion
csharp_style_prefer_primary_constructors = true:suggestion
dotnet_style_null_propagation = true:suggestion

# Naming: interfaces start with I
dotnet_naming_rule.interfaces_start_with_i.symbols = interfaces
dotnet_naming_rule.interfaces_start_with_i.style = begins_with_i
dotnet_naming_rule.interfaces_start_with_i.severity = warning
dotnet_naming_symbols.interfaces.applicable_kinds = interface
dotnet_naming_style.begins_with_i.required_prefix = I
dotnet_naming_style.begins_with_i.capitalization = pascal_case

# Naming: private fields are _camelCase
dotnet_naming_rule.private_fields_underscore.symbols = private_fields
dotnet_naming_rule.private_fields_underscore.style = underscore_camel
dotnet_naming_rule.private_fields_underscore.severity = warning
dotnet_naming_symbols.private_fields.applicable_kinds = field
dotnet_naming_symbols.private_fields.applicable_accessibilities = private, private_protected
dotnet_naming_style.underscore_camel.required_prefix = _
dotnet_naming_style.underscore_camel.capitalization = camel_case

# Naming: constants are PascalCase
dotnet_naming_rule.constants_pascal.symbols = constants
dotnet_naming_rule.constants_pascal.style = pascal
dotnet_naming_rule.constants_pascal.severity = warning
dotnet_naming_symbols.constants.applicable_kinds = field
dotnet_naming_symbols.constants.required_modifiers = const
dotnet_naming_style.pascal.capitalization = pascal_case

# Analyzers: ConfigureAwait in libraries, source-generated logging, Async suffix
dotnet_diagnostic.CA2007.severity = warning
dotnet_diagnostic.CA1848.severity = warning
dotnet_diagnostic.VSTHRD200.severity = warning

[src/Monogatari.App/**.cs]
dotnet_diagnostic.CA2007.severity = none

[tests/**.cs]
dotnet_diagnostic.CA2007.severity = none
dotnet_diagnostic.CA1707.severity = none
```

### 3.8 `.gitattributes` and `.gitignore`

`.gitattributes`:

```
* text=auto eol=lf
*.bat text eol=crlf
*.png binary
*.ico binary
*.ttf binary
*.otf binary
*.zip binary
```

`.gitignore`: start from `dotnet new gitignore`, then add `artifacts/`, `*.db`, `*.db-wal`, `*.db-shm`, `*.user` and `local-fixtures/`.

### 3.9 Project file templates

Library (`net10.0`):

```xml
<Project Sdk="Microsoft.NET.Sdk">
  <PropertyGroup>
    <TargetFramework>net10.0</TargetFramework>
  </PropertyGroup>
  <ItemGroup>
    <ProjectReference Include="../Monogatari.Core/Monogatari.Core.csproj" />
  </ItemGroup>
</Project>
```

Windows provider (the explicit `AdditionalFiles` line makes sure CsWin32 sees the file in `Interop/`; confirm in C0, or move `NativeMethods.txt` to the project root):

```xml
<Project Sdk="Microsoft.NET.Sdk">
  <PropertyGroup>
    <TargetFramework>net10.0-windows10.0.19041.0</TargetFramework>
  </PropertyGroup>
  <ItemGroup>
    <PackageReference Include="Microsoft.Windows.CsWin32" PrivateAssets="all" />
    <AdditionalFiles Include="Interop/NativeMethods.txt" />
    <ProjectReference Include="../Monogatari.Core/Monogatari.Core.csproj" />
  </ItemGroup>
</Project>
```

Test project (`xunit.v3.mtp-v2`, `Shouldly`, the `Xunit` and `Shouldly` global usings and `OutputType` `Exe` arrive through `Directory.Build.targets`; this matches the official `xunit3` template for net10.0, compared on 15 Dec 2026):

```xml
<Project Sdk="Microsoft.NET.Sdk">
  <PropertyGroup>
    <TargetFramework>net10.0</TargetFramework>
  </PropertyGroup>
  <ItemGroup>
    <ProjectReference Include="../../src/Monogatari.Core/Monogatari.Core.csproj" />
  </ItemGroup>
</Project>
```

App:

```xml
<Project Sdk="Microsoft.NET.Sdk">
  <PropertyGroup>
    <OutputType>WinExe</OutputType>
    <TargetFramework>net10.0-windows10.0.19041.0</TargetFramework>
    <RuntimeIdentifiers>win-x64;win-arm64</RuntimeIdentifiers>
    <ApplicationManifest>app.manifest</ApplicationManifest>
  </PropertyGroup>
  <ItemGroup>
    <PackageReference Include="Avalonia" />
    <PackageReference Include="Avalonia.Desktop" />
    <PackageReference Include="Avalonia.Themes.Fluent2" />
    <PackageReference Include="CommunityToolkit.Mvvm" />
  </ItemGroup>
</Project>
```

Listing both runtime identifiers makes restore fetch the apphost and runtime packs for both targets and records both in the lock file. Restore without `-r` and apply the identifier at build or publish time (§5.7). A restore with `-r` cannot match this lock file.

## 4. Package list

Add a package only through a pull request that states its licence, size, maintenance status and the alternatives considered.

| Package | Version (1 Dec 2026) | Used by | Why | Evidence |
| --- | --- | --- | --- | --- |
| Avalonia | 12.2.0 | App | UI framework | 12.2 released 23 Nov 2026 \[S2\]; 12.2.1 appeared on 1 Dec \[S3\], so adopt it after the 7-day cooldown |
| Avalonia.Desktop | 12.2.0 | App | Desktop host; pulls Win32 and Skia | Listing read \[S1\]. It also pulls in Linux and macOS packages; a RID-specific publish keeps only the Windows native assets |
| Avalonia.Themes.Fluent2 | 12.2.0 | App | Base control templates, overridden by our tokens | Named in the 12.2 release post \[S2\]; the version is assumed to match the other Avalonia packages, confirm at restore |
| Avalonia.Headless.XUnit | 12.2.0 | App.Tests | Headless UI and screenshot tests | Listing read \[S4\]. It declares xunit.v3 extensibility 3.2.2 or later, so validate the pairing in C0 |
| SkiaSharp | 3.119.4 | Charts | Drawing for charts and exports | Avalonia.Skia 12.2.1 requires 3.119.4 or later \[S3\]. Keep one version and don’t mix 3.x with 4.x |
| CommunityToolkit.Mvvm | 8.4.2 | App | MVVM source generators | Listing read \[S9\] |
| Microsoft.Data.Sqlite | 10.0.15 | Storage | SQLite access | Latest 10.0 patch; 11.0.0 also targets net10.0 \[S10\] |
| Microsoft.Windows.CsWin32 | 0.3.371 | Providers.Windows, Diagnostics | Generates the Win32 calls (SetupDi, DeviceIoControl). Pre-1.0 and fast-moving, so pin exactly | Listing read \[S11\] |
| xunit.v3.mtp-v2 | 4.0.4 | all tests | Test framework on Microsoft Testing Platform v2. The official `xunit3` template for net10.0 references this package, and the `xunit.v3` metapackage resolves to it | 4.0.0 released 14 Aug 2026 \[S5\]; 4.0.4 is tagged 4 Dec 2026, so it was past the 7-day cooldown on 15 Dec. Looked up 15 Dec 2026 |
| Microsoft.Extensions.Hosting, DependencyInjection, Logging, Options | 10.0.x | App, Collector | Composition, hosted collector, logging | Add with the first project that needs them, at the latest 10.0 patch on that day |
| Serilog, Serilog.Extensions.Hosting, Serilog.Sinks.File | latest stable | App | Local rolling log files | Add with the app |
| Shouldly | 4.3.0 | tests | Assertions under a permissive licence | Latest stable on NuGet on 15 Dec 2026 (Jan 2025); 5.0.0-preview builds exist and are not adopted |
| Verify.XunitV3 | latest stable | Export.Tests, App.Tests | Snapshot tests | Add with the first snapshot test |
| NetArchTest.Rules | 1.3.2 (not in the C0 scaffold) | Architecture.Tests | Type-level architecture rules | The §2.4 reference rule is enforced by reading the `.csproj` files, so the package joins with the first type-level rule. Tag v1.3.2 checked 15 Dec 2026 |
| MinVer | 8.0.0 | all | Version from git tags | Released 14 May 2026 (tag date); GlobalPackageReference with PrivateAssets all |
| Meziantou.Analyzer 3.0.344; Microsoft.CodeAnalysis.BannedApiAnalyzers 3.3.4; Microsoft.VisualStudio.Threading.Analyzers 17.14.15 | as listed | all | Extra analysis; banned APIs; async misuse | GlobalPackageReference. Meziantou 3.0.344 is dated 30 Nov 2026 (3.0.355 is from 13 Dec and too new). The other two are held on their long-standing releases on purpose: NuGet also lists 5.6.0 and 18.12.1, but I have not verified that those load on SDK 10.0.100. Try them in a pull request |

**Not yet.** AngleSharp (HTML import), a PDF library under a licence that suits an open-source project (read its terms first), a template engine for HTML export, and WMI access packages. Add each when its feature starts.

**Rules for packages**

- One version per package through Central Package Management, locked by `packages.lock.json`. Pre-1.0 packages are pinned exactly.
- A new release must be at least 7 days old before adoption, unless it fixes a vulnerability.
- All `Avalonia.*` packages share one version, and SkiaSharp stays on the version Avalonia.Skia requires.
- If headless tests fail under xunit.v3 4.x, the options are a community adapter for 4.x (ProTest.Avalonia.Headless.XUnit.v4, third party) or pinning xunit.v3 to 3.2.2 for that project \[S5\]. Decide in C0, then record an ADR.
- Check which Avalonia developer tools the individual plan includes before depending on them: the vendor’s site groups DevTools, Hot Reload and Parcel under plans of “Plus and above” \[S2\].

## 5. CI pipeline

Five workflows, no secrets except an optional signing credential scoped to the release workflow. Revision 3: action versions are the majors that existed on 15 Dec 2026 (checkout v7, setup-dotnet v6, upload-artifact v7, codeql-action v4, dependency-review-action v5, action-gh-release v3); I read each `action.yml` and confirmed the inputs used here and that they run on Node 24. Let Dependabot propose bumps and pin the release workflow to commit SHAs once it works.

| Workflow | Trigger | Jobs | Required check |
| --- | --- | --- | --- |
| `ci.yml` | Pull request, push to `main` | `build-test` (locked restore, format check, build, tests), `build-arm64` (cross-build) | `build-test`, `build-arm64` |
| `codeql.yml` | Pull request, push to `main`, weekly | `analyze` | `analyze` |
| `dependency-review.yml` | Pull request | `review` | `review` |
| `nightly.yml` | Schedule | Fuzz the parsers, benchmarks, ARM64 test run where a runner exists | none |
| `release.yml` | Tag `v*` | Test, publish, zip, checksum, GitHub release | none |

### 5.1 `.github/workflows/ci.yml`

```yaml
name: ci

on:
  pull_request:
  push:
    branches: [main]

concurrency:
  group: ci-${{ github.ref }}
  cancel-in-progress: true

permissions:
  contents: read

env:
  DOTNET_NOLOGO: "1"
  DOTNET_CLI_TELEMETRY_OPTOUT: "1"

jobs:
  build-test:
    runs-on: windows-latest
    timeout-minutes: 30
    steps:
      - uses: actions/checkout@v7
        with:
          fetch-depth: 0
      - uses: actions/setup-dotnet@v6
        with:
          global-json-file: global.json
      - name: Restore (locked)
        run: dotnet restore Monogatari.slnx --locked-mode -p:ContinuousIntegrationBuild=true
      - name: Format
        run: dotnet format Monogatari.slnx --verify-no-changes --no-restore
      - name: Build
        run: dotnet build Monogatari.slnx -c Release --no-restore -p:ContinuousIntegrationBuild=true
      - name: Test
        run: dotnet test --solution Monogatari.slnx -c Release --no-build --report-xunit-trx --results-directory artifacts/test-results
      - uses: actions/upload-artifact@v7
        if: always()
        with:
          name: test-results
          path: artifacts/test-results

  build-arm64:
    runs-on: windows-latest
    timeout-minutes: 30
    steps:
      - uses: actions/checkout@v7
        with:
          fetch-depth: 0
      - uses: actions/setup-dotnet@v6
        with:
          global-json-file: global.json
      # Restore without -r (section 5.7). The identifier is applied at build time.
      - name: Build the app for win-arm64
        run: |
          dotnet restore src/Monogatari.App/Monogatari.App.csproj --locked-mode -p:ContinuousIntegrationBuild=true
          dotnet build src/Monogatari.App/Monogatari.App.csproj -c Release -r win-arm64 --no-restore -p:ContinuousIntegrationBuild=true
```

Notes. `fetch-depth: 0` lets MinVer read tags. Passing `ContinuousIntegrationBuild` to restore as well as build makes the vulnerability warnings fail the job. `--report-xunit-trx` is the xunit.v3 switch named in its release notes \[S5\]; if the runner rejects it, drop the flag and keep the console output. Before C0 ends, confirm `dotnet test --solution` works on your solution \[S7\]. C0 variant (revision 3): until `Monogatari.App` exists, `build-arm64` builds `src/Monogatari.Probe` for `win-arm64`, and the `fixtures-scan` job from §5.8 is part of `ci.yml` from the start. Revision 4 (17 Dec 2026): the first run on GitHub showed that `dotnet restore -r win-arm64 --locked-mode` fails with NU1004, so the `build-arm64` restore no longer passes `-r`.

### 5.2 `.github/workflows/codeql.yml`

```yaml
name: codeql

on:
  push:
    branches: [main]
  pull_request:
  schedule:
    - cron: "17 3 * * 1"

permissions:
  contents: read
  security-events: write

jobs:
  analyze:
    runs-on: windows-latest
    steps:
      - uses: actions/checkout@v7
      - uses: actions/setup-dotnet@v6
        with:
          global-json-file: global.json
      - uses: github/codeql-action/init@v4
        with:
          languages: csharp
          build-mode: manual
      - run: dotnet build Monogatari.slnx -c Release
      - uses: github/codeql-action/analyze@v4
```

### 5.3 `.github/workflows/dependency-review.yml`

```yaml
name: dependency-review

on: pull_request

permissions:
  contents: read

jobs:
  review:
    runs-on: ubuntu-latest
    steps:
      - uses: actions/checkout@v7
      - uses: actions/dependency-review-action@v5
        with:
          fail-on-severity: high
```

This check calls GitHub’s dependency-graph compare endpoint, which answers 403 for a private repository without GitHub Advanced Security and for forks \[S21\]. It needs the repository to be public and the dependency graph to be switched on (Settings, Advanced Security).

### 5.4 `.github/dependabot.yml`

```yaml
version: 2
updates:
  - package-ecosystem: nuget
    directory: /
    schedule:
      interval: weekly
      day: monday
    cooldown:
      default-days: 7
    open-pull-requests-limit: 5
    groups:
      avalonia:
        patterns: ["Avalonia*"]
      microsoft:
        patterns: ["Microsoft.*", "System.*"]
      tests:
        patterns: ["xunit*", "Shouldly", "Verify*"]
    ignore:
      - dependency-name: "SkiaSharp*"
        update-types: ["version-update:semver-major"]
  - package-ecosystem: github-actions
    directory: /
    schedule:
      interval: weekly
    cooldown:
      default-days: 7
```

The `ignore` rule keeps SkiaSharp on the major version Avalonia targets; lift it deliberately when Avalonia moves. If Dependabot rejects `cooldown`, remove it and enforce the 7-day rule in review.

### 5.5 `.github/workflows/release.yml`

```yaml
name: release

on:
  push:
    tags: ["v*"]

permissions:
  contents: write

jobs:
  publish:
    runs-on: windows-latest
    strategy:
      matrix:
        rid: [win-x64]
    steps:
      - uses: actions/checkout@v7
        with:
          fetch-depth: 0
      - uses: actions/setup-dotnet@v6
        with:
          global-json-file: global.json
      - run: dotnet restore Monogatari.slnx --locked-mode -p:ContinuousIntegrationBuild=true
      - run: dotnet test --solution Monogatari.slnx -c Release
      - name: Publish app
        run: dotnet publish src/Monogatari.App/Monogatari.App.csproj -c Release -r ${{ matrix.rid }} --self-contained -p:PublishReadyToRun=true -p:ContinuousIntegrationBuild=true -o artifacts/publish/app-${{ matrix.rid }}
      - name: Publish probe
        run: dotnet publish src/Monogatari.Probe/Monogatari.Probe.csproj -c Release -r ${{ matrix.rid }} --self-contained -p:ContinuousIntegrationBuild=true -o artifacts/publish/probe-${{ matrix.rid }}
      - name: Zip and checksum
        shell: pwsh
        run: |
          $v = "${{ github.ref_name }}"
          foreach ($name in "app", "probe") {
            $zip = "artifacts/BatteryMonogatari-$name-$v-${{ matrix.rid }}.zip"
            Compress-Archive -Path "artifacts/publish/$name-${{ matrix.rid }}/*" -DestinationPath $zip
            (Get-FileHash $zip -Algorithm SHA256).Hash | Out-File "$zip.sha256"
          }
      # Signing step goes here once a signing option is chosen (see section 11).
      - uses: softprops/action-gh-release@v3
        with:
          files: artifacts/BatteryMonogatari-*
          generate_release_notes: true
```

Until the app exists (C0), delete the “Publish app” step and the `app` entry in the loop. Add `win-arm64` to the matrix when ARM64 validation passes.

### 5.6 `nightly.yml` (outline)

Three jobs on a schedule: a mutation run over `samples/reports` and the theme files against the parsers (crashes fail the job), the benchmark project with results uploaded as an artifact, and, where an ARM64 hosted runner is available to the repository \[S8\], the full test suite on `windows-11-vs2026-arm`. Failures open an issue rather than blocking pull requests.

### 5.7 Required settings and local equivalents

- Required checks on `main`: `build-test`, `build-arm64`, `analyze`, `review`.
- Workflows get `contents: read` by default; only `release.yml` gets write access.
- `build/scripts/bootstrap.ps1` runs the same sequence locally: `dotnet --info`, restore, format check, build, test.
- Keep jobs under 30 minutes and cancel superseded runs, as above, so outside contributors get quick feedback.
- Lock files and runtime identifiers. Restore is always plain: `dotnet restore --locked-mode`, never with `-r`. A restore with `-r` replaces the project's `RuntimeIdentifiers` list with that single identifier, so it can never match a lock file that a plain restore wrote (NU1004) \[S20\]. Apply the identifier at build time with `--no-restore`. Regenerate lock files with `dotnet restore --force-evaluate` and commit them in the same pull request as the change that needs them. `ContinuousIntegrationBuild` alone does not switch locked mode on, so a restore with `-r` and without `--locked-mode` silently rewrites the lock files in the working tree.
- Dependency review needs a public repository (or Advanced Security) and the dependency graph switched on. Without them the `review` check fails with a 403 \[S21\].

### 5.8 Public-repository additions

Outside contributors can open pull requests from forks, so:

- Workflows use `pull_request`, never `pull_request_target`, for anything that checks out or runs contributor code.
- Default token permissions stay read-only. Only `release.yml` gets write access, and it runs in a protected `release` environment that needs your approval and is limited to `v*` tags on `main`.
- In the repository settings, require maintainer approval for workflow runs from outside contributors, and read any change under `.github/workflows/` before approving \[S18\].
- The fixtures scan runs on every pull request. Add this job to `ci.yml` and to the required checks:

```yaml
  fixtures-scan:
    runs-on: ubuntu-latest
    timeout-minutes: 10
    steps:
      - uses: actions/checkout@v7
      - name: Scan dossiers and reports for personal data
        shell: pwsh
        run: ./build/scripts/verify-dossier.ps1 -Path samples
```

The script fails the job on a schema error, a file over 1 MB, a user-profile or drive-letter path, a MAC-like string or a GUID. GitHub also documents artifact attestations and workflow dependency lockfiles \[S18\]; evaluate both before 1.0.

## 6. Coding standards

### 6.1 Language

- C# 14 on .NET 10, nullable on. No null-forgiving `!` without a comment saying why.
- File-scoped namespaces, one type per file, `internal` and `sealed` by default.
- Immutable data as `record`, or `readonly record struct` for small values. `required` members on data objects. Collection expressions where they read better.
- `var` only when the type is obvious from the right-hand side.
- No `#region`, and no `#if` for features: use feature flags.

### 6.2 Architecture

- The reference table in §2.4 is law, and `Monogatari.Architecture.Tests` enforces it.
- Providers never throw for expected failures. They return `Reading<T>` with `Availability` and `Provenance`.
- Provenance stops at the application layer. View models receive a `MetricView` (value, unit, class, source, flags), never raw readings.
- Analytics, themes, exports and report parsing are pure and deterministic: no clock, no unseeded randomness, no I/O beyond the stream a parser is handed.
- Inject `TimeProvider`, store UTC, convert at the edge. Units live in names (`RemainingMwh`, `VoltageMv`, `RateMw`), and capacities are never stored as `double`.

### 6.3 Async and errors

- Public async methods end in `Async` and take a `CancellationToken` as the last parameter. Libraries use `ConfigureAwait(false)`; the app does not.
- No `async void` outside UI event handlers, and no `.Result` or `.Wait()`.
- Streams of readings use `Channel<T>` or `IAsyncEnumerable<T>`. Only the app touches the UI thread, through one dispatcher abstraction.
- Exceptions are for bugs and unrecoverable states; expected failures are values. Catch only at boundaries, log with context, never swallow. `OperationCanceledException` is not an error.

### 6.4 Logging

- `ILogger<T>` with `LoggerMessage` source generation; no string interpolation in log calls.
- Never log serial numbers, computer names or user paths; hashes only.
- Local rolling files (7 files of 5 MB). “Export diagnostics bundle” redacts before it zips.

### 6.5 UI

- View models use CommunityToolkit.Mvvm (`[ObservableProperty]`, `[RelayCommand]`) and know nothing about views.
- Compiled bindings with `x:DataType` everywhere. Code-behind holds view-only logic.
- No hard-coded colours, fonts or spacing outside token dictionaries; styles use `DynamicResource`.
- Animation runs only through `IRenderClock`. Controls own no timers.
- Every custom control ships with an automation peer, keyboard behaviour and a table or text fallback. All visible strings come from resources.

### 6.6 Testing

- Names: `Method_Scenario_Expected`. One behaviour per test, arranged as arrange, act, assert.
- Hardware code is tested through replay fixtures from `samples/dossiers`; no test needs a battery.
- Snapshot tests for exports and reports, golden datasets for analytics, and a regression test with every bug fix.
- Coverage guide: Analytics and Reports 90% of lines, Core 80%, the rest informational. No `Thread.Sleep`; fake the `TimeProvider`.
- UI screenshot tests run on the software renderer so output is deterministic.

### 6.7 Performance, security and documentation

- Measure first. No allocations on the render path, and paints and paths are reused. A hidden window runs no timers and no animation.
- No network by default; the update check is opt-in. Fixtures contain no serials or computer names, and CI scans for them.
- Parse reports and theme files with size, depth and time limits, with DTDs and external entities off.
- XML docs on public types in libraries, a one-paragraph README per project, an ADR for every decision that is costly to reverse.

### 6.8 Definition of done (pull request template)

- [ ] Builds with warnings as errors, formatted, tests added or updated
- [ ] Provenance preserved; no bare numbers reach a view model
- [ ] Strings externalised; accessibility considered (keyboard, name, contrast)
- [ ] No new dependency without licence, size and maintenance notes
- [ ] ADR written if a decision was made; docs updated
- [ ] Fixtures redacted if the change adds any

## 7. Naming rules

Banned names for types and folders: `Manager`, `Helper`, `Util`, `Utils`, `Common`, `Misc`. If a name needs one of them, the design isn’t finished.

| Thing | Rule | Example |
| --- | --- | --- |
| Repository | kebab-case | `battery-monogatari` |
| Solution | `Monogatari.slnx` |  |
| Projects, assemblies, root namespaces | `Monogatari.<Area>[.<Sub>]` | `Monogatari.Providers.Windows` |
| Test projects | `<Project>.Tests` | `Monogatari.Analytics.Tests` |
| Folders | PascalCase and mirror the namespaces | `Monogatari.Core/Readings` |
| Files | One type per file, file name equals type name. Partials `Type.Part.cs`. Views `NameView.axaml` with `NameView.axaml.cs` | `BatterySample.cs` |
| Interfaces | `I` prefix | `IBatteryProvider` |
| Classes | PascalCase nouns with a role suffix: `Provider`, `ViewModel`, `View`, `Window`, `Options`, `Exception`, `Parser`, `Renderer`, `Job`. `Service` only for stateful application services | `BatteryClassProvider`, `DashboardViewModel` |
| Enums | Singular; `[Flags]` enums plural | `Availability`, `PowerStateFlags` |
| Methods | Verbs; async methods end in `Async`; booleans start with `Is`, `Has` or `Can` | `ReadStaticAsync`, `IsCharging` |
| Fields, locals, constants | Private fields `_camelCase`, locals camelCase, constants PascalCase | `_timeProvider` |
| Units and time in names | `Mwh`, `Mw`, `Mv`, `Ma`, `DeciKelvin`, `Utc`, `Duration` | `RemainingMwh`, `StartUtc` |
| String resources | `Area.Screen.Element` | `Dashboard.Hero.StateDischarging` |
| AXAML style classes | lowercase kebab-case | `chip-device-dependent` |
| Theme ids and tokens | Ids kebab-case; token keys lowercase and dotted | `neon-tokyo`, `surface.base`, `chart.series.0` |
| Database | snake\_case, singular table names, a unit suffix on every measured column | `capacity_point.full_mwh`, `ts_utc` |
| Indexes and migrations | `ix_<table>_<columns>`; `NNNN_description.sql` | `ix_sample_battery_id_ts_utc`, `0001_initial.sql` |
| JSON and CSV | JSON keys camelCase, CSV headers snake\_case, timestamps ISO 8601 in UTC | `remainingMwh`, `remaining_mwh` |
| Fixtures | `<oem>-<model>-<windows-build>-<language>`, lowercase | `samples/dossiers/generic-laptop-26100-en.zip` |
| Tests | Class `<Subject>Tests`, method `Method_Scenario_Expected` | `Health_FullAboveDesign_ReturnsCalibrating` |
| Branches | See §8 | `feature/42-health-chart` |
| Tags | `v<MAJOR>.<MINOR>.<PATCH>[-<pre>.<n>]` | `v0.1.0-beta.2` |
| Commits | Conventional Commits | `feat(providers): read the battery tag` |
| ADRs and spikes | `docs/adr/NNNN-kebab-title.md`, `docs/spikes/spN-kebab-title.md` | `0002-single-process-mvp.md` |
| Feature flags | `FeatureFlags.<PascalName>` in code, `features.<kebab-name>` in configuration | `FeatureFlags.Insights` |
| Issue labels | `area:*`, `type:*`, `device:*`, `priority:*` | `area:providers` |

## 8. Branching and versioning strategy

Trunk-based development. A solo project doesn’t need long-lived branches, and years of maintenance doesn’t change that.

### 8.1 Branches

- `main` is always releasable. Everything reaches it through a pull request, squash-merged, with the pull request title as the Conventional Commit message.
- Branch names: `feature/<issue>-<slug>`, `fix/<issue>-<slug>`, `docs/<slug>`, `chore/<slug>`, and `spike/<id>-<slug>`. Spike branches are never merged: write the findings to `docs/spikes/`, then delete the branch.
- `release/<major>.<minor>` exists only when an older line needs patches after 1.0. `hotfix/<version>` branches from the release tag, merges into the matching `release/*` branch, and is forward-ported to `main`.
- Keep branches short: about 400 changed lines and three days at most, rebased on `main` daily. Unfinished work merges behind a feature flag.
- Review: as a solo developer, review your own pull request against the checklist (§6.8) and wait for CI. `CODEOWNERS` names you. Add a second required reviewer when a contributor joins, and require one now for changes to `.github/`, `Directory.*` and `docs/adr/`.

### 8.2 Versions, commits, changelog

- SemVer. MinVer derives the version from the nearest `v*` tag. Stay on `0.y.z` until 1.0, with `-beta.N` and `-rc.N` pre-releases. The database, theme pack, JSON export and report model each carry their own schema version.
- Conventional Commits. Types: `feat`, `fix`, `perf`, `refactor`, `test`, `docs`, `build`, `ci`, `chore`, `revert`. Scopes: `providers`, `storage`, `collector`, `analytics`, `reports`, `charts`, `themes`, `export`, `app`, `diagnostics`, `probe`, `ci`, `deps`. A breaking change adds `!` and a `BREAKING CHANGE:` footer.
- The changelog is generated from commits at release time and then edited by hand into release notes.

### 8.3 Dependencies and fixtures

- Dependabot opens grouped weekly pull requests with a 7-day cooldown. The first Monday of each month is upgrade day: merge the grouped updates, and rerun the device matrix whenever Avalonia or SkiaSharp change. Security updates are merged immediately.
- A pull request that adds a dossier or report must pass the scrub check and say which device and Windows build produced it.

### 8.4 Support policy after 1.0

The latest minor release gets features and fixes. The previous minor gets security and data-loss fixes for six months.

### 8.5 Outside contributions

- Contributors work from forks and open pull requests. Commits carry a DCO sign-off (`git commit -s`) and there is no CLA \[S16\].
- Ask for an issue first for anything larger than a small fix. Label small, well-scoped work `good first issue`.
- Workflow runs from first-time contributors need your approval \[S18\]. Review `.github/` and `Directory.*` changes by hand.
- Aim to give every pull request, bug and device report a first response within about a week. There is no support SLA, and `SUPPORT.md` says so.
- The code of conduct applies in issues, Discussions and pull requests. Moderate early and consistently.
- Discussions categories: Announcements, Q&A, Ideas, Show and tell (screenshots and themes), Device compatibility.
- Triage weekly: label new issues (`area:*`, `type:*`, `device:*`, `priority:*`), close duplicates, and ask for the missing dossier or Windows build with a saved reply.

## 9. Release and maintenance process

**Release checklist**

1. CI is green on `main`, the changelog is edited, and the `vX.Y.Z` tag is created from `main`.
2. Run the device matrix: laptop on battery, charging and through sleep and resume as a standard user; the desktop with the UPS; any beta devices. Record results in `docs/device-lab/`.
3. A 72-hour soak for MVP-class releases; a smoke test for patches.
4. `release.yml` publishes the ZIP and checksum, plus signing once it exists.
5. Verify the artefact on a clean account: it runs, makes no network traffic by default (check a firewall log), and removes cleanly.
6. Announce, then triage issues and device reports within a week.

**Yearly upkeep.** .NET 10 is supported until Nov 2028 \[S12\]. Even-numbered releases are LTS, so plan the move to the next one in 2027 and confirm the date on the policy page. Treat an Avalonia major upgrade as a milestone of its own. Review dependencies and licences twice a year, and re-run the powercfg corpus after every Windows feature update.

## 10. Day-0 checklist

1. Create `battery-monogatari` under the `RaneKun` account as a public repository and apply the settings in §2.1, with Issues, Discussions and private vulnerability reporting switched on. Check Settings, Advanced Security: the dependency graph must be on or the `review` check fails.
2. Add the files from §3: `global.json`, `nuget.config`, `.editorconfig`, `.gitattributes`, `.gitignore`, `BannedSymbols.txt` and the three `Directory.*` files.
3. Run `dotnet new sln` (it creates `Monogatari.slnx` \[S6\]). Create `Monogatari.Core` and `Monogatari.Architecture.Tests` from the templates in §3.9 and commit.
4. Add the workflows from §5, make `build-test` pass, then switch on branch protection.
5. Add the C0 packages from §4, run `dotnet restore`, and commit the `packages.lock.json` files.
6. Write ADR 0001 (Avalonia, conditional on SP1), 0002 (single process for the MVP), 0003 (test stack) and 0004 (public repository and licence).
7. Create `Monogatari.Providers.Windows`, `Monogatari.Diagnostics` and `Monogatari.Probe`, and start C0.
8. Add the issue forms, including `device_report.yml`, the Discussions categories and labels, the pull request template and the community files in §2.5.
9. Record your reference devices in `docs/device-lab/devices.md`.

## 11. Decisions and open decisions

Revision 3: items 1 and 2 are decided. Items 3 to 7 are open with safe defaults and do not block the first public commit (§11.1).

1. **Licence. Decided (15 Dec 2026):** Apache-2.0 for code and docs, with CC0 1.0 for `samples/` (§11.2).
2. **Repository visibility. Decided:** public from day one on GitHub, with Issues, Discussions and Releases. It affects ARM64 runner access \[S13\], review habits and how people send device reports.
3. **Code signing** for direct downloads: Store-signed MSIX only, or a certificate (SP8).
4. **Name clearance.** A trademark search for “Battery Monogatari” and the theme names. `TRADEMARKS.md` says how the name may be used.
5. **Reference hardware**, including a second laptop brand for the device lab. The public documents name no personal hardware; add models only if you want them public.
6. **Avalonia developer tools.** What the individual plan includes \[S2\].
7. **Telemetry.** Stay at none, or add an opt-in crash and health report later.

### 11.1 Status on 15 Dec 2026

- **Decided.** A public repository from day one at `github.com/RaneKun/battery-monogatari` (not created yet), with public Issues, Discussions and Releases. Community device reports are a core activity, not an afterthought. Apache-2.0 for code and docs, CC0 1.0 for `samples/`, DCO sign-off with no CLA, and `TRADEMARKS.md` for the name and logo (§11.2) were confirmed by the owner on 15 Dec 2026, and Windows 7, 8 and 8.1 are dropped.
- **Open, with safe defaults.** Code signing (decide at SP8, before the first signed release), name clearance (before any commercial release or Store listing), reference hardware (none named in public documents), Avalonia developer tools (check during SP1) and telemetry (none). The licence choice began as a non-lawyer’s recommendation; have a lawyer confirm it if commercial plans grow.

### 11.2 ADR-0004: Public repository and licence

**Context.** The project is public so that people can test unusual laptops, UPS models and batteries, send redacted device dossiers, report bugs and give feedback. It is a Windows app on .NET whose main dependencies are permissively licensed: Avalonia, CommunityToolkit.Mvvm and CsWin32 are listed as MIT on NuGet \[S1, S9, S11\].

**Options compared**

| Question | MIT | Apache-2.0 | GPLv3 |
| --- | --- | --- | --- |
| What it is | Permissive; keep the copyright and licence notice \[S14\] | Permissive; keep the notices and state your changes \[S14\] | Strong copyleft: source stays open and derivatives use the same licence \[S14\] |
| Patent grant | None stated | Express grant from contributors \[S14\] | Grant from contributors \[S14\] |
| Trademark | Silent | The licence grants no trademark use \[S14\] | Not addressed in the summary |
| Closed-source forks | Allowed | Allowed | Not allowed: forks must publish their source under GPLv3 |
| Reuse of your libraries by other tools | Easy | Easy | Only by GPL-compatible projects |
| Mixing with the dependencies | Compatible | Compatible; Apache 2.0 code can go into GPLv3 projects, not the reverse \[S15\] | Compatible; the combined work is GPLv3 |
| Store distribution | Expected to be fine; verify in SP8 | Expected to be fine; verify in SP8 | Needs checking against the Store terms, and relicensing later would need every contributor’s consent under DCO \[S16\] |
| Company and OEM contributors | Comfortable | Most comfortable: patent grant and clear contribution terms | Some companies avoid it (my assessment) |
| Protection against clones | None | None | Legal only: forks must publish source |
| Paperwork | One short file | LICENSE and NOTICE | LICENSE, plus source offers when distributing |
| Fit for Battery Monogatari | Good | Best | Weaker |

**Decision (confirmed by the owner on 15 Dec 2026).** Apache-2.0 for code and documentation; CC0 1.0 for the contributed corpus in `samples/`; each bundled font under its own open licence; no licence for the name and logo (`TRADEMARKS.md`); DCO sign-off and no CLA.

**Why**

- The goals are adoption, community device data and outside contributions. Permissive licences carry the least friction.
- Apache-2.0 adds an express patent grant and clear contribution terms, which matter once company or OEM staff contribute. MIT has neither.
- GPLv3 would stop closed-source forks, but it also blocks reuse of the providers and the Probe by other tools, complicates a Store release and any later relicensing, and most of the stack is permissive anyway.
- The realistic threat is repackaged builds with ads or malware. Copyleft doesn’t stop that. A trademark policy, official releases with checksums and one clear download page do.

**Consequences.** Ship `NOTICE` and third-party notices. Anyone may fork and sell, so the brand rests on `TRADEMARKS.md`. Dossiers are CC0, and the form tells reporters so. Every dependency, font and asset needs a recorded licence (`assets/LICENSES.md`).

**What would change this.** A strong wish to keep every fork open (choose GPLv3, and add a CLA if you want to keep dual-licensing options), a dependency under GPL, or a Store policy that conflicts with the licence.

**Not legal advice.** I am not a lawyer. Treat this as a reasoned starting point, and have a lawyer confirm it if you plan to sell the software or accept corporate contributions.

### 11.3 Community templates (copy verbatim)

`.github/ISSUE_TEMPLATE/config.yml`:

```yaml
blank_issues_enabled: false
contact_links:
  - name: Ask a question or share an idea
    url: https://github.com/RaneKun/battery-monogatari/discussions
    about: Use Discussions for questions, ideas and show-and-tell
  - name: Report a security problem
    url: https://github.com/RaneKun/battery-monogatari/security/advisories/new
    about: Private reporting only. Do not open a public issue
```

The repository does not exist yet, so these links return 404 until it is created at `github.com/RaneKun/battery-monogatari`.

`.github/ISSUE_TEMPLATE/device_report.yml`. The `required` validations and the `upload` element belong to GitHub’s form schema, and required fields only work in public repositories \[S17\]. On 15 Dec 2026 the schema page showed `accept` as a *validation* key of `upload` (not an attribute), so it sits under `validations`; the page also says the schema is in public preview and subject to change:

```yaml
name: Device report
description: Share a redacted device dossier so the project can support your laptop, battery or UPS
title: "[Device] "
labels: ["type:device-report", "needs-triage"]
body:
  - type: markdown
    attributes:
      value: |
        Reports are public and effectively permanent. Create the dossier in **Public mode**, open the file and check it before you upload it.
  - type: input
    id: model
    attributes:
      label: Device model
      description: A laptop model, or the make and model of the UPS
    validations:
      required: true
  - type: input
    id: windows_build
    attributes:
      label: Windows version and build
      placeholder: Windows 11 24H2, build 26100
    validations:
      required: true
  - type: dropdown
    id: kind
    attributes:
      label: What is it?
      options:
        - Laptop
        - Desktop with a USB UPS
        - Tablet or 2-in-1
        - Peripheral (headset, controller, mouse)
        - Other
    validations:
      required: true
  - type: textarea
    id: unusual
    attributes:
      label: What is unusual or wrong?
      description: Missing values, odd numbers, charge limits, a replaced battery, and so on
  - type: upload
    id: dossier
    attributes:
      label: Dossier file (JSON)
      description: Generated in Public mode and checked by you
    validations:
      required: true
      accept: ".json"
  - type: checkboxes
    id: privacy
    attributes:
      label: Privacy check
      options:
        - label: I opened the file and it contains no serial numbers, names, paths or addresses
          required: true
        - label: I understand that this report is public and that the file is released under CC0 1.0
          required: true
```

`.github/ISSUE_TEMPLATE/bug_report.yml`:

```yaml
name: Bug report
description: Something looks wrong or broke
title: "[Bug] "
labels: ["type:bug", "needs-triage"]
body:
  - type: input
    id: version
    attributes:
      label: App version
      description: Shown on the About screen
    validations:
      required: true
  - type: input
    id: windows_build
    attributes:
      label: Windows version and build
    validations:
      required: true
  - type: textarea
    id: steps
    attributes:
      label: What happened, and what did you expect?
      description: Steps help most. Do not paste serial numbers or personal paths
    validations:
      required: true
```

`feature_request.yml` follows the same pattern with a single required description field.

**Labels.** `area:app`, `area:providers`, `area:storage`, `area:reports`, `area:themes`, `area:docs`, `area:ci`; `type:bug`, `type:device-report`, `type:feature`, `type:question`; `device:<oem>` created as needed; `priority:high`, `priority:normal`, `priority:low`; `needs-triage`, `needs-dossier`, `good first issue`, `help wanted`.

**Discussions categories.** Announcements, Q&A, Ideas, Show and tell, Device compatibility.

## 12. Sources

Opened on 1 Dec 2026.

- &#91;S1\] Avalonia.Desktop on NuGet — https://www.nuget.org/packages/Avalonia.Desktop/
- &#91;S2\] What’s new in Avalonia 12.2 — https://avaloniaui.net/blog/release-12-2
- &#91;S3\] Avalonia.Skia on NuGet — https://www.nuget.org/packages/Avalonia.Skia/
- &#91;S4\] Avalonia.Headless.XUnit on NuGet — https://www.nuget.org/packages/Avalonia.Headless.XUnit
- &#91;S5\] xUnit.net Core Framework v3 4.0.0 release notes — https://xunit.net/releases/v3/4.0.0
- &#91;S6\] dotnet new sln defaults to SLNX — https://learn.microsoft.com/en-us/dotnet/core/compatibility/sdk/10.0/dotnet-new-sln-slnx-default
- &#91;S7\] Testing with dotnet test (Microsoft Testing Platform mode) — https://learn.microsoft.com/en-us/dotnet/core/testing/unit-testing-with-dotnet-test
- &#91;S8\] GitHub changelog: Windows 11 arm64 VS2026 image generally available — https://github.blog/changelog/2026-08-20-windows-11-arm64-vs2026-image-generally-available
- &#91;S9\] CommunityToolkit.Mvvm on NuGet — https://www.nuget.org/packages/CommunityToolkit.Mvvm/
- &#91;S10\] Microsoft.Data.Sqlite on NuGet — https://www.nuget.org/packages/Microsoft.Data.Sqlite
- &#91;S11\] Microsoft.Windows.CsWin32 on NuGet — https://www.nuget.org/packages/Microsoft.Windows.CsWin32
- &#91;S12\] .NET support policy — https://dotnet.microsoft.com/en-us/platform/support/policy

Added in revision 2:

- &#91;S13\] GitHub Actions now supports Windows on Arm runners for all public repos — https://blogs.windows.com/windowsdeveloper/2025/04/14/github-actions-now-supports-windows-on-arm-runners-for-all-public-repos/
- &#91;S14\] Licenses overview (MIT, Apache-2.0, GPL-3.0) — https://choosealicense.com/licenses/
- &#91;S15\] Apache License v2.0 and GPL compatibility — https://apache.org/licenses/GPL-compatibility.html
- &#91;S16\] Developer Certificate of Origin (Linux Foundation guidance) — https://bestpractices.linuxfoundation.org/ip/contribution-mechanisms-dco.html
- &#91;S17\] Syntax for GitHub’s form schema — https://docs.github.com/en/communities/using-templates-to-encourage-useful-issues-and-pull-requests/syntax-for-githubs-form-schema
- &#91;S18\] Approving workflow runs from forks — https://docs.github.com/en/actions/how-tos/manage-workflow-runs/approve-runs-from-forks

Added in revision 3 (15 Dec 2026):

- &#91;S19\] Roslyn issue 41640, the link in the compiler’s own `EnableGenerateDocumentationFile` message — https://github.com/dotnet/roslyn/issues/41640

Added in revision 4 (17 Dec 2026):

- &#91;S20\] NuGet error NU1004, the packages lock file is inconsistent with the project dependencies — https://learn.microsoft.com/en-us/nuget/reference/errors-and-warnings/nu1004
- &#91;S21\] GitHub REST API, get a diff of the dependencies between commits (403 for private repositories without Advanced Security, and for forks) — https://docs.github.com/en/rest/dependency-graph/dependency-review
