# ADR 0002: One process for the MVP

- **Status:** Accepted
- **Date:** 2026-12-15

## Context

The specification review proposed a separate collector process, a named pipe and two database files. The audit found that too heavy for a solo developer (finding B-05, decision AD-01).

## Decision

The collector runs as a hosted service inside the app, which stays resident in the tray, with one SQLite file. It moves into its own executable only if the budgets in the audit, section 4, fail.

## Consequences

History is collected only while the app process is running; the collector handles gaps explicitly (AD-13). A separate collector process and its IPC remain a Later item.
