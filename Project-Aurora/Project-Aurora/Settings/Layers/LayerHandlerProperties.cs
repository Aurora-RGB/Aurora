using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Drawing;
using System.Runtime.CompilerServices;
using System.Runtime.Serialization;
using AuroraRgb.EffectsEngine;
using AuroraRgb.Profiles;
using AuroraRgb.Settings.Overrides;
using Common.Utils;
using JetBrains.Annotations;
using Newtonsoft.Json;

namespace AuroraRgb.Settings.Layers;

[UsedImplicitly(ImplicitUseKindFlags.InstantiatedWithFixedConstructorSignature, ImplicitUseTargetFlags.WithInheritors)]
public partial class LayerHandlerProperties : IValueOverridable, INotifyPropertyChanged, IDisposable
{
    public event PropertyChangedEventHandler? PropertyChanged;

    [GameStateIgnore, JsonIgnore] 
    public LayerHandlerPropertiesLogic? Logic
    {
        get => field;
        protected set
        {
            if (ReferenceEquals(field, value))
                return;

            field = value;
            OnLogicChanged();
            OnPropertyChanged();
        }
    }

    [JsonIgnore] private Color? _storedPrimaryColor;

    [JsonProperty("_PrimaryColor"), LogicOverridable("Primary Color")]
    [LayerProperty(Stored = true, NotifyPropertyChangedFor = nameof(PrimaryColor))]
    public partial Color? StoredPrimaryColor { get; set; }

    private void OnStoredPrimaryColorChanged() => OnPropertiesChanged(null);

    [JsonIgnore] public Color PrimaryColor
    {
        get => Logic?.StoredPrimaryColor ?? StoredPrimaryColor ?? Color.Empty;
        set => SetProperty(ref _storedPrimaryColor, value, changed: PrimaryColor != value);
    }

    [JsonIgnore] private KeySequence _storedSequence;

    [JsonProperty("_Sequence"), LogicOverridable("Affected Keys")]
    [LayerProperty(Stored = true, NotifyPropertyChangedFor = nameof(Sequence))]
    public virtual partial KeySequence StoredSequence { get; set; }

    [JsonIgnore] public KeySequence Sequence
    {
        get => Logic?.StoredSequence ?? StoredSequence;
        set
        {
            if (Equals(_storedSequence, value))
                return;

            StoredSequence = value;
            OnPropertyChanged();
        }
    }

    #region Override Special Properties

    // These properties are special in that they are designed only for use with the overrides system and
    // allows the overrides to access properties not actually present on the Layer.Handler.Properties.
    // Note that this is NOT the variable that is changed when the user changes one of these settings in the
    // UI (for example not changed when an item in the layer list is enable/disabled with the checkbox).
    [JsonProperty("_Enabled"), LogicOverridable("Enabled")]
    [LayerProperty(Stored = true, NotifyPropertyChangedFor = nameof(Enabled))]
    public partial bool? StoredEnabled { get; set; }
    [JsonIgnore] public bool Enabled => Logic?.StoredEnabled ?? StoredEnabled ?? true;

    // Renamed to "Layer Opacity" so that if the layer properties needs an opacity for whatever reason, it's
    // less likely to have a name collision.
    [JsonProperty("_LayerOpacity"), LogicOverridable("Opacity")]
    [LayerProperty(Stored = true, NotifyPropertyChangedFor = nameof(LayerOpacity))]
    public partial double? StoredLayerOpacity { get; set; }
    [JsonIgnore] public double LayerOpacity => Logic?.StoredLayerOpacity ?? StoredLayerOpacity ?? 1f;

    [JsonProperty("_Exclusion"), LogicOverridable("Excluded Keys")]
    [LayerProperty(Stored = true, NotifyPropertyChangedFor = nameof(Exclusion))]
    public partial KeySequence StoredExclusion { get; set; }
    [JsonIgnore] public KeySequence Exclusion => Logic?.StoredExclusion ?? StoredExclusion ?? new KeySequence();

