using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Text;

namespace AuroraSourceGenerator;

internal class PropertySetter(string accessPath, ITypeSymbol valueType, INamedTypeSymbol baseType, bool propertyIsOverride, bool hasSetter)
{
    public string AccessPath { get; } = accessPath;
    public ITypeSymbol ValueType { get; } = valueType;
    public INamedTypeSymbol BaseType { get; } = baseType;
    public bool IsOverride { get; } = propertyIsOverride;
    public bool HasSetter { get; } = hasSetter;
}

[Generator(LanguageNames.CSharp)]
public class OverrideSetterSourceGenerator : IIncrementalGenerator
{
    private const string LayerPropertyAttributeName = "AuroraRgb.Settings.Layers.LayerPropertyAttribute";

    private static readonly SymbolDisplayFormat LayerPropertyTypeFormat = SymbolDisplayFormat.FullyQualifiedFormat
        .AddMiscellaneousOptions(SymbolDisplayMiscellaneousOptions.IncludeNullableReferenceTypeModifier);

    public void Initialize(IncrementalGeneratorInitializationContext context)
    {
        const string layerHandlerProperties = "AuroraRgb.Settings.Layers.LayerHandlerProperties";

        // Get all class declarations and their semantic models
        var classDeclarations =
            context.SyntaxProvider
                .CreateSyntaxProvider(
                    predicate: static (s, _) => s is ClassDeclarationSyntax,
                    transform: (ctx, _) =>
                    {
                        var syntax = (ClassDeclarationSyntax)ctx.Node;
                        var symbol = ctx.SemanticModel.GetDeclaredSymbol(syntax) as INamedTypeSymbol;
                        return (Syntax: syntax, Symbol: symbol);
                    });

        // Get the handlerPropertiesInterface
        var handlerInterface = context.CompilationProvider.Select((c, _) => c.GetTypeByMetadataName(layerHandlerProperties));
        context.RegisterSourceOutput(handlerInterface, (spc, type) =>
        {
            if (type?.DeclaringSyntaxReferences.Length > 0)
                GenerateLogicOverridePartial(spc, type, generateTypedLogic: false);
        });

        // Combine the class declarations with the interface
        var relevantClasses = classDeclarations
            .Where(tuple => tuple.Symbol != null)
            .Combine(handlerInterface.Select((i, _) => i!))
            .Where(tuple => IsSubtypeOf(tuple.Right)(tuple.Left.Symbol!))
            .Select((tuple, _) => tuple.Left.Symbol!);

        // Generate the individual class logic files
        context.RegisterSourceOutput(relevantClasses,
            (spc, type) =>
            {
                try
                {
                    GenerateLogic(spc, type);
                    GenerateLogicOverridePartial(spc, type);
                }
                catch (Exception e)
                {
                    AuroraSourceLinter.LintGenericSetterError(spc, e);
                }
            });

    }

    private static Func<INamedTypeSymbol, bool> IsSubtypeOf(INamedTypeSymbol upperClass)
    {
        return classSymbol =>
        {
            var currentType = classSymbol.BaseType;
            while (IsAuroraClass(currentType) && currentType != null)
            {
                if (SymbolEqualityComparer.Default.Equals(currentType.ConstructedFrom, upperClass))
                {
                    return true;
                }

                currentType = currentType.BaseType;
            }

            return false;
        };
    }

