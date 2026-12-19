using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Globalization;
using System.Linq;
using System.Reflection;
using System.Windows.Data;
using System.Windows.Forms;
using System.Windows.Markup;
using AuroraRgb.Profiles.Payday_2.GSI.Nodes;
using AuroraRgb.Settings;
using AuroraRgb.Settings.Layers;
using Common.Devices;

namespace AuroraRgb.Utils;

public static class EnumUtils {

    // Collection of custom description resolvers, stored by the EnumType as a list.
    private static readonly Dictionary<Type, List<Func<Enum, string?>>> CustomDescriptionResolvers = new();
    private static readonly Dictionary<Type, (IEnumerable<Enum> Values, Func<Enum, string?>? Description)> GeneratedEnums = new();

    static EnumUtils() {
        // Register a global enum description handler for more user-friendly key names
        RegisterCustomDescriptionResolver<Keys>(e => e switch {
            Keys.LControlKey => "Control",
            Keys.LMenu => "Alt",
            Keys.LWin => "Win",
            _ => null
        });
        RegisterCustomDescriptionResolver<DeviceKeys>(e =>
        {
            var deviceKeys = (DeviceKeys)e;
            return DeviceKeysExtensions.GetDescription(deviceKeys);
        });

        RegisterGeneratedEnum(DeviceKeysFactory.GetValues(), DeviceKeysExtensions.GetDescription);
        RegisterGeneratedEnum(AnimationTypeFactory.GetValues(), AnimationTypeExtensions.GetDescription);
        RegisterGeneratedEnum(AnimationTriggerModeFactory.GetValues(), AnimationTriggerModeExtensions.GetDescription);
        RegisterGeneratedEnum(AnimationStackModeFactory.GetValues(), AnimationStackModeExtensions.GetDescription);
        RegisterGeneratedEnum(CpuAffinityModeFactory.GetValues(), CpuAffinityModeExtensions.GetDescription);
        RegisterGeneratedEnum(AuroraProcessPriorityFactory.GetValues());
        RegisterGeneratedEnum(ApplicationDetectionModeFactory.GetValues(), ApplicationDetectionModeExtensions.GetDescription);
        RegisterGeneratedEnum(AppExitModeFactory.GetValues(), AppExitModeExtensions.GetDescription);
        RegisterGeneratedEnum(IdleEffectsFactory.GetValues(), IdleEffectsExtensions.GetDescription);
        RegisterGeneratedEnum(PreferredKeyboardLocalizationFactory.GetValues(), PreferredKeyboardLocalizationExtensions.GetDescription);
        RegisterGeneratedEnum(PreferredKeyboardFactory.GetValues(), PreferredKeyboardExtensions.GetDescription);
        RegisterGeneratedEnum(PreferredMouseFactory.GetValues(), PreferredMouseExtensions.GetDescription);
        RegisterGeneratedEnum(PreferredMousepadFactory.GetValues(), PreferredMousepadExtensions.GetDescription);
        RegisterGeneratedEnum(PreferredHeadsetFactory.GetValues(), PreferredHeadsetExtensions.GetDescription);
        RegisterGeneratedEnum(PreferredChromaLedsFactory.GetValues(), PreferredChromaLedsExtensions.GetDescription);
        RegisterGeneratedEnum(MouseOrientationTypeFactory.GetValues(), MouseOrientationTypeExtensions.GetDescription);
        RegisterGeneratedEnum(KeycapTypeFactory.GetValues(), KeycapTypeExtensions.GetDescription);
        RegisterGeneratedEnum(DeviceFlowFactory.GetValues(), DeviceFlowExtensions.GetDescription);
        RegisterGeneratedEnum(AmbilightCaptureTypeFactory.GetValues(), AmbilightCaptureTypeExtensions.GetDescription);
        RegisterGeneratedEnum(GameStatesFactory.GetValues(), GameStatesExtensions.GetDescription);
        RegisterGeneratedEnum(LevelPhaseFactory.GetValues(), LevelPhaseExtensions.GetDescription);
        RegisterGeneratedEnum(PlayerStateFactory.GetValues(), PlayerStateExtensions.GetDescription);
    }

    private static void RegisterGeneratedEnum<T>(T[] values, Func<T, string?>? description = null) where T : struct, Enum
    {
        // Enum.GetValues sorts by the unsigned representation of the underlying value.
        var ordered = values.OrderBy(static value => Comparer<T>.Default.Compare(value, default) < 0)
            .ThenBy(static value => value)
            .Cast<Enum>()
            .ToList()
            .AsReadOnly();
        GeneratedEnums.Add(typeof(T), (ordered, description == null ? null : value => description((T)value)));
    }

    internal static IEnumerable<Enum> GetValues(Type enumType) =>
        GeneratedEnums.TryGetValue(enumType, out var generated) ? generated.Values : Enum.GetValues(enumType).Cast<Enum>();

    private static string? GetDeclaredDescription(Enum value) =>
        GeneratedEnums.TryGetValue(value.GetType(), out var generated)
            ? generated.Description?.Invoke(value)
            : value.GetCustomAttribute<DescriptionAttribute>()?.Description;

    /// <summary>Attempts to match the enum to a custom description provider. If unsuccessful or the resolver returns null, gets the value of
    /// the <see cref="DescriptionAttribute"/> applied to this enum value or simply the name of the enum if this attribute is not applied.</summary>
    public static string GetDescription(this Enum enumObj) =>
        RunCustomDescriptionResolvers(enumObj) ?? GetDeclaredDescription(enumObj) ?? enumObj.ToString();

    /// <summary>Gets the value of the <see cref="CategoryAttribute"/> assigned to this enum value.
    /// Returns an empty string if this attribute is not applied.</summary>
    public static string GetCategory(this Enum enumObj) =>
        enumObj.GetCustomAttribute<CategoryAttribute>()?.Category ?? "";