    [LogicOverridable("Render Mode")]
    [LayerProperty(RenderMode.AlphaBlend)]
    public partial RenderMode RenderMode { get; set; }

    #endregion

    public LayerHandlerProperties()
    {
        Default();
    }

    public virtual void Default()
    {
        if (Logic != null)
        {
            Logic.PropertyChanged -= OnPropertiesChanged;
        }

        Logic = CreateLogic();
        Logic.PropertyChanged += OnPropertiesChanged;
        StoredPrimaryColor = CommonColorUtils.GenerateRandomColor();
        if (StoredSequence != null)
        {
            StoredSequence.Freeform.ValuesChanged -= OnFreeformChanged;
        }

        StoredSequence = new KeySequence();
        StoredSequence.Freeform.ValuesChanged += OnFreeformChanged;
    }

    protected virtual LayerHandlerPropertiesLogic CreateLogic() => new();

    public void SetOverride(string propertyName, object? value)
    {
        var logic = Logic;
        if (logic != null && (logic.SetterMap.TryGetValue(propertyName, out var setter) ||
                              logic.SetterMap.TryGetValue(ResolveOverrideName(propertyName), out setter)))
            setter(logic, value);
    }

    internal string ResolveOverrideName(string propertyName)
    {
        var setters = Logic?.SetterMap;
        if (setters == null || propertyName.Length == 0)
            return propertyName;

        var name = propertyName.TrimStart('_');
        if (name.Length > 0)
        {
            var storedName = $"Stored{char.ToUpperInvariant(name[0])}{name[1..]}";
            if (setters.ContainsKey(storedName))
                return storedName;
        }

        return setters.ContainsKey(name) ? name : propertyName;
    }

    [OnDeserialized]
    public void OnDeserialized(StreamingContext context)
    {
        OnPropertiesChanged(this, new PropertyChangedEventArgs(""));
    }

    protected void SetFieldAndRaisePropertyChanged<T>(out T field, T newValue, [CallerMemberName] string propertyName = null)
    {
        field = newValue;
        OnPropertyChanged(propertyName);
    }

    protected bool SetProperty<T>(ref T storage, T value, [CallerMemberName] string? propertyName = null)
    {
        if (EqualityComparer<T>.Default.Equals(storage, value))
            return false;

        SetFieldAndRaisePropertyChanged(out storage, value, propertyName);
        return true;
    }

    protected bool SetProperty<T>(ref T storage, T value, bool changed, [CallerMemberName] string? propertyName = null)
    {
        if (!changed)
            return false;

        SetFieldAndRaisePropertyChanged(out storage, value, propertyName);
        return true;
    }

    protected virtual void OnLogicChanged()
    {
        OnPropertyChanged(nameof(PrimaryColor));
        OnPropertyChanged(nameof(Sequence));
        OnPropertyChanged(nameof(Enabled));
        OnPropertyChanged(nameof(LayerOpacity));
        OnPropertyChanged(nameof(Exclusion));
        OnPropertyChanged(nameof(RenderMode));
    }

    protected void OnPropertyChanged([CallerMemberName] string? propertyName = null)
    {
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
    }

    public void OnPropertiesChanged(object? sender, PropertyChangedEventArgs args)
    {
        PropertyChanged?.Invoke(sender, args);
    }

    public void OnPropertiesChanged(object? sender)
    {
        PropertyChanged?.Invoke(sender, new PropertyChangedEventArgs(""));
    }

    public void Dispose()
    {
        StoredSequence.Freeform.ValuesChanged -= OnFreeformChanged;
    }

    private void OnFreeformChanged(object? sender, FreeFormChangedEventArgs e)
    {
        OnPropertiesChanged(sender, new PropertyChangedEventArgs(nameof(StoredSequence.Freeform)));
    }
}