    private static void GenerateLogic(SourceProductionContext context, INamedTypeSymbol propertiesClassSymbol)
    {
        string[] ignore = ["LayerHandlerProperties"];

        if (ignore.Contains(propertiesClassSymbol.Name))
        {
            return;
        }

        var properties = GetClassProperties(propertiesClassSymbol)
            .Where(p => p.AccessPath != "Logic")
            .ToList();
        var logicClassName = AppendClassName(propertiesClassSymbol.Name, "Logic");

        var genericParams = "";
        if (propertiesClassSymbol.IsGenericType)
        {
            genericParams = "<" + string.Join(",", propertiesClassSymbol.TypeArguments.Select(t => t.ToString())) + ">";
        }

        var source = $$"""
                       // Auto-generated code
                       // {{DateTime.Now}}
                       // GenerateClassProperties
                       #nullable enable

                       using System;
                       using System.Collections.Generic;
                       using System.CodeDom.Compiler;

                       namespace {{propertiesClassSymbol.ContainingNamespace}}
                       {
                           public partial class {{logicClassName}}{{genericParams}} : {{AppendClassName(propertiesClassSymbol.BaseType.ToString(), "Logic")}}
                           {
                       {{string.Join("\n", properties.Where(p => !p.IsOverride).Select((Func<PropertySetter, string>)PropertyDefinitionSource))}}
                       
                               private static readonly Dictionary<string, Action<AuroraRgb.Settings.Layers.LayerHandlerPropertiesLogic, object?>> InnerSetters = new()
                               {
                       {{string.Join(",\n", properties.Where(p => p.HasSetter).Select((Func<PropertySetter, string>)SetMethodSource))}}
                               };
                               [GeneratedCode("AuroraRGB", "1.0.0")]
                               public override IReadOnlyDictionary<string, Action<AuroraRgb.Settings.Layers.LayerHandlerPropertiesLogic, object?>> SetterMap => InnerSetters;
                           }
                       }
                       """;

        var genericFileSuffix = string.Join(".", propertiesClassSymbol.TypeArguments.Select(t => t.ToString()));
        context.AddSource(logicClassName + genericFileSuffix + ".g.cs", SourceText.From(source, Encoding.UTF8));
    }

    private static void GenerateLogicOverridePartial(SourceProductionContext context, INamedTypeSymbol classSymbol, bool generateTypedLogic = true)
    {
        var logicClassName = AppendClassName(classSymbol.ToString(), "Logic");

        var genericParams = "";
        if (classSymbol.IsGenericType)
        {
            genericParams = "<" + string.Join(",", classSymbol.TypeArguments.Select(t => t.ToString())) + ">";
        }

        var genericConstraints = "";
        if (classSymbol.IsGenericType)
        {
            var constraints = classSymbol.TypeParameters
                .SelectMany(t => t.ConstraintTypes.Select(c => t.Name + " : " + c));
            genericConstraints = "where " + string.Join(",", constraints);
        }

        var properties = classSymbol.GetMembers().OfType<IPropertySymbol>()
            .Where(p => !p.IsStatic)
            .Select(property => (Property: property, Attribute: GetLayerPropertyAttribute(property)))
            .ToArray();
        var layerProperties = properties
            .Where(item => item.Attribute != null)
            .Select(item => GenerateLayerProperty(item.Property, item.Attribute!));
        var logicDependents = properties
            .Where(item => item.Attribute != null && !IsStoredProperty(item.Attribute) || item.Property.DeclaringSyntaxReferences
                .Select(reference => reference.GetSyntax())
                .OfType<PropertyDeclarationSyntax>()
                .Any(ReadsLogic))
            .Select(item => $"            OnPropertyChanged(nameof({item.Property.Name}));")
            .ToArray();
        var hasDependentHook = classSymbol.GetMembers("OnDependentLogicPropertiesChanged").Any();
        var dependentHook = hasDependentHook ? "            OnDependentLogicPropertiesChanged();" : "";
        var notifyLogicDependents = !generateTypedLogic || (logicDependents.Length == 0 && !hasDependentHook) ? "" : $$"""

                    protected override void OnLogicChanged()
                    {
                        base.OnLogicChanged();
            {{string.Join("\n", logicDependents)}}
            {{dependentHook}}
                    }
            {{(hasDependentHook ? "        partial void OnDependentLogicPropertiesChanged();" : "")}}
            """;

        var typedLogic = !generateTypedLogic ? "" : $$"""
                    [GameStateIgnore, JsonIgnore]
                    [GeneratedCode("AuroraRGB", "1.0.0")]
                    public new {{logicClassName}}? Logic
                    {
                        get => ({{logicClassName}}?)base.Logic;
                        set => base.Logic = value;
                    }

                    protected override global::AuroraRgb.Settings.Layers.LayerHandlerPropertiesLogic CreateLogic() =>
                        new {{logicClassName}}();
            """;

        var source = $$"""
                       // Auto-generated code
                       // GenerateLogicOverridePartial
                       // {{DateTime.Now}}
                       #nullable enable

                       using System;
                       using System.Collections.Generic;
                       using Newtonsoft.Json;
                       using AuroraRgb.Profiles;
                       using System.CodeDom.Compiler;

                       namespace {{classSymbol.ContainingNamespace}}
                       {
                           public partial class {{classSymbol.Name}}{{genericParams}}
                               {{genericConstraints}}
                           {
                       {{typedLogic}}
                       {{string.Join("\n", layerProperties)}}
                       {{notifyLogicDependents}}
                           }
                       }
                       """;

        var genericFileSuffix = string.Join(".", classSymbol.TypeArguments.Select(t => t.ToString()));
        context.AddSource(classSymbol.Name + genericFileSuffix + ".g.cs", SourceText.From(source, Encoding.UTF8));
    }

