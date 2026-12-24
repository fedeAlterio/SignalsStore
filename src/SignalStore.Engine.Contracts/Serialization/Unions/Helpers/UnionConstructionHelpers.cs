using System.Collections.Frozen;
using System.Linq.Expressions;
using System.Reflection;
using System.Runtime.CompilerServices;

namespace SignalStore.Engine.Contracts.Serialization.Unions.Helpers;

public static class UnionConstructionHelpers
{
    public static TUnion ToUnion<TUnion>(this object? unionCase) where TUnion : struct, IUnion =>
        unionCase is null ? default : UnionConstructorsByCaseType<TUnion>.ConstructorFor(unionCase.GetType())(unionCase);

    static class UnionConstructorsByCaseType<TUnion> where TUnion : struct, IUnion
    {
        static readonly FrozenDictionary<Type, Func<object, TUnion>> ConstructorsByCaseType = typeof(TUnion)
            .CaseConstructors
            .ToFrozenDictionary(constructor => constructor.GetParameters()[0].ParameterType, CompileConstructorTakingAnObject);

        public static Func<object, TUnion> ConstructorFor(Type caseType) =>
            ConstructorsByCaseType.TryGetValue(caseType, out var constructor)
                ? constructor
                : ConstructorOfABaseCaseOf(caseType);

        static Func<object, TUnion> ConstructorOfABaseCaseOf(Type caseType) =>
            ConstructorsByCaseType.FirstOrDefault(entry => entry.Key.IsAssignableFrom(caseType)).Value
                ?? throw new InvalidOperationException($"{typeof(TUnion).Name} has no case that accepts a {caseType.Name}.");

        static Func<object, TUnion> CompileConstructorTakingAnObject(ConstructorInfo constructor)
        {
            var unionCase = Expression.Parameter(typeof(object));
            var construction = Expression.New(constructor, Expression.Convert(unionCase, constructor.GetParameters()[0].ParameterType));
            return Expression.Lambda<Func<object, TUnion>>(construction, unionCase).Compile();
        }
    }
}
