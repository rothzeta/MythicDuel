using MythicDuel.Engine.Session;
using Raqia.Runtime.Contracts;
using Raqia.Runtime.Contracts.Operations;

namespace MythicDuel.Engine.FixtureTurns;

// A batch may resolve several rejections, but it can consume only the published decision.
public sealed class PublishedDecisionHandler(ICommandHandler handler, Func<WorldRevision> boundary) : ICommandHandler
{
    public ActionId Action => handler.Action;

    public PreparationResult Prepare(CommandContext command, IOperationDraft draft) =>
        draft.BaseRevision == boundary()
            ? handler.Prepare(command, draft)
            : PreparationResult.Rejected(new(FixturePlay.StaleDecision, "The published decision was already consumed."));
}
