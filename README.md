# Battery Monogatari

Battery Monogatari tells the story of your Windows battery: how it is doing now, how it has aged and what that means, with an anime-retro look and with every number traceable to where it came from.

> **Status: pre-alpha.** The project is at milestone C0, the *Truth Probe*: a small command-line tool that finds out what real batteries and UPS devices report to Windows. There is nothing to download yet. The first public release will be `v0.0.1 "Public Probe"`.

## Why a probe comes first

Batteries report very different things. Some give a cycle count, some a temperature, many give neither, and a UPS may or may not appear at all. Rather than build an app around assumptions, the project starts by collecting what real hardware exposes, so the app can show *Not reported by this battery* instead of a made-up number.

## How you can help

- **Send a device report.** When the Probe ships, run it on your laptop or desktop and attach the redacted JSON file it produces with the *Device report* issue form. The Probe removes serial numbers, names and paths and shows you the exact file before you save it. See [docs/privacy.md](docs/privacy.md).
- **Report bugs and share ideas** in [Issues](https://github.com/RaneKun/battery-monogatari/issues) and [Discussions](https://github.com/RaneKun/battery-monogatari/discussions).
- **Contribute code or docs.** Start with [CONTRIBUTING.md](CONTRIBUTING.md).

## Build from source

You need Windows, Git and the .NET SDK version pinned in [global.json](global.json) (the .NET 10 SDK).

```powershell
dotnet restore Monogatari.slnx
dotnet build Monogatari.slnx
dotnet test --solution Monogatari.slnx
```

`build/scripts/bootstrap.ps1` runs the same steps CI runs, including the format check.

## Documents

- [docs/product](docs/product): the specification review, product requirements, technical design, final architectural audit and engineering handbook. Where they disagree, the audit wins.
- [docs/roadmap.md](docs/roadmap.md): the milestones.
- [docs/adr](docs/adr): architecture decision records.
- [docs/privacy.md](docs/privacy.md): what a device report contains and what is public.

## Licence

Code and documentation are licensed under the [Apache License 2.0](LICENSE) (see also [NOTICE](NOTICE)). The contributed corpus in [samples](samples) is dedicated to the public domain under [CC0 1.0](samples/LICENSE). The name and logo are not licensed; see [TRADEMARKS.md](TRADEMARKS.md).
