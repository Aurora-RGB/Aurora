using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Drawing;
using System.Linq;
using AuroraRgb.BrushAdapters;
using AuroraRgb.EffectsEngine;
using AuroraRgb.Modules.AudioCapture;
using AuroraRgb.Profiles;
using AuroraRgb.Settings.Layers.AudioVisualizer;
using AuroraRgb.Settings.Layers.Editor;
using AuroraRgb.Settings.Overrides;
using AuroraRgb.Utils;
using Common;
using Common.Utils;
using NAudio.CoreAudioApi;
using NAudio.Dsp;
using Newtonsoft.Json;
using Raiqub.Generators.EnumUtilities;

namespace AuroraRgb.Settings.Layers;

public enum EqualizerType
{
    [Description("Power Bars")]
    PowerBars,

    [Description("Waveform")]
    Waveform,

    [Description("Waveform (From bottom)")]
    WaveformBottom
}

public enum EqualizerPresentationType
{
    [Description("Solid Color")]
    SolidColor,

    [Description("Alternating Colors")]
    AlternatingColor,

    [Description("Gradient Notched Color")]
    GradientNotched,

    [Description("Gradient Color Shift")]
    GradientColorShift,

    [Description("Gradient (Horizontal)")]
    GradientHorizontal,

    [Description("Gradient (Vertical)")]
    GradientVertical
}

public enum EqualizerBackgroundMode
{
    [Description("Disabled")]
    Disabled,

    [Description("Always on")]
    AlwaysOn,

    [Description("On sound")]
    EnabledOnSound
}

[EnumGenerator]
public enum DeviceFlow
{
    [Description("Output")]
    Output,

    [Description("Input")]
    Input,
}

public partial class EqualizerLayerHandlerProperties : LayerHandlerProperties
{
    [JsonProperty("_SecondaryColor")]
    [LogicOverridable("Secondary Color")]
    [LayerProperty]
    public partial Color SecondaryColor { get; set; }

    [LogicOverridable("Gradient")]
    [JsonProperty("_Gradient")]
    [LayerProperty(FallbackMember = nameof(CreateDefaultGradient))]
    public partial EffectBrush Gradient { get; set; }

    private static EffectBrush CreateDefaultGradient() => new(EffectBrush.BrushType.Linear);

    [JsonProperty("_EQType")]
    [LogicOverridable("Equalizer Type")]
    [LayerProperty(EqualizerType.PowerBars)]
    public partial EqualizerType EqType { get; set; }

    [JsonProperty("_ViewType")]
    [LogicOverridable("View Type")]
    [LayerProperty(EqualizerPresentationType.SolidColor)]
    public partial EqualizerPresentationType ViewType { get; set; }

    [JsonProperty("_BackgroundMode")]
    [LogicOverridable("Background Mode")]
    [LayerProperty(EqualizerBackgroundMode.Disabled)]
    public partial EqualizerBackgroundMode BackgroundMode { get; set; }

    [JsonProperty("_MaxAmplitude")]
    [LogicOverridable("Max Amplitude")]
    [LayerProperty(20.0f)]
    public partial double MaxAmplitude { get; set; }

    [JsonProperty("_ScaleWithSystemVolume")]
    [LogicOverridable("Scale with System Volume")]
    [LayerProperty]
    public partial bool ScaleWithSystemVolume { get; set; }

    [JsonProperty("_DimColor")]
    [LogicOverridable("Background Color")]
    [LayerProperty]
    public partial Color DimColor { get; set; }

    [JsonProperty("_Frequencies")]
    [LayerProperty(NewFallback = true)]
    public partial SortedSet<float> Frequencies { get; set; }

    [LogicOverridable("Input/Output")]
    [LayerProperty(DeviceFlow.Output)]
    public partial DeviceFlow DeviceFlow { get; set; }

    [JsonProperty("_DeviceId", NullValueHandling = NullValueHandling.Ignore)]
    [LayerProperty(AudioDevices.DefaultDeviceId)]
    public partial string DeviceId { get; set; }

    [JsonProperty("_Falloff")]
    [LogicOverridable("Decay Falloff")]
    [LayerProperty(0.06f)]
    public partial double Decay { get; set; }

    [JsonProperty("_DecayThreshold")]
    [LogicOverridable("Decay Threshold")]
    [LayerProperty(0.02f)]
    public partial double DecayThreshold { get; set; }

