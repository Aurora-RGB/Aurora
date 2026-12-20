using System;

namespace AuroraRgb.Settings.Layers;

/// <summary>Implements a public partial layer property using its override, stored value, and fallback.</summary>
/// <remarks>Declare the matching nullable backing field to attach field attributes or an initializer.</remarks>
[AttributeUsage(AttributeTargets.Property)]
public sealed class LayerPropertyAttribute(object? fallback = null) : Attribute
{
    public object? Fallback { get; } = fallback;
    public string? FallbackMember { get; set; }
    public bool NewFallback { get; set; }
    public bool CacheFallback { get; set; }
    public bool Stored { get; set; }
    public string? NotifyPropertyChangedFor { get; set; }
}
