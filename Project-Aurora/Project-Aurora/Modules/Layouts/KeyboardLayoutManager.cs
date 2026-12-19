using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.IO;
using System.Threading;
using System.Threading.Tasks;
using AuroraRgb.EffectsEngine;
using AuroraRgb.Modules.Logitech;
using AuroraRgb.Modules.Razer;
using AuroraRgb.Settings;
using AuroraRgb.Settings.Layouts;
using Common;
using Common.Devices;

namespace AuroraRgb.Modules.Layouts;

public sealed class KeyboardLayoutManager : IDisposable
{
    private const string CulturesFolder = "kb_layouts";

    public Dictionary<DeviceKeys, DeviceKeys> LayoutKeyConversion { get; private set; } = new();

    internal KeyboardLayoutGeometry CurrentLayout { get; private set; } = new(new VirtualGroup());
    internal string ImagesPath { get; }

    public delegate void LayoutUpdatedEventHandler(object? sender);

    /// <summary>Raised after a layout has been published, on the thread that loaded it.</summary>
    public event LayoutUpdatedEventHandler? KeyboardLayoutUpdated;

    public PreferredKeyboardLocalization LoadedLocalization { get; private set; } = PreferredKeyboardLocalization.None;

    private readonly string _layoutsPath;

    private readonly Task<ChromaSdkManager> _rzSdk;

    private readonly Lock _layoutLoadLock = new();
    private CancellationTokenSource? _layoutLoad;
    private Configuration? _configuration;
    private bool _disposed;
    private bool _loadLinkLeds;
    private ChromaSdkManager? _chromaSdkManager;

    public KeyboardLayoutManager(Task<ChromaSdkManager> rzSdk)
    {
        _rzSdk = rzSdk;
        _layoutsPath = Path.Combine(Global.ExecutingDirectory, CulturesFolder);
        ImagesPath = Path.Combine(_layoutsPath, "Extra Features", "images");
    }

    public async Task Initialize()
    {
        var chromaSdkManager = await _rzSdk.ConfigureAwait(false);
        lock (_layoutLoadLock)
        {
            if (_disposed)
                return;

            _chromaSdkManager = chromaSdkManager;
            _loadLinkLeds = LinkLedsEnabled;
            _chromaSdkManager.StateChanged += ChromaSdkManagerOnStateChanged;
            LogitechSdkModule.LogitechSdkListener.StateChanged += LogitechSdkListenerOnStateChanged;
            _configuration = Global.Configuration;
            _configuration.PropertyChanged += Configuration_PropertyChanged;
        }

        await LoadBrandDefault().ConfigureAwait(false);
    }

    private async void ChromaSdkManagerOnStateChanged(object? sender, ChromaSdkStateChangedEventArgs e)
    {
        await RefreshLinkLayout();
    }

    private async void LogitechSdkListenerOnStateChanged(object? sender, EventArgs e)
    {
        await RefreshLinkLayout();
    }

    private bool LinkLedsEnabled => _chromaSdkManager?.ChromaReader is not null
                                    || LogitechSdkModule.LogitechSdkListener.State != LightsyncSdkState.Disabled;

    private async Task RefreshLinkLayout()
    {
        lock (_layoutLoadLock)
        {
            var loadLinkLeds = LinkLedsEnabled;
            if (_loadLinkLeds == loadLinkLeds)
                return;

            _loadLinkLeds = loadLinkLeds;
        }

        await LoadBrandDefault();
    }

