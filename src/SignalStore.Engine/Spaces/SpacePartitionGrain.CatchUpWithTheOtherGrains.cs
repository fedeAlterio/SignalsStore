using Microsoft.Extensions.Logging;

namespace SignalStore.Engine.Spaces;

public abstract partial class SpacePartitionGrain
{
    async ValueTask FinishTheWorkLeftByTheActivation()
    {
        await SaveWhatThePreviousActivationCouldNotSave();
        await _variableIndex.WriteTheChangesLeftByAnEarlierFailure();
        await DeleteTheFunctionCatalogsTheSpaceNoLongerUsesIfThisIsTheRoot();
        await CatchUpWithTheOtherGrainsOfTheSpace();
    }

    async ValueTask CatchUpWithTheOtherGrainsOfTheSpace()
    {
        try
        {
            await AdoptTheLatestFunctionsOfTheSpace();
            await CompleteOrCancelTheMovesInProgress();
            await TellTheChildPartitionsBehindTheFunctions();
            await TellTheChildPartitionsBehindTheValuesPersistence();
        }
        catch (Exception failure)
        {
            _logger.LogWarning(failure, "The grain of space {SpaceId} did not catch up with the other grains of the space: it tries again at its next activation.", SpaceId);
        }
    }
}