    /// <summary>Takes a particular type of enum and returns all values of the enum and their associated description in a list suitable for use as an ItemsSource.
    /// Returns an enumerable of KeyValuePairs where the key is the description/name and the value is the enum's value.</summary>
    /// <typeparam name="T">The type of enum whose values to fetch.</typeparam>
    public static IEnumerable<KeyValuePair<string, T>> GetEnumItemsSource<T>() where T : Enum =>
        GetValues(typeof(T)).Cast<T>().Select(value =>
            KeyValuePair.Create(GetDeclaredDescription(value) ?? value.ToString(), value));

    /// <summary>Takes a particular type of enum and returns all values of the enum and their associated description in a list suitable for use as an ItemsSource.
    /// Returns enumerable of KeyValuePairs where the key is the description/name and the value is the enum's value.</summary>
    /// <param name="enumType">The type of enum whose values to fetch.</param>
    public static IEnumerable<KeyValuePair<string, Enum>> GetEnumItemsSource(Type enumType) =>
        GetValues(enumType).Select(value => KeyValuePair.Create(GetDeclaredDescription(value) ?? value.ToString(), value));

    /// <summary>Returns the attribute of the given type for this enum.</summary>
    public static TAttr? GetCustomAttribute<TAttr>(this Enum enumObj) where TAttr : Attribute =>
        enumObj.GetType().GetField(enumObj.ToString())?.GetCustomAttribute(typeof(TAttr), false) as TAttr;

    /// <summary>
    /// Tries to parse a string into a given enum. Returns the parsed enum if successful, and <paramref name="defaultValue"/> if not.
    /// </summary>
    public static T TryParseOr<T>(string value, bool ignoreCase = true, T defaultValue = default) where T : struct, Enum, IConvertible {
        return Enum.TryParse<T>(value, ignoreCase, out var res) ? res : defaultValue;
    }

    internal delegate bool EnumParser<T>(string? value, bool ignoreCase, out T result) where T : struct, Enum;

    internal static T? ParseGenerated<T>(string? value, EnumParser<T> parser, bool ignoreCase = false) where T : struct, Enum
    {
        if (parser(value?.Trim(), ignoreCase, out var parsed))
            return parsed;

        // Enum.TryParse also accepts comma-separated names for enums without Flags.
        return value?.Contains(',') == true && Enum.TryParse<T>(value, ignoreCase, out parsed) ? parsed : null;
    }

    /// <summary>
    /// Registers a new custom enum description resolver. If <see cref="GetDescription(Enum)"/> is called on a enum of the given enum type, the
    /// <paramref name="resolver"/> function will be invoked (passing the value of the enum) and the value returned from that will be used as the description for
    /// this enum instead. If the resolver returns null, the default handling will be used instead.<para/>
    /// Using <see cref="DescriptionAttribute"/> should be preferred when possible, but if the enum is in another project or needs some custom logic applied, resolvers
    /// can be used for that instead.
    /// </summary>
    public static void RegisterCustomDescriptionResolver<TEnum>(Func<Enum, string?> resolver) where TEnum : Enum {
        var enumType = typeof(TEnum);
        if (!CustomDescriptionResolvers.ContainsKey(enumType))
            CustomDescriptionResolvers.Add(enumType, []);
        CustomDescriptionResolvers[enumType].Add(resolver);
    }

    /// <summary>Resolves the custom description resolvers on the given enum value, returning the value of the first resolver with a non-null value or null if no resolvers returned a value.</summary>
    private static string? RunCustomDescriptionResolvers(Enum enumValue) {
        if (!CustomDescriptionResolvers.TryGetValue(enumValue.GetType(), out var resolverList)) return null;
        foreach (var resolver in resolverList) {
            var value = resolver(enumValue);
            if (value != null)
                return value;
        }
        return null;
    }
}


/// <summary>
/// Markup Extension that takes an enum type and returns a collection of anonymous objects containing all the enum values, with "Text"
/// as the <see cref="DescriptionAttribute"/> of the enum item, "Value" as the enum value itself and "Group" as the <see cref="CategoryAttribute"/>.
/// <para>Set the <see cref="System.Windows.Controls.ItemsControl.DisplayMemberPath"/> to "Text" and
/// <see cref="System.Windows.Controls.Primitives.Selector.SelectedValuePath"/> to "Value".</para>
/// </summary>
public class EnumToItemsSourceExtension(Type enumType) : MarkupExtension
{
    public bool DoGroup { get; set; } = false;

    public override object ProvideValue(IServiceProvider serviceProvider) => GetListFor(enumType, DoGroup);

    /// <summary>
    /// Creates a <see cref="ListCollectionView"/> for the given enum type. The items in the collection have properties: 'Text', 'Value',
    /// 'Group', 'LocalizationKey' and 'LocalizationPackage'.
    /// </summary>
    public static ListCollectionView GetListFor(Type enumType, bool doGroup = false) {
        var lcv = new ListCollectionView(EnumUtils.GetValues(enumType)
            .Select(e => new {
                Text = e.GetDescription(),
                Value = e,
                Group = e.GetCustomAttribute<CategoryAttribute>()?.Category ?? ""
            })
            .ToList()
        );
        if (doGroup) lcv.GroupDescriptions?.Add(new PropertyGroupDescription("Group"));
        return lcv;
    }
}


/// <summary>
/// Converter that takes an enum value and outputs it's description.
/// </summary>
public class EnumToDescriptionConverter : IValueConverter {
    public object? Convert(object? value, Type targetType, object? parameter, CultureInfo culture) => value is Enum e ? e.GetDescription() : value?.ToString();
    public object? ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture) => throw new NotImplementedException();
}