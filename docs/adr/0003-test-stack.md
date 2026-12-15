# ADR 0003: Test stack

- **Status:** Accepted for C0. The Avalonia headless pairing is still to be validated.
- **Date:** 2026-12-15

## Context

The audit (AD-11) chose xunit.v3 on Microsoft Testing Platform. On 15 Dec 2026 the official `xunit3` project template for net10.0 referenced the package `xunit.v3.mtp-v2`, and the `xunit.v3` metapackage resolves to it.

## Decision

Test projects use `xunit.v3.mtp-v2` and Shouldly, added by `Directory.Build.targets`. `global.json` opts `dotnet test` into Microsoft Testing Platform, and CI runs `dotnet test --solution`. Verify joins with the first snapshot test. The pairing of Avalonia headless tests with xunit.v3 is validated in C0, with documented fallbacks.

## Consequences

Test projects are executables, set in `Directory.Build.targets`. Under Microsoft Testing Platform a test project that finds no tests fails the run, so create a test project together with its first test. Confirm `dotnet test --solution` on the real solution before C0 ends.
