task: MD-005-FIX-2
status: complete
outcome: The final Seat2 producer check starts from a reachable turn-5 Combat position and rejects the inherited impossible entry and readiness.
source_baseline: d9d57b725e4bc0f813e36349a398fb013209935b
prior_reviewed_revision: 2c0e0aa869a1b0f989367ae992baaa9d00d823ea
finding_source_revision: 63b6eb60036499fe1c95044f1ce6eab862175ed9
candidate_revision: 22a1be97fd767da5b002b0988b352474eb4397e9
tested_revision: 22a1be97fd767da5b002b0988b352474eb4397e9
artifacts:
  - assignments/adoption-campaign/M1/MD-005-fix-2.md
  - Support/MD-005P/FixtureCombatCheck/Program.cs
  - reports/adoption-campaign/M1/MD-005-fix-2.md
verification:
  - Two diagnostic runs rejected the inherited entry and readiness before declaration.
  - Both assigned combat builds and both runs exited 0 at the tested revision.
  - A seed-123 live command sequence reached a byte-identical canonical position and committed A's attack on X.
review: not-run
discoveries:
  - C's first Assault against S1-1 accounts for both its exhaustion and Seat2's single remaining Assault.
blockers: []

## Correction

This is the second correction cycle for `MD-005-INITIATIVE-1`. The correction
commit changes only the final Seat2 case in the pure runner.
Its setup assertions cover initiative, the Combat decision actor, personal
turns, Offering maxima, every controlled Being's entry and readiness, and the
remaining Assault. Turn 5 is Seat2's third personal turn, after Seat1's second.
The zero-cost Plays leave Offerings at 2 and 3. [Pure runner](../../../Support/MD-005P/FixtureCombatCheck/Program.cs#L182) · [Fixture oracle](../../adoption/reference/fixture/README.md#fixture-rules-and-stable-boundaries) · [SP-02](../../../docs/plans/raqia-adoption/specs/02-turns-choices.md#minimum-state-machine) · [MD-004](MD-004.md)

| Controlled Beings | Legal entry and readiness before A's declaration |
| --- | --- |
| Seat1 X and Y | Enter exhausted on Seat1's turn 1, ready on Seat1's turn 3, and stay ready. |
| Seat2 A and B | Enter exhausted on Seat2's turn 4 and ready on Seat2's consecutive turn 5. |
| Seat2 C | Enters exhausted on turn 4, readies on turn 5, and exhausts on Seat2's first Assault. Seat1 passes, so S1-1 takes 2 damage and both of its Beings stay ready. |

The seed-123 live sequence played the five Beings in the order shown by the
Battlefields. It advanced each window, retained S1-C0003 on turns 1 and 3,
S2-C0001 on turn 2, and S2-C0006 on turn 4. After C's attack and Seat1's pass,
the serialized owner position matched the prepared input byte for byte,
including zones, Shrines, the current decision and the latest facts. The
host then committed A's direct attack on X. The retained pure check verifies
one Assault spent, zero Offerings and Memory charged, A exhausted with 3 damage,
X ready with 1 damage, the exact result and ordered facts, the canonical
round-trip, and input preservation.

## Verification

Commands ran from the checkout root with SDK 10.0.401. The Raqia Git link and
vendor HEAD both resolved to `82abe6517d02cb416cb4c0ff08cddeaf2dace26a`.
`GIT_TERMINAL_PROMPT=0 git submodule update --init -- vendor/raqia` first exited 1
because the sandbox denied linked-worktree metadata creation, then exited 0
on the approved rerun.

On the launch base plus the precondition assertions, the pure build exited 0
and its run exited 134 at X's turn-4 entry. Y had the same inherited entry.
With only X and Y's entries adjusted to turn 1, the diagnostic build exited 0
and the run exited 134 at B's readiness on its entry turn 5. Both failures
occurred before the final declaration and reproduce finding 1 in
`63b6eb60036499fe1c95044f1ce6eab862175ed9:reports/adoption-campaign/M1/MD-005-review.md`.

| Exact command at the tested revision | Result |
| --- | --- |
| `dotnet build Support/MD-005P/FixtureCombatCheck/FixtureCombatCheck.csproj -m:1` | Exit 0. Existing CS8603 at `RandomLegalBot.cs:11`. |
| `dotnet run --project Support/MD-005P/FixtureCombatCheck/FixtureCombatCheck.csproj --no-build` | Exit 0. All pure combat cases passed. |
| `dotnet build Support/MD-005/FixtureCombatSessionCheck/FixtureCombatSessionCheck.csproj -m:1` | Exit 0, zero warnings. |
| `dotnet run --project Support/MD-005/FixtureCombatSessionCheck/FixtureCombatSessionCheck.csproj --no-build` | Exit 0. All live combat cases passed. |
| `dotnet format whitespace --folder --verify-no-changes --include Support/MD-005P/FixtureCombatCheck/Program.cs` | Exit 0. |
| `dotnet run --project /tmp/md-005-fix-2.3B7R7Eo1/witness/Witness.csproj -- /tmp/md-005-fix-2.3B7R7Eo1/fixture` | Exit 0. The real host executed the public commands with the pure case's fixture definitions. |
| `dotnet run --project /tmp/md-005-fix-2.3B7R7Eo1/prepared/Prepared.csproj` | Exit 0. A scratch copy of the committed pure runner emitted its pre-declaration owner bytes. |
| `cmp /tmp/md-005-fix-2.3B7R7Eo1/witness-position.json /tmp/md-005-fix-2.3B7R7Eo1/prepared-position.json` | Exit 0. Both payload files have SHA-256 `0d120753899d5e5f03e541dceb735b65ccf0f74f7c78a4527e0ec35c81f3339f`. |
| `git diff --check HEAD^ HEAD` | Exit 0 at the correction commit. |

Full logs and command receipts are in `/tmp/md-005-fix-2.3B7R7Eo1/`.

| Log | SHA-256 |
| --- | --- |
| `inherited-run.log` | `7faee4b6f7bbdb374d07e94a49f0ec55a0fbc893fe75201bd89b565a07955143` |
| `inherited-b-run.log` | `a3e039ccc2bcb746fd9eca51cc092ba0dc20c6e25f24adcdf42c3f048fa1e29a` |
| `pure-run.log` | `01d77c777f50e723c20855edae0999e33344b6e1182d2f229557ea4feef553c9` |
| `live-run.log` | `a0069ada4c79f24d140b941eb5b6e700b44f4142e80152f948cf41233b1af072` |
| `witness-tested.log` | `0e398378f53835d3873f1a5cc0933840677f77f948d86638beb66a171f7cadba` |

A source comparison to the previously reviewed revision found no tracked code
or configuration changes outside the pure runner. The retained turn, session,
contract, solution and POC results supply matching reference evidence. They
were not rerun in this correction. Independent review and integration are
pending. [Prior correction verification](MD-005-fix-1.md#verification)

The unchanged assignment SHA-256 is
`b721f3d1c6ab2668b1c4b4274871bfe03673c6e71f01253c03859f8506c2b657`.
`bun .agents/skills/ruach-handoff/scripts/validate.ts reports/adoption-campaign/M1/MD-005-fix-2.md --repo .`
exited 0 with five resolved revision fields and zero diagnostics.
