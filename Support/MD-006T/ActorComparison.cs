using System.Text.Json;
using System.Text.Json.Serialization;
using System.Text.Json.Serialization.Metadata;
using MythicDuel.Engine.FixtureContracts;
using MythicDuel.Engine.Ids;

namespace MythicDuel.Support.MD006T;

public sealed class ObservationMismatch(string message) : Exception(message);

public static class ActorComparison
{
    private static readonly JsonSerializerOptions Options = new()
    {
        TypeInfoResolver = new DefaultJsonTypeInfoResolver { Modifiers = { ConfigureContract } }
    };

    // These captures include every permitted value and preserve concrete choice/receipt kinds.
    public static JsonElement Capture(FixtureView view) => JsonSerializer.SerializeToElement(view, Options);

    public static JsonElement CaptureReceipt(FixtureCommandFeedback? receipt) =>
        JsonSerializer.SerializeToElement(receipt, Options);

    public static void EqualView(string label, FixtureView expected, FixtureView actual) =>
        EqualCapture(label, Capture(expected), Capture(actual));

    public static void EqualReceipt(
        string label,
        FixtureCommandFeedback? expected,
        FixtureCommandFeedback? actual) =>
        EqualCapture(label, CaptureReceipt(expected), CaptureReceipt(actual));

    public static void EqualCapture(string label, JsonElement expected, JsonElement actual) =>
        Compare(label, "$", expected, actual);

    public static void RequireCandidates(
        string label,
        IEnumerable<(FixtureAction Action, FixtureCost Cost)> expected,
        IReadOnlyCollection<FixtureCandidate> actual)
    {
        var wanted = expected.ToHashSet();
        var offered = actual.Select(candidate => (candidate.Action, candidate.Cost)).ToHashSet();
        Require(actual.Count == actual.Select(candidate => candidate.Action).Distinct().Count(),
            label, "duplicate candidates");
        Require(wanted.SetEquals(offered), label, "candidate membership or cost differs");
    }

    public static void RequireCandidateOrder(string label, FixtureDecision? decision)
    {
        if (decision is null)
            return;

        var ordered = decision.Candidates
            .Select(candidate => OrderKey(candidate.Action))
            .OrderBy(key => key.Kind)
            .ThenBy(key => key.Source, StringComparer.Ordinal)
            .ThenBy(key => key.TargetKind)
            .ThenBy(key => key.Target, StringComparer.Ordinal);
        Require(
            ordered.SequenceEqual(decision.Candidates.Select(candidate => OrderKey(candidate.Action))),
            label,
            "candidate order differs");
    }

    internal static void RequireRights(string label, FixtureView view, FixtureSeat viewer)
    {
        Require(view.Viewer == viewer, label, "wrong viewer");
        Require(view.Seats.Length == 2 && view.Seats.Select(seat => seat.Seat).ToHashSet()
            .SetEquals([FixtureSeat.Seat1, FixtureSeat.Seat2]), label, "expected both public seats");
        Require(
            view.Hand.Length == Seat(view, viewer).HandCount,
            label,
            "private hand disagrees with public count");
        Require(
            (view.Decision is not null) == (view.RequiredActor == viewer),
            label,
            "decision must belong to the required actor only");
        if (view.Decision is { } decision)
            Require(!string.IsNullOrEmpty(decision.Token.Value), label, "missing decision token");
        RequireCandidateOrder(label, view.Decision);
    }

    internal static FixtureSeatView Seat(FixtureView view, FixtureSeat seat) =>
        view.Seats.Single(state => state.Seat == seat);

    internal static void SharedView(string label, FixtureView first, FixtureView second)
    {
        EqualView(label, first, second with
        {
            Viewer = first.Viewer,
            Revision = first.Revision,
            Hand = first.Hand,
            Decision = first.Decision,
            OwnFeedback = first.OwnFeedback
        });
    }

    internal static void RequireAbsent(string label, FixtureView view, string secret)
    {
        Require(!string.IsNullOrEmpty(secret), label, "missing controlled identity");
        Require(!ContainsText(Capture(view), secret), label, "private identity or command key is visible");
    }

    internal static void Require(bool condition, string label, string message)
    {
        if (!condition)
            throw new ObservationMismatch($"{label}: {message}");
    }

    private static (int Kind, string? Source, int TargetKind, string? Target) OrderKey(
        FixtureAction action) => action switch
    {
        FixtureAction.Play play => (0, play.Card.Value, 0, null),
        FixtureAction.DeclareAttack { Attacker: var attacker, Target: FixtureAttackTarget.Being target } =>
            (0, attacker.Value, 0, target.Id.Value),
        FixtureAction.DeclareAttack { Attacker: var attacker, Target: FixtureAttackTarget.Shrine target } =>
            (0, attacker.Value, 1, target.Id.Value),
        FixtureAction.Block block => (0, block.Blocker.Value, 0, null),
        FixtureAction.RetainOne retain => (0, retain.Card.Value, 0, null),
        FixtureAction.Advance or FixtureAction.PassBlock or FixtureAction.RetainNone => (1, null, 0, null),
        _ => throw new ObservationMismatch("Unknown fixture action.")
    };

