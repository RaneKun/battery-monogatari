# ADR 0001: Avalonia for the desktop UI

- **Status:** Proposed. It becomes Accepted, or is replaced by an ADR choosing WPF, at gate G1 after spike SP1.
- **Date:** 2026-12-15

## Context

The product’s identity is visual: a hero ring, purpose-built charts and themes, drawn by one renderer that also draws the exports (specification review, D3). The candidates were Avalonia 12 (Skia-drawn) and WPF. WinUI 3 and Uno were rejected for this app.

## Decision

Use Avalonia 12, with WPF as the fallback. Spike SP1 builds the hero ring, one chart and one theme in both and measures CPU time, wake-ups, memory, cold start and a Narrator check (audit, section 8.2).

## Consequences

Only `Monogatari.App` references Avalonia (Handbook, section 2.4). If SP1 fails, the shell and the hero move to WPF before milestone C4 starts, and the core libraries are untouched. The version of Avalonia is pinned in `Directory.Packages.props` when the app project is added.