    private static AttributeData? GetLayerPropertyAttribute(IPropertySymbol property) =>
        property.GetAttributes().FirstOrDefault(attribute => attribute.AttributeClass?.ToDisplayString() == LayerPropertyAttributeName);

    private static object? GetLayerPropertyOption(AttributeData? attribute, string option) =>
        attribute?.NamedArguments.FirstOrDefault(argument => argument.Key == option).Value.Value;

    private static bool IsStoredProperty(AttributeData? attribute) => GetLayerPropertyOption(attribute, "Stored") is true;

    private static string GenerateLayerProperty(IPropertySymbol property, AttributeData attribute)
    {
        var name = property.Name;
        var type = property.Type;
        var typeName = type.ToDisplayString(LayerPropertyTypeFormat);
        var nullableType = type.OriginalDefinition.SpecialType == SpecialType.System_Nullable_T;
        var stored = IsStoredProperty(attribute);
        var storage = $"_{char.ToLowerInvariant(name[0])}{name.Substring(1)}";
        var backingField = property.ContainingType.GetMembers(storage).OfType<IFieldSymbol>().FirstOrDefault();
        var hasValueStorage = backingField?.Type is { IsValueType: true } fieldType &&
            fieldType.OriginalDefinition.SpecialType != SpecialType.System_Nullable_T;
        var field = "";
        if (backingField == null)
        {
            if (stored)
                storage = "field";
            else
            {
                var storageType = nullableType || typeName.EndsWith("?", StringComparison.Ordinal) ? typeName : $"{typeName}?";
                field = $"        private {storageType} {storage};\n";
            }
        }

        var fallback = attribute.ConstructorArguments[0];
        var defaultValue = fallback.IsNull ? "default!" : FormatFallback(fallback);
        if (GetLayerPropertyOption(attribute, "FallbackMember") is string fallbackMember)
            defaultValue = FormatFallbackMember(property, fallbackMember);
        else if (GetLayerPropertyOption(attribute, "NewFallback") is true)
            defaultValue = type is IArrayTypeSymbol ? "[]" : "new()";

        var getter = storage;
        if (!stored)
        {
            getter = hasValueStorage ? $"Logic?.{name} ?? {storage}" :
                GetEffectiveValue(name, storage, defaultValue, GetLayerPropertyOption(attribute, "CacheFallback") is true);
        }
        var setterArguments = $"{storage}, value";
        if (!stored && !hasValueStorage && type.IsValueType && !nullableType)
        {
            var changed = SupportsInequality(type) ? $"{name} != value" : $"!Equals({name}, value)";
            setterArguments += $", changed: {changed}";
        }

        var dependent = GetLayerPropertyOption(attribute, "NotifyPropertyChangedFor") as string;
        if (dependent != null)
            setterArguments += $", propertyName: nameof({dependent})";
        var callback = property.ContainingType.GetMembers($"On{name}Changed").OfType<IMethodSymbol>()
            .FirstOrDefault(method => !method.IsStatic && method.Parameters.Length == 0)?.Name;
        var setter = $"set => SetProperty(ref {setterArguments});";
        if (dependent != null || callback != null)
        {
            var notifications = new List<string>();
            if (dependent != null)
                notifications.Add("                OnPropertyChanged();");
            if (callback != null)
                notifications.Add($"                {callback}();");
            setter = $$"""
                        set
                        {
                            if (!SetProperty(ref {{setterArguments}}))
                                return;

                {{string.Join("\n", notifications)}}
                        }
                """;
        }

        var declaration = (PropertyDeclarationSyntax)property.DeclaringSyntaxReferences[0].GetSyntax();
        return $$"""

            {{field}}
                    [GeneratedCode("AuroraRGB", "1.0.0")]
                    {{declaration.Modifiers}} {{typeName}} {{name}}
                    {
                        get => {{getter}};
                        {{setter}}
                    }
            """;
    }

    private static string GetEffectiveValue(string name, string storage, string fallback, bool cacheFallback) =>
        cacheFallback ? $"Logic?.{name} ?? ({storage} ??= {fallback})" : $"Logic?.{name} ?? {storage} ?? {fallback}";

