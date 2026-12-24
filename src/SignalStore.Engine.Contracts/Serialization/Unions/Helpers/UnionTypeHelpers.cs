using System.Reflection;
using System.Runtime.CompilerServices;

namespace SignalStore.Engine.Contracts.Serialization.Unions.Helpers;

public static class UnionTypeHelpers
{
    extension(Type type)
    {
        public bool IsUnionType => type.IsValueType && typeof(IUnion).IsAssignableFrom(type);

        public bool IsGenericTypeClosedOverAUnion => type.IsConstructedGenericType && type.GetGenericArguments().Any(argument => argument.IsUnionType);

        public IEnumerable<Type> CaseTypes => type.CaseConstructors.Select(constructor => constructor.GetParameters()[0].ParameterType);

        public IEnumerable<ConstructorInfo> CaseConstructors => type.GetConstructors().Where(constructor => constructor.GetParameters().Length == 1);
    }

    public static void RejectCasesThatLoseTheirTypeWhenSerializedAsObject(this Type unionType)
    {
        var caseTypesSerializedAsTheirUnderlyingValue = unionType.CaseTypes.Where(caseType => caseType.IsEnum || caseType.IsPrimitive).ToList();
        if (caseTypesSerializedAsTheirUnderlyingValue.Count > 0)
        {
            throw new InvalidOperationException($"{unionType.Name} cannot be serialized: its cases {string.Join(", ", caseTypesSerializedAsTheirUnderlyingValue.Select(caseType => caseType.Name))} are enums or primitives, which lose their type. Wrap each in a record.");
        }
    }
}
