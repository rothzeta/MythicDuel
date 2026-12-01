task: MD-005-FIX-1
status: complete
outcome: Corrected the prepared Seat2 declaration and cleared the required combined combat verification gate.
disposition: Correction verified and ready for Coordinator review.
source_baseline: 39bab64eb5c8438f3b9b1813d18065e7570ed43f
integration_revision: dda83a7a133272cbd6c2e26792754a27bc7ac12e
producer_revision: 9fe10b3964f13b13a1c05ffe4edc46a4194dbf28
original_tested_revision: c5218818544886796202f93730b3b8594b9bfd73
candidate_revision: 2c0e0aa869a1b0f989367ae992baaa9d00d823ea
tested_revision: 2c0e0aa869a1b0f989367ae992baaa9d00d823ea
artifacts:
  - reports/adoption-campaign/M1/MD-005-fix-1.md
  - Support/MD-005P/FixtureCombatCheck/Program.cs
  - reports/adoption-campaign/M1/MD-005.md
verification:
  - Matched the prior failure on the exact merge and original combined candidate.
  - Built and ran both combat consumers on the corrected combined revision. All four commands exited 0.
  - Reran the turn, session and contract consumers and all 84 reference tests at the corrected revision.
review: not-run
discoveries:
  - The regenerated App and Engine assembly metadata contains the corrected Git revision, so the live composition fingerprint differs from the prior build.
blockers: []

## Correction and results

The Coordinator authorized the final Seat2 case setup in
`Support/MD-005P/FixtureCombatCheck/Program.cs`. The case now starts in
Seat2 Combat on turn 5. Seat1 is on personal turn 2 with maximum Offerings
2, Seat2 is on personal turn 3 with maximum Offerings 3, and A entered on
turn 4. The only executable change is to that prepared input. The full
position, charge, target, damage, readiness, ordered fact, canonical
round-trip and input preservation assertions still run.

The original combined run exited 134 because its final Seat2 setup used
turn 6. `DuelOwner.Decode` rejected the position at the canonical
round-trip with `Invalid resources, zones or personal turn.` The same
failure was reproduced on a scratch copy of the exact merge before the
live join. The earlier scratch correction established that turn 5 also
requires A to predate that turn. [Original integration and failure evidence](MD-005.md#integration)

At the corrected revision the full pure runner passed. Seat2's Assault
budget fell from one to zero against X. A exhausted and took 3 damage.
X stayed ready and took 1. The run output matched the passing scratch
correction.

The live runner passed with composition
`36BF27CA72FC4019A4D92C0F76174D6D898A9682F0BAAA32BA3D69FDA02D5A1F`.
At step 8 and world revision 1, the pending capture kept Seat2's
`d-13` decision, the Combat resume, one remaining Assault and Shrine
damage 4. Block B resolved identically before and after in-memory restore.
The third-Shrine pass published damage, break and Seat1's win in order
and preserved the terminal checkpoint on later attempts.

The original MD-005 brief and report are preserved. Producer branch
`ruach/mythicduel-m1-md-005p` still resolves to `producer_revision`.

## Verification

Commands ran from the retained checkout root. Raqia's Git link and vendor
HEAD matched `82abe6517d02cb416cb4c0ff08cddeaf2dace26a`. The SDK was
10.0.401. Full logs are under `/tmp/md-005-fix-1.hlnNyW5k/`.

| Command | Result at `tested_revision` |
| --- | --- |
| `dotnet build Support/MD-005P/FixtureCombatCheck/FixtureCombatCheck.csproj -m:1` | Exit 0 with the existing CS8603 in `RandomLegalBot.cs:11`. |
| `dotnet run --project Support/MD-005P/FixtureCombatCheck/FixtureCombatCheck.csproj --no-build` | Exit 0 and `Fixture combat oracle checks passed.` |
| `dotnet build Support/MD-005/FixtureCombatSessionCheck/FixtureCombatSessionCheck.csproj -m:1` | Exit 0, zero warnings. |
| `dotnet run --project Support/MD-005/FixtureCombatSessionCheck/FixtureCombatSessionCheck.csproj --no-build` | Exit 0 and `Live fixture combat checks passed.` |
| `dotnet format whitespace --folder --verify-no-changes --include Support/MD-005P/FixtureCombatCheck/Program.cs` | Exit 0 on the committed source. |
| `dotnet build MythicDuel.App/MythicDuel.App.csproj -m:1` | Exit 0. |
| `dotnet build Support/MD-004/FixtureTurnCheck/FixtureTurnCheck.csproj -m:1` and `dotnet run --project Support/MD-004/FixtureTurnCheck/FixtureTurnCheck.csproj --no-build` | Both exit 0. The turn consumer observed the corrected composition fingerprint. |
| `dotnet build Support/MD-003/FixtureSessionCheck/FixtureSessionCheck.csproj -m:1` and `dotnet run --project Support/MD-003/FixtureSessionCheck/FixtureSessionCheck.csproj --no-build` | Both exit 0. The separate fixture's isolation, receipt, owner veto and restore cases passed. |
| `dotnet build Support/MD-003C/FixtureContractCheck/FixtureContractCheck.csproj -m:1` and `dotnet run --project Support/MD-003C/FixtureContractCheck/FixtureContractCheck.csproj --no-build` | Both exit 0. |
| `dotnet build MythicDuel.slnx -m:1` and `dotnet test MythicDuel.slnx -m:1` | Both exit 0. Seven Engine and 77 POC tests passed with approved VSTest loopback access. NuGet reported NU1900 for unavailable vulnerability data. |

| Evidence | SHA-256 |
| --- | --- |
| Original exact merge failure `/tmp/md-005-exact-merge.MiGrgvYk/run.log` | `c2fa01511d330077f855d7edbe7f714e1e7053414e8a920c155be28e3bed62a8` |
| Original combined failure `/tmp/md-005-combined.Pz1MWVOi/pure-run.log` | `300d82e7dbb81bc30b15aeee120675e0e8d979c3fd72280026332d683704a9b3` |
| Corrected `pure-run.log` | `01d77c777f50e723c20855edae0999e33344b6e1182d2f229557ea4feef553c9` |
| Corrected `live-run.log` | `a847623006ce78c9904d2097f56c5fe06e43c3093a9acad7e6fc0d46081f1772` |

The candidate diff between `source_baseline` and `candidate_revision`
contains only the prepared-input change. The simulator, POC Core, run
commands, SDK selection and Foundation pin match the previous evidence.
This follow-up reuses the POC single game and 100-game batch, along with
the Foundation pin evidence. [Reference verification](MD-003.md#verification-commands)

The pinned validator
`bun .agents/skills/ruach-handoff/scripts/validate.ts reports/adoption-campaign/M1/MD-005-fix-1.md --repo .`
exited 0 with `ok: true` and resolved all listed revisions.