    private static string FormatFallbackMember(IPropertySymbol property, string name)
    {
        var member = property.ContainingType.GetMembers(name).FirstOrDefault();
        if (member != null)
            return member is IMethodSymbol ? $"{name}()" : name;

        var type = property.Type.WithNullableAnnotation(NullableAnnotation.NotAnnotated);
        member = type.GetMembers(name).FirstOrDefault();
        var qualifier = type.ToDisplayString(LayerPropertyTypeFormat);
        return member is IMethodSymbol ? $"{qualifier}.{name}()" : $"{qualifier}.{name}";
    }

    private static bool SupportsInequality(ITypeSymbol type) =>
        type.TypeKind == TypeKind.Enum ||
        type.SpecialType is SpecialType.System_Boolean or SpecialType.System_Char or SpecialType.System_SByte
            or SpecialType.System_Byte or SpecialType.System_Int16 or SpecialType.System_UInt16 or SpecialType.System_Int32
            or SpecialType.System_UInt32 or SpecialType.System_Int64 or SpecialType.System_UInt64 or SpecialType.System_Single
            or SpecialType.System_Double or SpecialType.System_Decimal ||
        type.GetMembers("op_Inequality").OfType<IMethodSymbol>().Any(method =>
            method.Parameters.All(parameter => SymbolEqualityComparer.Default.Equals(parameter.Type, type)));

    private static string FormatFallback(TypedConstant fallback)
    {
        var typeName = fallback.Type!.ToDisplayString(LayerPropertyTypeFormat);
        var value = fallback.Kind == TypedConstantKind.Enum
            ? Microsoft.CodeAnalysis.CSharp.SymbolDisplay.FormatPrimitive(fallback.Value!, quoteStrings: true, useHexadecimalNumbers: false)
            : fallback.ToCSharpString();

        // Keep the argument's type when the property has a wider numeric type.
        return $"({typeName})({value})";
    }

    private static bool ReadsLogic(PropertyDeclarationSyntax property)
    {
        var getter = property.ExpressionBody
            ?? (SyntaxNode?)property.AccessorList?.Accessors.FirstOrDefault(accessor => accessor.Keyword.ValueText == "get");
        return getter?.DescendantNodes().OfType<IdentifierNameSyntax>().Any(name => name.Identifier.ValueText == "Logic") == true;
    }

    private static string AppendClassName(string className, string append)
    {
        if (className.Contains('<'))
        {
            var i = className.IndexOf('<');
            return className.Substring(0, i) + append + className.Substring(i);
        }

        return className + append;
    }

    private static string PropertyDefinitionSource(PropertySetter valueTuple)
    {
        var valueType = valueTuple.ValueType;
        var accessPath = valueTuple.AccessPath;

        var fieldName = $"_{accessPath}";
        var propertyType = valueType.ToString().EndsWith("?") ? valueType.ToString() : valueType + "?";

        var firstCharIndex = accessPath.LastIndexOf('_') + 1;

        var lowerPropertyName = char.ToLowerInvariant(accessPath[firstCharIndex]) + accessPath.Substring(firstCharIndex + 1);
        var upperPropertyName = char.ToUpperInvariant(accessPath[firstCharIndex]) + accessPath.Substring(firstCharIndex + 1);

        string[] properties =
        [
            lowerPropertyName,
            upperPropertyName,
            $"_{lowerPropertyName}",
            $"_{upperPropertyName}",
            accessPath
        ];

        var aliases = properties.Distinct().Except([fieldName]).ToArray();
        var propertyWithDependentAliases = accessPath.StartsWith("_", StringComparison.Ordinal)
            ? $"_{lowerPropertyName}"
            : lowerPropertyName;
        var propertySources = aliases
            .Select(p =>
            {
                if (!valueTuple.HasSetter)
                {
                    return $$"""
                             [GeneratedCode("AuroraRGB", "1.0.0")]
                             public {{propertyType}} {{p}}
                             {
                                 get => {{fieldName}};
                             }

                             """;
                }
   
                var setter = $"set => SetProperty(ref {fieldName}, value);";
                if (p == propertyWithDependentAliases)
                {
                    var notifications = string.Join(", ", aliases.Where(alias => alias != p).Append(p)
                        .Select(alias => $"nameof({alias})"));
                    setter = $"set => SetPropertyWithAliases(ref {fieldName}, value, {notifications});";
                }

                return $$"""
                         [GeneratedCode("AuroraRGB", "1.0.0")]
                         public {{propertyType}} {{p}}
                         {
                             get => {{fieldName}};
                             {{setter}}
                         }

                         """;
            });

        return $"""
                // field
                [GeneratedCode("AuroraRGB", "1.0.0")]
                public {propertyType} {fieldName};

                {string.Join("", propertySources)}
                """;
    }

