using System;
using System.ComponentModel;
using System.Runtime.Serialization;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Threading;
using AuroraRgb.EffectsEngine;
using AuroraRgb.Profiles;
using AuroraRgb.Settings.Layers.Controls;
using AuroraRgb.Settings.Layers.Editor;
using AuroraRgb.Utils;
using JetBrains.Annotations;
using Newtonsoft.Json;
using Application = AuroraRgb.Profiles.Application;

namespace AuroraRgb.Settings.Layers;

[UsedImplicitly(ImplicitUseTargetFlags.WithInheritors)]
public abstract class LayerHandler<TProperty, LayerType> : ILayerHandler
    where TProperty : LayerHandlerProperties, new()
    where LayerType : EffectLayer
{
    private readonly Temporary<Task<UserControl>> _control;

    [JsonIgnore]
    public Application Application { get; protected set; }

    [JsonIgnore]
    public Task<UserControl> Control => _control.Value;

    public TProperty Properties
    {
        get;
        set
        {
            ArgumentNullException.ThrowIfNull(value);
            field.Sequence.Freeform.ValuesChanged -= PropertiesChanged;
            field.PropertyChanged -= PropertiesChanged;
            field = value;
            value.PropertyChanged += PropertiesChanged;
            value.Sequence.Freeform.ValuesChanged += PropertiesChanged;
            value.OnPropertiesChanged(this);
        }
    } = new();

    LayerHandlerProperties ILayerHandler.Properties {
        get => Properties;
        set => Properties = (TProperty)value;
    }

    // Always return true if the user is overriding the exclusion zone (so that we don't have to present the user with another
    // option in the overrides asking if they want to enable/disable it), otherwise if there isn't an overriden value for
    // exclusion, simply return the value of the settings checkbox (as normal)
    [JsonIgnore]
    public bool EnableExclusionMask => Properties.Logic?.StoredExclusion != null || (StoredEnableExclusionMask ?? false);
    [JsonProperty("_EnableExclusionMask")]
    public bool? StoredEnableExclusionMask { get; set; }

    [JsonIgnore]
    public KeySequence ExclusionMask => Properties.Exclusion;
    [JsonProperty("_ExclusionMask")]
    public KeySequence StoredExclusionMask {
        get => Properties.StoredExclusion;
        set => Properties.StoredExclusion = value;
    }

    public double Opacity => Properties.LayerOpacity;
    [JsonProperty("_Opacity")]
    public double? StoredOpacity {
        get => Properties.StoredLayerOpacity;
        set => Properties.StoredLayerOpacity = value;
    }

    [JsonIgnore]
    private readonly Temporary<EffectLayer> _effectLayer;

    private static readonly PropertyChangedEventArgs ConstPropertyChangedEventArgs = new("");
    protected LayerType EffectLayer
    {
        get
        {
            if (!_effectLayer.HasValue)
            {
                _ = _effectLayer.Value;
                PropertiesChanged(this, ConstPropertyChangedEventArgs);
            }
            return (LayerType)_effectLayer.Value;
        }
    }

    protected bool Invalidated = true;

    private readonly string _name;

    protected LayerHandler(): this("Unoptimized Layer"){}

    protected LayerHandler(string name)
    {
        _effectLayer = new(() => CreateLayer(name));
        StoredExclusionMask = new KeySequence();
        Properties.PropertyChanged += PropertiesChanged;
        WeakEventManager<Effects, EventArgs>.AddHandler(null, nameof(Effects.CanvasChanged), PropertiesChanged);

        _control = new Temporary<Task<UserControl>>(CreateControlOnMain, false);
        _name = name;
    }

    public override string ToString()
    {
        return _name;
    }

    private EffectLayer CreateLayer(string name)
    {
        if (typeof(LayerType) == typeof(BitmapEffectLayer))
        {
            return new BitmapEffectLayer(name, true);
        }
        if (typeof(LayerType) == typeof(NoRenderLayer))
        {
            return new NoRenderLayer();
        }

        throw new NotImplementedException();
    }

    public virtual EffectLayer Render(IGameState gameState)
    {
        return EmptyLayer.Instance;
    }

    public virtual void SetGameState(IGameState gamestate)
    {

    }

    public Type GetEffectLayerType()
    {
        return typeof(LayerType);
    }

    public virtual bool HighResource()
    {
        return false;
    }

    public EffectLayer PostRenderFX(EffectLayer renderedLayer)
    {
        //Last PostFX is exclusion
        renderedLayer.Exclude(EnableExclusionMask ? ExclusionMask : KeySequence.Empty);

        renderedLayer.SetOpacity(Properties.LayerOpacity);
        renderedLayer.RenderMode = Properties.RenderMode;

        return renderedLayer;
    }

    public virtual async void SetApplication(Application profile)
    {
        Application = profile;
        await Initialize();
    }

    protected virtual Task Initialize()
    {
        return Task.CompletedTask;
    }

    private Task<UserControl> CreateControlOnMain()
    {
        return System.Windows.Application.Current.Dispatcher.InvokeAsync(() =>
        {
            var layerControl = CreateControl();
            (layerControl as IProfileContainingControl)?.SetProfile(Application);
            return layerControl;
        }, DispatcherPriority.Loaded).Task;
    }

    private static readonly LayerEditorDefinition NoEditorSettings = new(
        new LayerEditorColumn(new LayerEditorText("This layer has no editable settings.")));

    protected virtual UserControl CreateControl() => new DefinedLayerEditor(
        this is ILayerEditorSource editor ? editor.GetEditorDefinition() : NoEditorSettings,
        Properties, Application, id => LayerEditorSections.Create(this, id));

    [OnDeserialized]
    [UsedImplicitly]
    private void OnDeserialized(StreamingContext context)
    {
        try
        {
            PropertiesChanged(this, new PropertyChangedEventArgs(string.Empty));
        }
        catch (Exception ex)
        {
            Global.logger.Error(ex, "Error deserializing layer");
        }
    }

    protected virtual void PropertiesChanged(object? sender, PropertyChangedEventArgs args)
    {
        Invalidated = true;
    }

    private void PropertiesChanged(object? sender, EventArgs e)
    {
        PropertiesChanged(sender, ConstPropertyChangedEventArgs);
    }

    private void PropertiesChanged(object? sender, FreeFormChangedEventArgs e)
    {
        PropertiesChanged(sender, ConstPropertyChangedEventArgs);
    }

    public virtual void Dispose()
    {
        if (_effectLayer.HasValue)
        {
            _effectLayer.Value.Dispose();
        }
        Properties.PropertyChanged -= PropertiesChanged;
        WeakEventManager<Effects, EventArgs>.RemoveHandler(null, nameof(Effects.CanvasChanged), PropertiesChanged);
    }
}

[LayerHandlerMeta(Exclude = true)]
public abstract class LayerHandler(string name) : LayerHandler<LayerHandlerProperties, NoRenderLayer>(name);

[LayerHandlerMeta(Exclude = true)]
public abstract class LayerHandler<Props>(string name) : LayerHandler<Props, NoRenderLayer>(name)
    where Props : LayerHandlerProperties, new();
