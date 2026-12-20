using System;
using System.Collections.Generic;
using System.Linq.Expressions;
using System.Reflection;

namespace AuroraRgb.Settings.Layers.Editor;

public interface ILayerEditorSource
{
    LayerEditorDefinition GetEditorDefinition();
}

public sealed record LayerEditorDefinition(params LayerEditorColumn[] Columns);

public sealed record LayerEditorColumn(params LayerEditorElement[] Elements);

public abstract record LayerEditorElement
{
    public LayerEditorCondition? VisibleWhen { get; init; }
    public LayerEditorCondition? EnabledWhen { get; init; }
}

public sealed record LayerEditorPanel(string Title, params LayerEditorElement[] Elements) : LayerEditorElement;

public sealed record LayerEditorText(string Text) : LayerEditorElement;

public sealed record LayerEditorLink(string Label, Uri Address) : LayerEditorElement;

// Each UI host can render these specialized interactions with its own controls.
public sealed record LayerEditorCustomSection(string Id) : LayerEditorElement;

public sealed record LayerEditorKeySlots(string PropertyPath, params string[] SlotLabels) : LayerEditorElement;

public sealed record LayerEditorChoice(string Label, object Value);

public sealed record LayerEditorField(string Label, string PropertyPath, Type ValueType) : LayerEditorElement
{
    public string? ToolTip { get; init; }
    public string? OverridePropertyName { get; init; }
    public LayerEditorNumber? Number { get; init; }
    public string? RecordingTag { get; init; }
    public bool AllowFreeform { get; init; } = true;
    public bool ShowOnCanvas { get; init; } = true;
    public bool CanvasOnly { get; init; }
    public object[]? Choices { get; init; }
    public bool GradientPresets { get; init; }
    public bool ImageFile { get; init; }

    public static LayerEditorField For<TProperties, TValue>(string label, Expression<Func<TProperties, TValue>> property)
    {
        var path = new Stack<string>();
        var target = property.Body;
        while (target is MemberExpression { Member: PropertyInfo member, Expression: { } owner })
        {
            path.Push(member.Name);
            target = owner;
        }

        if (target != property.Parameters[0] || path.Count == 0)
            throw new ArgumentException("Select a property on the layer properties.", nameof(property));

        return new LayerEditorField(label, string.Join(".", path), typeof(TValue));
    }
}

public sealed record LayerEditorNumber(double? Minimum = null, double? Maximum = null, double? Step = null)
{
    public bool Slider { get; init; }
    public bool WholeNumbers { get; init; }
    public double Scale { get; init; } = 1;
    public string? Format { get; init; }
    public string? MinimumPath { get; init; }
    public string? MaximumPath { get; init; }
}

public sealed record LayerEditorCondition(string PropertyPath, params object?[] Values)
{
    public bool Negate { get; init; }
}
