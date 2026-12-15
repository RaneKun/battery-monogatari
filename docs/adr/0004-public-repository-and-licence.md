# ADR 0004: Public repository and licence

- **Status:** Accepted
- **Date:** 2026-12-15

The analysis below was prepared by an AI assistant for the owner and is copied from the engineering handbook, section 11.2; first-person remarks in it are the assistant’s, and it is not legal advice. The owner adopted its recommendation on 15 Dec 2026. Source numbers such as S13 refer to the sources list at the end of `docs/product/05-engineering-handbook.md`.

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