    private static void Compare(string label, string path, JsonElement expected, JsonElement actual)
    {
        Require(expected.ValueKind == actual.ValueKind, label, $"{path} value kind differs");
        switch (expected.ValueKind)
        {
            case JsonValueKind.Object:
                var fields = expected.EnumerateObject().ToArray();
                var observedNames = actual.EnumerateObject().Select(field => field.Name).ToArray();
                Require(
                    fields.Select(field => field.Name).Order(StringComparer.Ordinal)
                        .SequenceEqual(observedNames.Order(StringComparer.Ordinal)),
                    label,
                    $"{path} field set differs");
                foreach (var field in fields)
                    Compare(label, $"{path}.{field.Name}", field.Value, actual.GetProperty(field.Name));
                break;

            case JsonValueKind.Array:
                var values = expected.EnumerateArray().ToArray();
                var observed = actual.EnumerateArray().ToList();
                Require(values.Length == observed.Count, label, $"{path} count differs");
                if (path == "$.Decision.Candidates")
                {
                    foreach (var value in values)
                    {
                        var index = observed.FindIndex(candidate => JsonElement.DeepEquals(value, candidate));
                        Require(index >= 0, label, $"{path} candidate differs");
                        observed.RemoveAt(index);
                    }
                    break;
                }

                for (var i = 0; i < values.Length; i++)
                    Compare(label, $"{path}[{i}]", values[i], observed[i]);
                break;

            default:
                Require(JsonElement.DeepEquals(expected, actual), label, $"{path} value differs");
                break;
        }
    }

    private static bool ContainsText(JsonElement value, string secret) => value.ValueKind switch
    {
        JsonValueKind.String => value.GetString()!.Contains(secret, StringComparison.Ordinal),
        JsonValueKind.Array => value.EnumerateArray().Any(item => ContainsText(item, secret)),
        JsonValueKind.Object => value.EnumerateObject().Any(field => ContainsText(field.Value, secret)),
        _ => false
    };

    private static void ConfigureContract(JsonTypeInfo type)
    {
        if (type.Kind != JsonTypeInfoKind.Object)
            return;

        var fields = type.Type switch
        {
            var t when t == typeof(FixtureView) =>
                "Viewer Revision Turn ActiveSeat Window RequiredActor Seats Hand PendingAttack Decision Result PublicFeedback OwnFeedback",
            var t when t == typeof(FixtureSeatView) => "Seat Deck HandCount DeckCount Resources Battlefield Shrines Discard",
            var t when t == typeof(FixtureDeckView) => "Faction Deck Composition",
            var t when t == typeof(FixtureDeckEntry) => "Definition Count",
            var t when t == typeof(FixtureResources) =>
                "Offerings MaximumOfferings Memory Presence MaximumPresence StandardAssaultsRemaining",
            var t when t == typeof(FixtureCardView) => "Id Definition Name Attack Vitality OfferingCost",
            var t when t == typeof(FixtureBeingView) => "Card Damage IsReady",
            var t when t == typeof(FixtureShrineView) => "Id Name Vitality Damage RemainingVitality IsBroken",
            var t when t == typeof(FixturePendingAttack) => "Attacker Shrine",
            var t when t == typeof(FixtureDecision) => "Token Candidates",
            var t when t == typeof(FixtureWin) => "Winner Loser",
            var t when t == typeof(FixtureCandidate) => "Action Cost Explanation",
            var t when t == typeof(FixtureCost) => "Offerings Memory StandardAssaults",
            var t when t == typeof(FixtureCommandFeedback.Rejected) => "Key Reason",
            var t when t == typeof(FixtureCommandFeedback) || t == typeof(FixtureCommandFeedback.Queued) ||
                       t == typeof(FixtureCommandFeedback.Committed) => "Key",
            var t when t == typeof(FixtureAction.Play) || t == typeof(FixtureAction.RetainOne) => "Card",
            var t when t == typeof(FixtureAction.DeclareAttack) => "Attacker Target",
            var t when t == typeof(FixtureAction.Block) => "Blocker",
            var t when t == typeof(FixtureAttackTarget.Being) || t == typeof(FixtureAttackTarget.Shrine) => "Id",
            var t when t == typeof(FixtureInstanceId) || t == typeof(FixtureShrineId) ||
                       t == typeof(FixtureDecisionToken) || t == typeof(FixtureCommandKey) ||
                       t == typeof(FixtureViewRevision) || t == typeof(CardDefinitionId) ||
                       t == typeof(FactionId) || t == typeof(DeckId) => "Value",
            var t when t == typeof(FixtureAction) || t == typeof(FixtureAttackTarget) ||
                       t == typeof(FixtureAction.Advance) || t == typeof(FixtureAction.PassBlock) ||
                       t == typeof(FixtureAction.RetainNone) => "",
            _ => throw new ObservationMismatch($"Unrecognized actor capture type {type.Type.Name}.")
        };
        Require(
            type.Properties.Select(property => property.Name).ToHashSet(StringComparer.Ordinal)
                .SetEquals(fields.Split(' ', StringSplitOptions.RemoveEmptyEntries)),
            type.Type.Name,
            "actor capture field set differs");

        if (type.Type == typeof(FixtureAction))
            SetKinds(type, typeof(FixtureAction.Play), typeof(FixtureAction.Advance),
                typeof(FixtureAction.DeclareAttack), typeof(FixtureAction.Block),
                typeof(FixtureAction.PassBlock), typeof(FixtureAction.RetainOne), typeof(FixtureAction.RetainNone));
        if (type.Type == typeof(FixtureAttackTarget))
            SetKinds(type, typeof(FixtureAttackTarget.Being), typeof(FixtureAttackTarget.Shrine));
        if (type.Type == typeof(FixtureCommandFeedback))
            SetKinds(type, typeof(FixtureCommandFeedback.Queued), typeof(FixtureCommandFeedback.Committed),
                typeof(FixtureCommandFeedback.Rejected));
    }

    private static void SetKinds(JsonTypeInfo type, params Type[] variants)
    {
        var options = new JsonPolymorphismOptions();
        foreach (var variant in variants)
            options.DerivedTypes.Add(new JsonDerivedType(variant, variant.Name));
        type.PolymorphismOptions = options;
    }
}
