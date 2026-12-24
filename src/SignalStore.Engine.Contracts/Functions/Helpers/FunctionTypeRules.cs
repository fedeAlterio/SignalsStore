using SignalStore.Contracts.Validation;
using SignalStore.Contracts.Values;

namespace SignalStore.Engine.Contracts.Functions.Helpers;

public static class FunctionTypeRules
{
    extension(VariableValueType type)
    {
        public void RejectATypeAFunctionCannotTakeOrReturn()
        {
            type.RejectTheRunsOfAnEffect();
            if (type.Value is CronJobFiringsType)
            {
                throw new SignalStoreValidationException("A function cannot take or return the firings of a cron job.");
            }
        }

        public void RejectTheRunsOfAnEffect()
        {
            if (type.Value is EffectRunsType)
            {
                throw new SignalStoreValidationException("A function cannot take or return the runs of an effect.");
            }
        }
    }
}
