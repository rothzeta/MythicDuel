# MD-001R reference inventory

The historical Reference POC and V2 revision is
`69407109647d415650f42c0be775a77dbea389e4`. The assignment worktree started at
`ac83a8f82fca10100f3d35de5461b8c5f5c05d64`. These revisions have identical
`MythicDuel*` source, tests and solution, `RULES_V0.md`, `CARDS_V0.md` and
`config/RUN_COMMANDS.md` according to `git diff --exit-code` over those paths.
The [baseline](../../../../docs/plans/raqia-adoption/baseline.md) also identifies
V2 combat branch `37695bbaf2908017f1d0d249b2c13be95b27cca9`. It resolves locally.
MD-001 owns its assessment.

- [Test dispositions](tests.md)
- [Disputed positions and observations](positions.md)
- [Reference checks and commands](verification.md)

## Catalog

The [direct API export](catalog.json) contains all 30 card definitions (13 Red,
17 Iron, including one token), six Shrines (three per Faction), and nine
Ancestors (three Red, six Iron). It includes the actual `Level` field and
preserves each main-deck multiplicity, Shrine package and Ancestor package.
Definition ownership describes content. The actual owner of a game instance
comes from the Seat that receives it.
[Definitions](../../../../MythicDuel.Core/Cards/CardCatalog.cs#L7) ·
[Deck construction](../../../../MythicDuel.Core/Cards/DeckCatalog.cs#L7) ·
[Seat construction](../../../../MythicDuel.Core/Game/GameFactory.cs#L30)

| Main deck | Supported case-insensitive input labels | Size | Distinct cards | Package |
| --- | --- | ---: | ---: | --- |
| Red Hunter Evolution (Red Baobab in the card sheet) | `red-hunter-evolution`, `red` | 28 | 13 | Red Shrines and Red Lineage |
| Iron Snarecraft Control | `iron-snarecraft-control`, `iron`, `iron-hyena-aggro` | 30 | 13 | Iron Shrines and Snarecraft Lineage |
| Iron Pack Pressure | `iron-hyena-pack-pressure` | 30 | 11 | Same Iron Shrines, Pack Pressure Lineage |

The export probe matched the ordered deck, Faction and ordered Lineage for each
alias and its uppercase variant against its canonical label. An unknown label
also returned the Red composition and Faction through the legacy default.
Treat the six labels above as the supported inputs. The factory retains the
supplied label in `Name` and `DeckName`, which can make identical compositions
appear under different labels in reports.
[Alias and default resolution](../../../../MythicDuel.Core/Cards/DeckCatalog.cs#L7) ·
[Supplied labels](../../../../MythicDuel.Core/Game/GameFactory.cs#L30)

- The Red sheet's 30-card heading conflicts with the runtime list of 28.
  [Card sheet](../../../../docs/CARDS_V0.md#L48) ·
  [Runtime list](../../../../MythicDuel.Core/Cards/DeckCatalog.cs#L51)
- The sole card definition outside all three main decks is `iron.hyena.token`.
  Hyena Pack Call and Pack Ambush generate it. Pack Pressure also has three
  multiplicities above the corresponding definition's `MaxCopies=2`
  (Pack Harrier ×4, Blood-Scent Hyena ×4, Hyena Pack Call ×3). MD-009C and MD-009
  need an explicit rule for deck validation before encoding that limit. The
  maintainer owns any choice to change the authored lists or copy limits.
  [Definitions](../../../../MythicDuel.Core/Cards/CardCatalog.cs#L34) ·
  [Pack Pressure list](../../../../MythicDuel.Core/Cards/DeckCatalog.cs#L69) ·
  [Token generation](../../../../MythicDuel.Core/Game/GameEngine.cs#L1104)
- The regenerated CLI catalog had the same definition counts and four deck
  labels (`red`, `red-hunter-evolution`, `iron`, `iron-hyena-aggro`).
  The writer enumerates these labels explicitly for decks and packages. It also
  omits the typed `Level` field. The direct export fills those gaps.
  [CLI writer](../../../../MythicDuel.Sim/Reporting/CatalogWriter.cs#L12)
- The baseline V2 catalog uses two placeholder IDs, `red.hunter` and
  `iron.hyena`, and returns the same two entries for any requested name.
  [V2 definitions](../../../../MythicDuel.Engine/Catalog/CardCatalog.cs#L10) ·
  [V2 deck stub](../../../../MythicDuel.Engine/Catalog/DeckCatalog.cs#L7)

### Reproduce the catalog

Run from the Reference POC source with .NET SDK 10.0.401. Use a scratch output
directory so legacy reports stay intact.

```bash
scratch=$(mktemp -d)
dotnet build MythicDuel.slnx -m:1
dotnet run --project MythicDuel.Sim --no-build -- --mode catalog --out "$scratch/cli" --catalog-file catalog.json
mkdir -p "$scratch/catalog"
cat > "$scratch/catalog/catalog.csproj" <<EOF_PROJECT
<Project Sdk="Microsoft.NET.Sdk">
  <PropertyGroup>
    <OutputType>Exe</OutputType>
    <TargetFramework>net10.0</TargetFramework>
    <ImplicitUsings>enable</ImplicitUsings>
  </PropertyGroup>
  <ItemGroup>
    <ProjectReference Include="$PWD/MythicDuel.Core/MythicDuel.Core.csproj" />
  </ItemGroup>
</Project>
EOF_PROJECT
```

Use the following as `"$scratch/catalog/Program.cs"`, then run
`dotnet run --project "$scratch/catalog" > "$scratch/catalog.json"`.
The direct export used these public API calls and options.

```csharp
using System.Text.Json;
using System.Text.Json.Serialization;
using MythicDuel.Core.Cards;

var aliases = new Dictionary<string, string>(StringComparer.Ordinal)
{
    ["red-hunter-evolution"] = "red-hunter-evolution",
    ["red"] = "red-hunter-evolution",
    ["iron-snarecraft-control"] = "iron-snarecraft-control",
    ["iron"] = "iron-snarecraft-control",
    ["iron-hyena-aggro"] = "iron-snarecraft-control",
    ["iron-hyena-pack-pressure"] = "iron-hyena-pack-pressure",
};
var options = new JsonSerializerOptions
{
    WriteIndented = true,
    Converters = { new JsonStringEnumConverter() },
};
Console.WriteLine(JsonSerializer.Serialize(new
{
    Cards = CardCatalog.CreateCardDefinitions().Values.OrderBy(card => card.Id, StringComparer.Ordinal),
    Shrines = CardCatalog.CreateShrines().Values.OrderBy(shrine => shrine.Id, StringComparer.Ordinal),
    Ancestors = CardCatalog.CreateAncestors().Values.OrderBy(ancestor => ancestor.Id, StringComparer.Ordinal),
    Aliases = aliases,
    Decks = aliases.Values.Distinct(StringComparer.Ordinal).Select(name => new
    {
        Name = name,
        Faction = DeckCatalog.GetFactionForDeck(name),
        CardCount = DeckCatalog.CreateDeck(name).Count,
        Cards = DeckCatalog.CreateDeck(name).GroupBy(id => id, StringComparer.Ordinal)
            .Select(group => new { CardId = group.Key, Copies = group.Count() }),
        Shrines = DeckCatalog.CreateShrines(DeckCatalog.GetFactionForDeck(name)),
        Ancestors = DeckCatalog.CreateAncestors(name),
    }),
}, options));
```