    internal async Task LoadBrandDefault()
    {
        using var load = new CancellationTokenSource();
        var cancellationToken = load.Token;
        bool loadLinkLeds;
        lock (_layoutLoadLock)
        {
            if (_disposed)
                return;

            _layoutLoad?.Cancel();
            _layoutLoad = load;
            loadLinkLeds = _loadLinkLeds;
        }

        try
        {
            var configuration = Global.Configuration;
            var culture = GetCulture(configuration.KeyboardLocalization);
            var localization = GetLocalization(culture);
            if (!Directory.Exists(_layoutsPath))
            {
                lock (_layoutLoadLock)
                {
                    if (!cancellationToken.IsCancellationRequested)
                        LoadedLocalization = localization;
                }

                return;
            }

            var bitmapAccuracy = (int)configuration.BitmapAccuracy;
            var layoutLoad = new LayoutLoad(_layoutsPath, loadLinkLeds);
            await layoutLoad.LoadBrand(
                cancellationToken,
                culture,
                bitmapAccuracy,
                configuration.KeyboardBrand,
                configuration.MousePreference,
                configuration.MousepadPreference,
                configuration.MouseOrientation,
                configuration.HeadsetPreference,
                configuration.ChromaLedsPreference
            ).ConfigureAwait(false);
            cancellationToken.ThrowIfCancellationRequested();

            var group = layoutLoad.VirtualKeyboardGroup;
            var geometry = new KeyboardLayoutGeometry(group);
            var canvas = CalculateBitmap(group, geometry.Grid, layoutLoad.KeyboardWidth, layoutLoad.KeyboardHeight, bitmapAccuracy);

            lock (_layoutLoadLock)
            {
                cancellationToken.ThrowIfCancellationRequested();
                LoadedLocalization = localization;
                LayoutKeyConversion = layoutLoad.LayoutKeyConversion;
                CurrentLayout = geometry;
                Effects.Canvas = canvas;
            }

            KeyboardLayoutUpdated?.Invoke(this);
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
        }
#if !DEBUG
        catch (Exception e)
        {
            Global.logger.Error(e, "Error loading keyboard layouts");
        }
#endif
        finally
        {
            lock (_layoutLoadLock)
            {
                if (ReferenceEquals(_layoutLoad, load))
                    _layoutLoad = null;
            }
        }
    }

    private static string GetCulture(PreferredKeyboardLocalization localization) => localization switch
    {
        PreferredKeyboardLocalization.intl => "intl",
        PreferredKeyboardLocalization.us => "en-US",
        PreferredKeyboardLocalization.uk => "en-GB",
        PreferredKeyboardLocalization.ru => "ru-RU",
        PreferredKeyboardLocalization.fr => "fr-FR",
        PreferredKeyboardLocalization.de => "de-DE",
        PreferredKeyboardLocalization.jpn => "ja-JP",
        PreferredKeyboardLocalization.nordic => "nordic",
        PreferredKeyboardLocalization.tr => "tr-TR",
        PreferredKeyboardLocalization.swiss => "de-CH",
        PreferredKeyboardLocalization.abnt2 => "pt-BR",
        PreferredKeyboardLocalization.dvorak => "dvorak",
        PreferredKeyboardLocalization.dvorak_int => "dvorak_int",
        PreferredKeyboardLocalization.hu => "hu-HU",
        PreferredKeyboardLocalization.it => "it-IT",
        PreferredKeyboardLocalization.la => "es-AR",
        PreferredKeyboardLocalization.es => "es-ES",
        PreferredKeyboardLocalization.iso => "iso",
        PreferredKeyboardLocalization.ansi => "ansi",
        _ => Thread.CurrentThread.CurrentCulture.Name
    };

    private static PreferredKeyboardLocalization GetLocalization(string culture)
    {
        switch (culture)
        {
            case "de-DE":
            case "hsb-DE":
            case "dsb-DE":
                return PreferredKeyboardLocalization.de;
            case "fr-CH":
            case "de-CH":
                return PreferredKeyboardLocalization.swiss;
            case "fr-FR":
            case "br-FR":
            case "oc-FR":
            case "co-FR":
            case "gsw-FR":
                return PreferredKeyboardLocalization.fr;
            case "cy-GB":
            case "gd-GB":
            case "en-GB":
                return PreferredKeyboardLocalization.uk;
            case "ru-RU":
            case "tt-RU":
            case "ba-RU":
            case "sah-RU":
                return PreferredKeyboardLocalization.ru;
            case "en-US":
                return PreferredKeyboardLocalization.us;
            case "da-DK":
            case "se-SE":
            case "nb-NO":
            case "nn-NO":
            case "nordic":
                return PreferredKeyboardLocalization.nordic;
            case "pt-BR":
                return PreferredKeyboardLocalization.abnt2;
            case "dvorak":
                return PreferredKeyboardLocalization.dvorak;
            case "dvorak_int":
                return PreferredKeyboardLocalization.dvorak_int;
            case "hu-HU":
                return PreferredKeyboardLocalization.hu;
            case "it-IT":
                return PreferredKeyboardLocalization.it;
            case "es-AR":
            case "es-BO":
            case "es-CL":
            case "es-CO":
            case "es-CR":
            case "es-EC":
            case "es-MX":
            case "es-PA":
            case "es-PY":
            case "es-PE":
            case "es-UY":
            case "es-VE":
            case "es-419":
                return PreferredKeyboardLocalization.la;
            case "es-ES":
                return PreferredKeyboardLocalization.es;
            case "iso":
                return PreferredKeyboardLocalization.iso;
            case "ansi":
                return PreferredKeyboardLocalization.ansi;
            default:
                return PreferredKeyboardLocalization.intl;
        }
    }

