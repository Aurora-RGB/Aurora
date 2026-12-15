using System;
using System.Collections.Generic;
using System.Linq;
using AuroraRgb.Utils;

namespace AuroraRgb.Settings.Overrides.Logic;

/// <summary>Provides lookup and construction for logic operands marked with <see cref="EvaluatableAttribute"/>.</summary>
public static partial class EvaluatableRegistry
{
    /// <summary>Fetches logic operands with the specified result type.</summary>
    /// <typeparam name="T">The type to fetch (e.g. IEvaluatable&lt;bool>&gt;).</typeparam>
    public static IEnumerable<EvaluatableTypeContainer> Get<T>() where T : IEvaluatable => Get(typeof(T));

    /// <summary>Fetches a specific subset of logic operand types (e.g. all booleans).</summary>
    /// <param name="t">The type to fetch (e.g. IEvaluatable&lt;bool&gt;).</param>
    public static IEnumerable<EvaluatableTypeContainer> Get(Type t)
    {
        // Ensure all numbers (double, float, int, etc) become double
        if (TypeUtils.IsNumericType(t)) t = typeof(double);

        return AllOverrideLogics.Where(entry => entry.ResultType == t);
    }

    /// <summary>Fetches all registered logic operands.</summary>
    public static IEnumerable<EvaluatableTypeContainer> Get() => AllOverrideLogics;

    public class EvaluatableTypeContainer(Type evaluatable, Type resultType, EvaluatableAttribute metadata,
        Func<IEvaluatable> create)
    {
        public IEvaluatable Create() => create();

        /// <summary>The <see cref="Type"/> that represents the evaluatable.</summary>
        public Type Evaluatable { get; } = evaluatable;

        /// <summary>The <see cref="EvaluatableAttribute"/> that contains the metadata about this evaluatable.</summary>
        public EvaluatableAttribute Metadata { get; } = metadata;

        /// <summary>The <see cref="Type"/> that represents the type of value that is returned when this evaluatable is evaluated.</summary>
        public Type ResultType { get; } = resultType;
    }
}
