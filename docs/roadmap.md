# Roadmap

The plan to the first release, **First Light**, comes from the final architectural audit (`docs/product/04-final-architectural-audit.md`, section 8). The audit has the effort estimates; this page has the order and the goals.

| Milestone | Goal | Done when |
| --- | --- | --- |
| **C0 Truth Probe** (in progress) | A public command-line probe, the data-model decisions it forces, and the public project kit. Released as `v0.0.1 "Public Probe"` | See the audit, section 8.1. Gate G2: data model and standard-user access |
| **SP1 Renderer gate** | Avalonia against WPF on the hero ring, one chart and one theme | Gate G1: UI stack confirmed or switched |
| **C1 Truth** | Provenance, reconciliation flags, unit normalisation, battery identity and replacement detection | Fixtures from C0 pass; flags are visible in Probe output |
| **C2 Memory** | In-process collector, history database and retention, gap handling, capacity-point job | A 72-hour soak on a laptop; database and CPU budgets met |
| **C3 Reports** | powercfg XML generate and parse, backfill, a lightweight viewer, privacy scrub | The corpus of real reports parses; first-run backfill in 30 s or less |
| **C4 Face** | Shell, hero, runtime estimate, details, health chart, Chronicle milestone cards, one theme, static tray icon, autostart, settings, first-run flow, accessibility baseline | Acceptance criteria 1 to 7 and 12 |
| **C5 Ship** | Portable ZIP and CI release, About screen, README, soak on two devices | Acceptance criteria 8 to 11 |

After First Light: 1.0 (more themes, exports, notifications, the insight engine, the live tray glyph), then later items such as the full Chronicle timeline and Theme Studio. The audit, sections 5 and 7, has the full lists.

Dates are deliberately absent. The audit puts First Light at 27.8 focused weeks plus buffer, which is more than a year at part-time pace; the honest shortcut it recommends is shipping the Public Probe first.
