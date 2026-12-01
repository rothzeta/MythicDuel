task: MD-003C-FIX-1
status: complete
outcome: Corrected the authored Pending defense receipt history and verified both branches through the public consumer.
disposition: Blocking finding addressed in the candidate and ready for independent re-review.
source_baseline: 56a6354c593c386d2746998514b378f050f416e1
candidate_revision: d3d098372b8febaca25959755fe5b4d1f5b2d45e
tested_revision: d3d098372b8febaca25959755fe5b4d1f5b2d45e
review_evidence_revision: 2b55ca72a9ffcf3e51703b442e8d4cdfafff6886
reference_tested_revision: 2a190597cd2e3c4b2f766e44620c10fda3c26659
artifacts:
  - reports/adoption-campaign/M1/MD-003C-fix-1.md
  - Support/MD-003C/FixtureContractCheck/FixtureExamples.cs
  - Support/MD-003C/FixtureContractCheck/Program.cs
verification:
  - The new assertions detected the premature block-C receipt with the previous authored fixture.
  - The focused consumer build and run passed at the candidate revision with the pinned Raqia source and SDK.
  - Reused the matching reference evidence for the unchanged solution and POC.
review: not-run
discoveries:
  - A host step publishes terminal feedback only for admitted sample replies. An identical retry reads the stored result.
  - The review's nonblocking nested-array comparison finding remains open.
blockers: []

## Correction and observations

The blocking finding is recorded at
`2b55ca72a9ffcf3e51703b442e8d4cdfafff6886:reports/adoption-campaign/M1/MD-003C-review.md`.
The old fixture returned canned terminal receipts before admission and made the
host step a no-op. The corrected fixture keeps admitted sample receipts per
bound actor and creates fresh actor state for each host. Submit queues the
authored request, `Step(1)` publishes its scripted terminal receipt, and
an identical retry returns the stored result. Both histories use Seat2's
decision token `D`. Block C illustrates a domain rejection after admission.

| Reply | Poll before submit | Fresh submit | Poll before step | Poll after step | Identical retry and subsequent poll |
| --- | --- | --- | --- | --- | --- |
| Forged `block-C` | null | Queued | Queued | Rejected(IllegalChoice) | Rejected(IllegalChoice) |
| Legal `block-A` | null | Queued | Queued | Committed | Committed |

Each receipt carries its original local key. The other seat saw null while
each command was queued and after the terminal result and retry. Unknown keys
also returned null. The retain and initial defense assertions passed. The
consumer verifies authored boundary observations through the existing actor
and host interfaces. Live adapter verification belongs to MD-003 and MD-006.

## Verification

Both runs used the following commands from the worktree root with .NET
`10.0.401` and Raqia `82abe6517d02cb416cb4c0ff08cddeaf2dace26a`, matching
the Git link. The build includes App and Engine.

```sh
dotnet build Support/MD-003C/FixtureContractCheck/FixtureContractCheck.csproj -m:1
dotnet run --project Support/MD-003C/FixtureContractCheck/FixtureContractCheck.csproj --no-build
```

| Run | UTC interval on 2026-12-01 | Disposition |
| --- | --- | --- |
| Reproduction on the source baseline with only the new `Program.cs` applied | 18:34:11–18:34:21 | Build exit 0. Run exit 134 at `block-C: poll before submit must be unavailable.` The Git blob for the old `FixtureExamples.cs` was `d752f48b149bde05e02e437802b0bf2bd016007d`. |
| Clean corrected candidate | 18:35:15–18:35:25 | Build and run both exit 0. The consumer printed both histories and `Fixture contract examples passed.` |

The two runs used the same assertion blob `2d728c20909ef7e2073a2f84cbdd00345a75c148`.
Both builds reported the existing CS8603 warning at
`MythicDuel.Engine/Bots/RandomLegalBot.cs:11`. The source import search for
Raqia or Godot in the consumer returned exit 1 for zero matches.
`git diff HEAD^ HEAD --check` passed at the candidate, and the candidate
changes only the two consumer C# files. That scope allows reuse of the
reference build, 84 passing tests, single simulation and 100-game batch from
the original handoff. Those reference checks ran at `reference_tested_revision`.
[Original MD-003C handoff](MD-003C.md)

Full logs are in `/tmp/md-003c-fix-1.ltapcNaS/`.

| Log | SHA-256 |
| --- | --- |
| `red-build.log` | `dea4dba039d28a764797d29594342fe4ec7640ea84d18a4ffb2273eef3f449a3` |
| `red-run.log` | `87b7367e52bc9fe6fbb4681911b41cccc2aa3535ba985a3d17f5ffc2e5f5eeb2` |
| `green-build.log` | `8281b8072461184ee6c290d48c25d5cba8a0f52562868df539fbe2151356d2d2` |
| `green-run.log` | `0f826dbd9029dbd5a1da6d0bd0051787679a1daf935fc8772dede5bd19702b43` |

The pinned validation command
`bun .agents/skills/ruach-handoff/scripts/validate.ts reports/adoption-campaign/M1/MD-003C-fix-1.md --repo .`
returned exit 0 with `ok: true` and resolved the recorded revisions.
