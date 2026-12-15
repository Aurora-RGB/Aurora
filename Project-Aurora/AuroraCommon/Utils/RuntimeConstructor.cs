using System.Reflection;

namespace Common.Utils;

/// <summary>Looks up constructors for types supplied at runtime by extensions or serialized data.</summary>
public static class RuntimeConstructor
{
    private static ConstructorInfo GetParameterless(Type type) =>
        type.GetConstructor(Type.EmptyTypes) ?? throw new MissingMethodException(type.FullName, ".ctor()");

    public static T Create<T>(Type type) where T : class =>
        (T)GetParameterless(type).Invoke(null);
}