    public override void Default()
    {
        base.Default();
        StoredSequence = new KeySequence(Effects.Canvas.WholeFreeForm);
        StoredPrimaryColor = CommonColorUtils.GenerateRandomColor();
        SecondaryColor = CommonColorUtils.GenerateRandomColor();
        _gradient = new EffectBrush(ColorSpectrum.RainbowLoop);
        _eqType = EqualizerType.PowerBars;
        _viewType = EqualizerPresentationType.SolidColor;
        _maxAmplitude = 1.0f;
        _scaleWithSystemVolume = false;
        _backgroundMode = EqualizerBackgroundMode.Disabled;
        _dimColor = Color.FromArgb(169, 0, 0, 0);
        _frequencies = [50, 95, 130, 180, 250, 350, 500, 620, 700, 850, 1200, 1600, 2200, 3000, 4100, 5600, 7700, 10000];
        _deviceId = "";
    }
}

[LayerHandlerMeta(Name = "Audio Visualizer", IsDefault = true)]
public sealed class EqualizerLayerHandler : LayerHandler<EqualizerLayerHandlerProperties, BitmapEffectLayer>, ILayerEditorSource
{
    public event NewLayerRendered? NewLayerRender = delegate { };

    private bool _disposed;

    private readonly Temporary<AudioDeviceProxy> _deviceProxy;

    private void DeviceChanged(object? sender, EventArgs e)
    {
        if (sender is not AudioDeviceProxy { WaveIn.WaveFormat: { } format }) return;
        _freq = format.SampleRate;
        _frequencyCalculatorClassic.Channels = format.Channels;
    }

    private readonly List<float> _fluxArray = [];
    private const int FftLength = 1024; // NAudio fft wants powers of two! was 8192

    // Base rectangle that defines the region that is used to render the audio output
    // Higher values mean a higher initial resolution, but may increase memory usage (looking at you, waveform).
    // KEEP X AND Y AT 0
    // TODO: width same as the number of frequencies
    private static readonly RectangleF SourceRect = new(0, 0, 80, 40);
    private readonly AudioFrequencyRangeCalculatorClassic _frequencyCalculatorClassic = new(FftLength);

    private double[]? _previousFreqResults;
    private int _freq = 48000;
    private readonly SingleColorBrush _backgroundBrush = new(SimpleColor.Transparent);
    private readonly SolidBrush _solidBrush = new(Color.Transparent);
    private readonly SolidBrush _primaryBrush = new(Color.Transparent);
    private readonly SolidBrush _secondaryBrush = new(Color.Transparent);
    private EffectBrush _verticalEffectBrush = new();

    public EqualizerLayerHandler(): base("EqualizerLayer")
    {
        _deviceProxy = new Temporary<AudioDeviceProxy>(() =>
        {
            var deviceProxyFlow = Properties.DeviceFlow switch
            {
                DeviceFlow.Input => DataFlow.Capture,
                DeviceFlow.Output => DataFlow.Render,
            };
            var deviceProxy = new AudioDeviceProxy(Properties.DeviceId, deviceProxyFlow);
            deviceProxy.DeviceChanged += DeviceChanged;
            DeviceChanged(deviceProxy, EventArgs.Empty);
            deviceProxy.WaveInDataAvailable += OnDataAvailable;
            return deviceProxy;
        });
        _deviceProxy.ValueDisposed += (_, e) =>
        {
            var deviceProxy = e.Value;
            deviceProxy.WaveInDataAvailable -= OnDataAvailable;
            deviceProxy.DeviceChanged -= DeviceChanged; 
            DeviceChanged(this, EventArgs.Empty);
        };
    }

    private static readonly LayerEditorDefinition Definition = new(
        new LayerEditorColumn(
            LayerEditorField.For("Equalizer Effect Type", (EqualizerLayerHandlerProperties properties) => properties.EqType),
            LayerEditorField.For("View Type", (EqualizerLayerHandlerProperties properties) => properties.ViewType),
            LayerEditorField.For("Background Mode", (EqualizerLayerHandlerProperties properties) => properties.BackgroundMode),
            LayerEditorField.For("Background Color", (EqualizerLayerHandlerProperties properties) => properties.DimColor),
            LayerEditorField.For("Primary Color", (EqualizerLayerHandlerProperties properties) => properties.StoredPrimaryColor),
            LayerEditorField.For("Secondary Color", (EqualizerLayerHandlerProperties properties) => properties.SecondaryColor),
            LayerEditorField.For("Gradient", (EqualizerLayerHandlerProperties properties) => properties.Gradient)
                with { GradientPresets = true },
            LayerEditorField.For("Max Amplitude", (EqualizerLayerHandlerProperties properties) => properties.MaxAmplitude)
                with { Number = new(1, 120, 0.01) },
            LayerEditorField.For("Scale with Volume", (EqualizerLayerHandlerProperties properties) => properties.ScaleWithSystemVolume),
            LayerEditorField.For("Decay", (EqualizerLayerHandlerProperties properties) => properties.Decay)
                with { Number = new(0, 1, 0.01) }),
        new LayerEditorColumn(
            new LayerEditorCustomSection("EqualizerAudio"),
            LayerEditorField.For("Affected Rectangle", (EqualizerLayerHandlerProperties properties) => properties.StoredSequence)
                with { RecordingTag = "EqAffectedRect" }));

