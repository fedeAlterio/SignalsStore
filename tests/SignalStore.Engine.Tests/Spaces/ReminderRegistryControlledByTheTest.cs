using Orleans.Runtime;
using Orleans.Timers;

namespace SignalStore.Engine.Tests.Spaces;

public sealed class ReminderRegistryControlledByTheTest(IReminderRegistry registryBehindIt) : IReminderRegistry
{
    TaskCompletionSource? _heldRemovals;
    bool _registrationsFail;

    public void FailTheRegistrationsWhile(bool registrationsFail) => _registrationsFail = registrationsFail;

    public void HoldTheRemovals() => _heldRemovals = new TaskCompletionSource();

    public void ReleaseTheRemovals() => _heldRemovals!.SetResult();

    public Task<IGrainReminder> RegisterOrUpdateReminder(GrainId callingGrainId, string reminderName, TimeSpan dueTime, TimeSpan period) =>
        _registrationsFail
            ? Task.FromException<IGrainReminder>(new InvalidOperationException("The registrations fail in this test."))
            : registryBehindIt.RegisterOrUpdateReminder(callingGrainId, reminderName, dueTime, period);

    public async Task UnregisterReminder(GrainId callingGrainId, IGrainReminder reminder)
    {
        await registryBehindIt.UnregisterReminder(callingGrainId, reminder);
        await (_heldRemovals?.Task ?? Task.CompletedTask);
    }

    public Task<IGrainReminder?> GetReminder(GrainId callingGrainId, string reminderName) => registryBehindIt.GetReminder(callingGrainId, reminderName);

    public Task<List<IGrainReminder>> GetReminders(GrainId callingGrainId) => registryBehindIt.GetReminders(callingGrainId);
}
