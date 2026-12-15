using System;
using System.Linq;

namespace AuroraRgb.Utils;

public static class TypeUtils
{
    //Solution from http://stackoverflow.com/questions/1749966/c-sharp-how-to-determine-whether-a-type-is-a-number
    public static bool IsNumericType(this object o)
    {
        return IsNumericType(o.GetType());
    }

    public static bool IsNumericType(Type type)
    {
        switch (Type.GetTypeCode(type))
        {
            case TypeCode.Byte:
            case TypeCode.SByte:
            case TypeCode.UInt16:
            case TypeCode.UInt32:
            case TypeCode.UInt64:
            case TypeCode.Int16:
            case TypeCode.Int32:
            case TypeCode.Int64:
            case TypeCode.Decimal:
            case TypeCode.Double:
            case TypeCode.Single:
                return true;
            default:
                return false;
        }
    }

    /// <summary>Gets the generic argument types of the given interface for the given type.</summary>
    /// <param name="type">The type to check interfaces on.</param>
    /// <param name="interfaceType">The type of interface whose generic parameters to fetch.</param>
    /// <returns>An array containing all the types of generic parameters defined for this type on the given interface, or null if interface not found.</returns>
    public static Type[]? GetGenericInterfaceTypes(this Type type, Type interfaceType) =>
        type.GetInterfaces()
            .Where(i => i.IsGenericType)
            .SingleOrDefault(i => i.GetGenericTypeDefinition() == interfaceType)?
            .GetGenericArguments();

    /// <summary>Gets the generic argument types of the given parent type for this type.
    /// Searches the parent heirarchy until <paramref name="parentType"/> is found.</summary>
    /// <param name="type">The type to check parent types for.</param>
    /// <param name="parentType">Searches the parent types of <paramref name="type"/> until this generic type is found, returning this type's type parameters.</param>
    /// <returns></returns>
    public static Type[]? GetGenericParentTypes(this Type type, Type parentType) {
        var curType = type;
        while (curType != null) {
            if (curType.IsGenericType && curType.GetGenericTypeDefinition() == parentType)
                return curType.GetGenericArguments();
            curType = curType.BaseType;
        }
        return null;
    }
}