    public LayerEditorDefinition GetEditorDefinition() => Definition;
    public override EffectLayer Render(IGameState gameState)
    {
        if (_disposed) return EmptyLayer.Instance;

        var deviceProxy = _deviceProxy.Value;
        var deviceProxyFlow = Properties.DeviceFlow switch
        {
            DeviceFlow.Input => DataFlow.Capture,
            DeviceFlow.Output => DataFlow.Render,
        };
        deviceProxy.Flow = deviceProxyFlow;
        deviceProxy.DeviceId = Properties.DeviceId;

        if (deviceProxy.Device == null)
            return EmptyLayer.Instance;

        var freqs = Properties.Frequencies.ToArray(); //Defined Frequencies

        if (_previousFreqResults == null || _previousFreqResults.Length < freqs.Length)
            _previousFreqResults = new double[freqs.Length];

        var localFft = _frequencyCalculatorClassic.Ffts;

        // do transformations before using them
        for (var position = 0; position < localFft.Length; position++)
        {
            var complex = localFft[position];
            complex.X *= (float)FastFourierTransform.HannWindow(position, localFft.Length);
        }

        var bgEnabled = false;
        switch (Properties.BackgroundMode)
        {
            case EqualizerBackgroundMode.EnabledOnSound:
                if (Array.Exists(localFft, bin => bin.X > 0.0005 || bin.X < -0.0005))
                {
                    bgEnabled = true;
                }
                else
                {
                    EffectLayer.Clear();
                }

                break;
            case EqualizerBackgroundMode.AlwaysOn:
                bgEnabled = true;
                break;
            case EqualizerBackgroundMode.Disabled:
                EffectLayer.Clear();
                break;
            default:
                throw new InvalidOperationException(Properties.BackgroundMode + " is not implemented");
        }

        // Use the new transform render method to draw the equalizer layer
        EffectLayer.DrawTransformed(Properties.Sequence, g =>
        {
            // The system sound as a value between 0.0 and 1.0
            var systemSoundNormalized = _frequencyCalculatorClassic.PeakValue;

            // Scale the Maximum amplitude with the system sound if enabled, so that at 100% volume the max_amp is unchanged.
            // Replaces all Properties.MaxAmplitude calls with the scaled value
            var scaledMaxAmplitude = Properties.MaxAmplitude * (Properties.ScaleWithSystemVolume ? systemSoundNormalized : 1);

            // Here we draw the equalizer relative to our source rectangle
            // and the DrawTransformed method handles sizing and positioning it correctly for us
            // Draw a rectangle background over the entire source rect if bg is enabled
            if (bgEnabled)
            {
                g.DrawRectangle(_backgroundBrush, SourceRect);
            }

            var waveStepAmount = localFft.Length / (int)SourceRect.Width;

            switch (Properties.EqType)
            {
                case EqualizerType.Waveform:
                    var halfHeight = SourceRect.Height / 2f;
                    for (var x = 0; x < (int)SourceRect.Width; x++)
                    {
                        var fi = x * waveStepAmount;
                        var fftVal = localFft.Length > fi ? localFft[fi].X : 0.0f;
                        var brush = GetBrush(fftVal, x, SourceRect.Width);
                        var yOff = Math.Max(Math.Min(fftVal / (float)scaledMaxAmplitude * 1000.0f, halfHeight), -halfHeight);
                        g.DrawRectangle(brush, new RectangleF(x, halfHeight - yOff, 1, yOff * 2), true);
                    }
                    break;
                case EqualizerType.WaveformBottom:
                    for (var x = 0; x < (int)SourceRect.Width; x++)
                    {
                        var fi = x * waveStepAmount;
                        var fftVal = localFft.Length > fi ? localFft[fi].X : 0.0f;
                        var brush = GetBrush(fftVal, x, SourceRect.Width);
                        var yOff = Math.Min(Math.Abs(fftVal / (float)scaledMaxAmplitude) * 1000.0f, SourceRect.Height);
                        g.DrawRectangle(brush, new RectangleF(x, SourceRect.Height - yOff, 1, yOff * 2), true);
                    }
                    break;
                case EqualizerType.PowerBars:
                    //Perform FFT again to get frequencies
                    FastFourierTransform.FFT(false, (int)Math.Log(FftLength, 2.0), localFft);

                    while (_fluxArray.Count < freqs.Length)
                        _fluxArray.Add(0.0f);

                    const float threshold = 300.0f;

                    for (var x = 0; x < freqs.Length - 1; x++)
                    {
                        var startF = FreqToBin(freqs[x], localFft.Length);
                        var endF = FreqToBin(freqs[x + 1], localFft.Length);
                        var flux = 0.0f;

                        for (var j = startF; j <= endF; j++)
                        {
                            var value = (float)Math.Sqrt(localFft[j].X * localFft[j].X + localFft[j].Y * localFft[j].Y);
                            var fluxCalc = (value + Math.Abs(value)) / 2;
                            if (flux < fluxCalc)
                                flux = fluxCalc;

                            flux = flux > threshold ? 0.0f : flux;
                        }
                        _fluxArray[x] = flux;
                    }

                    var barWidth = SourceRect.Width / (freqs.Length - 1);
                    for (var fX = 0; fX < freqs.Length - 1; fX++)
                    {
                        var fftVal = _fluxArray[fX] / scaledMaxAmplitude;
                        fftVal = Math.Min(1.0f, fftVal);

                        if (_previousFreqResults[fX] - fftVal > Properties.DecayThreshold)
                            fftVal = _previousFreqResults[fX] - Properties.Decay;

                        var x = fX * barWidth;
                        var y = SourceRect.Height;
                        var height = fftVal * SourceRect.Height;

                        _previousFreqResults[fX] = fftVal;

                        var brush = GetBrush(-(fX % 2), fX, freqs.Length - 1);
                        g.DrawRectangle(brush, new RectangleF(x, (float)(y - height), barWidth, (float)height), true);
                    }
                    break;
                default:
                    throw new InvalidOperationException(Properties.BackgroundMode + " is not implemented");
            }
        }, SourceRect);
        _frequencyCalculatorClassic.Reset();

        NewLayerRender?.Invoke(EffectLayer.GetBitmap());
        return EffectLayer;
    }

