using System;
using System.ComponentModel;
using System.Globalization;
using System.Linq;
using System.Windows.Data;
using System.Windows.Markup;

namespace AuroraRgb.Utils;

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