    private static string SetMethodSource(PropertySetter valueTuple)
    {
        var propertyPath = $"(({AppendClassName(valueTuple.BaseType.ToString(), "Logic")})t).{valueTuple.AccessPath}";
        if (valueTuple.ValueType.TypeKind == TypeKind.Enum)
        {
            return $$"""
                                   ["{{valueTuple.AccessPath}}"]   =   (t, v) => {
                                      var value = (v == null) ? ({{valueTuple.ValueType}})0 : ({{valueTuple.ValueType}})v;
                                      if({{propertyPath}} == value) return;
                                      {{propertyPath}} = value;
                                   }
                     """;
        }

        if (valueTuple.ValueType.IsRecord || valueTuple.ValueType.NullableAnnotation == NullableAnnotation.Annotated)
        {
            return $$"""
                                   ["{{valueTuple.AccessPath}}"]	=	(t, v) => {
                                      if({{propertyPath}} == ({{valueTuple.ValueType}})v) return;
                                      {{propertyPath}} = ({{valueTuple.ValueType}})v;
                                   }
                     """;
        }

        if (valueTuple.ValueType.IsValueType)
        {
            return $$"""
                                   ["{{valueTuple.AccessPath}}"]	=	(t, v) => {
                                      if({{propertyPath}} == ({{valueTuple.ValueType}}?)v) return;
                                      {{propertyPath}} = (v as {{valueTuple.ValueType}}?)!;
                                   }
                     """;
        }

        return $$"""
                               ["{{valueTuple.AccessPath}}"]	=	(t, v) => {
                                  if({{propertyPath}} == v as {{RemoveNullable(valueTuple.ValueType.ToString())}}) return;
                                  {{propertyPath}} = v as {{RemoveNullable(valueTuple.ValueType.ToString())}};
                               }
                 """;
    }

    private static string RemoveNullable(string typeName)
    {
        if (typeName.EndsWith("?"))
        {
            return typeName.Substring(0, typeName.Length - 1);
        }

        return typeName;
    }

    private static IEnumerable<PropertySetter> GetClassProperties(INamedTypeSymbol classSymbol)
    {
        return ClassUtils.GetBaseTypes(classSymbol)
            .SelectMany(c => c.GetMembers())
            .OfType<IPropertySymbol>()
            .Where(property => property.GetMethod?.DeclaredAccessibility.HasFlag(Accessibility.Public) ??
                               (property.SetMethod?.DeclaredAccessibility.HasFlag(Accessibility.Internal) ?? false))
            .Where(property => !property.IsStatic)
            .Where(p => IsLogicOverridable(p) || (!p.Name.StartsWith("_") && !IsStoredProperty(GetLayerPropertyAttribute(p))))
            .Select(symbol => GetMemberSetter(symbol, classSymbol));
    }

    private static bool IsLogicOverridable(IPropertySymbol propertySymbol)
    {
        return propertySymbol.GetAttributes().Any(a => a.AttributeClass?.Name == "LogicOverridableAttribute");
    }

    private static PropertySetter GetMemberSetter(IPropertySymbol property, INamedTypeSymbol baseType)
    {
        var propertyName = property.Name;
        var propertyType = property.Type;
        var propertyIsOverride = !SymbolEqualityComparer.IncludeNullability.Equals(property.ContainingType, baseType);
        var hasPublicSetter = property.SetMethod != null &&
                              (property.SetMethod.DeclaredAccessibility.HasFlag(Accessibility.Public) ||
                               property.SetMethod.DeclaredAccessibility.HasFlag(Accessibility.Internal));
        return new PropertySetter(propertyName, propertyType, baseType, propertyIsOverride, hasPublicSetter);
    }

    private static bool IsAuroraClass(INamedTypeSymbol? namedTypeSymbol)
    {
        return namedTypeSymbol != null && namedTypeSymbol.ToString().StartsWith("AuroraRgb.");
    }
}