    private void OnDataAvailable(ReadOnlySpan<byte> e, AudioClientBufferFlags flags,
        long devicePosition, long qpcPosition)
    {
        _frequencyCalculatorClassic.OnDataAvailable((flags & AudioClientBufferFlags.Silent) == 0 ? e : []);
    }

    private int FreqToBin(float freq, int length)
    {
        return (int)freq / (_freq / length);
    }

    private Brush GetBrush(float value, float position, float maxPosition)
    {
        switch (Properties.ViewType)
        {
            case EqualizerPresentationType.AlternatingColor:
                return value >= 0 ? _primaryBrush : _secondaryBrush;
            case EqualizerPresentationType.GradientNotched:
                _solidBrush.Color = Properties.Gradient.GetColorSpectrum().GetColorAt(position, maxPosition);
                return _solidBrush;
            case EqualizerPresentationType.GradientHorizontal:
            {
                var eBrush = new EffectBrush(Properties.Gradient.GetColorSpectrum()) {
                    Start = PointF.Empty,
                    End = new PointF(SourceRect.Width, 0)
                };

                return eBrush.GetDrawingBrush();
            }
            case EqualizerPresentationType.GradientColorShift:
                _solidBrush.Color = Properties.Gradient.GetColorSpectrum().GetColorAt(Time.GetMilliSeconds(), 1000);
                return _solidBrush;
            case EqualizerPresentationType.GradientVertical:
            {
                return _verticalEffectBrush.GetDrawingBrush();
            }
            case EqualizerPresentationType.SolidColor:
            default:
                return _primaryBrush;
        }
    }

    private EffectBrush CreateVerticalEffectBrush()
    {
        var eBrush = new EffectBrush(Properties.Gradient.GetColorSpectrum()) {
            Start = new PointF(0, SourceRect.Height),
            End = PointF.Empty
        };
        return eBrush;
    }

    protected override void PropertiesChanged(object? sender, PropertyChangedEventArgs args)
    {
        base.PropertiesChanged(sender, args);

        _backgroundBrush.Color = (SimpleColor)Properties.DimColor;
        _primaryBrush.Color = Properties.PrimaryColor;
        _secondaryBrush.Color = Properties.SecondaryColor;

        _verticalEffectBrush = CreateVerticalEffectBrush();
    }

    public override void Dispose()
    {
        base.Dispose();

        _disposed = true;

        _backgroundBrush.Dispose();
        _solidBrush.Dispose();
        _primaryBrush.Dispose();
        _secondaryBrush.Dispose();

        if (!_deviceProxy.HasValue) return;
        _deviceProxy.Dispose();
    }
}