    private async void Configuration_PropertyChanged(object? sender, PropertyChangedEventArgs e)
    {
        HashSet<string> relatedProperties =
        [
            nameof(Configuration.BitmapAccuracy),
            nameof(Configuration.VirtualkeyboardKeycapType),
            nameof(Configuration.KeyboardBrand), nameof(Configuration.KeyboardLocalization),
            nameof(Configuration.MousePreference), nameof(Configuration.MouseOrientation),
            nameof(Configuration.MousepadPreference),
            nameof(Configuration.HeadsetPreference),
            nameof(Configuration.ChromaLedsPreference),
        ];
        if (!relatedProperties.Contains(e.PropertyName ?? string.Empty)) return;

        lock (_layoutLoadLock)
        {
            if (_disposed)
                return;

            if (Global.LightingStateManager is { } lightingStateManager)
            {
                lightingStateManager.PreUpdate -= LightingStateManager_LoadLayout;
                lightingStateManager.PreUpdate += LightingStateManager_LoadLayout;
                return;
            }
        }

        await LoadBrandDefault();
    }

    private async void LightingStateManager_LoadLayout(object? sender, EventArgs e)
    {
        if (sender is LightingStateManager lightingStateManager)
            lightingStateManager.PreUpdate -= LightingStateManager_LoadLayout;

        await LoadBrandDefault();
    }

    private static EffectCanvas CalculateBitmap(VirtualGroup virtualKeyboardGroup, CanvasGridProperties grid,
        float keyboardWidth, float keyboardHeight, int bitmapAccuracy)
    {
        int PixelToByte(double pixel) => (int)Math.Round(pixel / bitmapAccuracy);

        double curWidth = 0;
        double curHeight = 0;
        var bitmapMap = new Dictionary<DeviceKeys, BitmapRectangle>(Constants.MaxKeyId);

        foreach (var key in virtualKeyboardGroup.GroupedKeys)
        {
            if ((int)key.Tag < 0)
                continue;

            var width = key.Width;
            var widthBit = PixelToByte(width);
            var height = key.Height;
            var heightBit = PixelToByte(height);
            var xOffset = key.MarginLeft;
            var yOffset = key.MarginTop;

            if (key.AbsoluteLocation)
            {
                bitmapMap[key.Tag] = new BitmapRectangle(PixelToByte(xOffset), PixelToByte(yOffset), widthBit, heightBit);
                continue;
            }

            var x = xOffset + curWidth;
            var y = yOffset + curHeight;

            bitmapMap[key.Tag] = new BitmapRectangle(PixelToByte(x), PixelToByte(y), widthBit, heightBit);

            if (key.LineBreak)
            {
                curHeight += 37;
                curWidth = 0;
            }
            else
            {
                curWidth = x + width;
                curHeight = Math.Max(curHeight, y);
            }
        }

        return new EffectCanvas(
            Math.Max(1, PixelToByte(virtualKeyboardGroup.Region.Width)),
            Math.Max(1, PixelToByte(virtualKeyboardGroup.Region.Height)),
            bitmapMap
        )
        {
            WidthCenter = keyboardWidth / 2,
            HeightCenter = keyboardHeight / 2,
            CanvasGridProperties = grid,
        };
    }

    public void Dispose()
    {
        lock (_layoutLoadLock)
        {
            if (_disposed)
                return;

            _disposed = true;
            _layoutLoad?.Cancel();
            if (_chromaSdkManager != null)
                _chromaSdkManager.StateChanged -= ChromaSdkManagerOnStateChanged;
            LogitechSdkModule.LogitechSdkListener.StateChanged -= LogitechSdkListenerOnStateChanged;
            if (_configuration != null)
                _configuration.PropertyChanged -= Configuration_PropertyChanged;
            if (Global.LightingStateManager is { } lightingStateManager)
                lightingStateManager.PreUpdate -= LightingStateManager_LoadLayout;
        }
    }
}
