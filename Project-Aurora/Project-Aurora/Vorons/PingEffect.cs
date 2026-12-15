// Voron Scripts - PingEffect
// v1.0-beta.8
// https://github.com/VoronFX/Aurora
// Copyright (C) 2016 Voronin Igor <Voron.exe@gmail.com>

using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Net.NetworkInformation;
using System.Runtime.CompilerServices;
using AuroraRgb.EffectsEngine;
using AuroraRgb.Profiles;
using AuroraRgb.Settings;
using AuroraRgb.Utils;
using Common.Devices;
using Common.Utils;

namespace AuroraRgb.Vorons;

public class PingEffect : IEffectScript
{
    private const string KeysProperty = "Keys or Freestyle";
    private const string GraphModeProperty = "Graph Mode";
    private const string DefaultHostProperty = "Default Host";
    private const string PerAppHostsProperty = "Per App Hosts";
    private const string MaxPingProperty = "Max Ping";
    private const string SignalColorProperty = "Ping Signal Color";
    private const string SignalWidthProperty = "Ping Signal Width";
    private const string ShadowWidthProperty = "Ping Shadow Width";
    private const string FailDurationProperty = "Fail Animation Duration";
    private const string SuccessDurationProperty = "Success Animation Duration";
    private const string RequestDelayProperty = "Delay Between Requests";
    private const string AnimationDelayProperty = "Delay After Animation";
    private const string BarGradientProperty = "Bar Gradient";
    private const string FailGradientProperty = "Fail Animation Gradient";
    private const string GraphCountProperty = "Number of Pings in graph mode";
    private const long AnimationReserveDelay = 50;

    private static readonly string NewLine = Environment.NewLine;
    private static readonly Color TransparentBlack = Color.FromArgb(0, Color.Black);
    private static readonly ColorSpectrum ShadowGradient = new(Color.Black, TransparentBlack);
    private static readonly ConcurrentDictionary<Color, ColorSpectrum> SignalGradients = new();
    private static readonly ConcurrentDictionary<string, ColorSpectrum> Gradients = new(StringComparer.Ordinal);

    private static readonly ConditionalWeakTable<
        KeySequence, ConcurrentDictionary<(string DefaultHost, string PerAppHosts), AnimationState>> Animations = new();

    private readonly BitmapEffectLayer _layer;
    private RenderSettings? _lastSettings;

    private enum AnimationPhase
    {
        WaitingForRequest,
        WaitingForReply,
        CompletingSuccess,
        CompletingFailure
    }

    private readonly record struct RenderSettings(
        KeySequence Keys, bool GraphMode, string DefaultHost, string PerAppHosts,
        long MaxPing, float SignalWidth, float ShadowWidth, Color SignalColor,
        long FailDuration, long SuccessDuration, long RequestDelay, long AnimationDelay,
        ColorSpectrum BarGradient, ColorSpectrum FailGradient, int GraphCount);

    private readonly record struct RenderFrame(
        float PingPosition, float OldBarEnd, float NewBarEnd, bool IsAnimating, Color? FailureColor,
        ColorSpectrum OldGradient, ColorSpectrum? NewGradient);

    public string ID => "Voron Scripts - PingEffect - v1.0-beta.6";
    public VariableRegistry Properties { get; } = new();

    public PingEffect()
    {
        Properties.RegProp(KeysProperty, new KeySequence([
            DeviceKeys.F1, DeviceKeys.F2, DeviceKeys.F3, DeviceKeys.F4, DeviceKeys.F5, DeviceKeys.F6,
            DeviceKeys.F7, DeviceKeys.F8, DeviceKeys.F9, DeviceKeys.F10, DeviceKeys.F11, DeviceKeys.F12
        ]));

        Properties.RegProp(GraphModeProperty, false,
            "Display graph of last ping responses instead of bar representing last one response." + NewLine +
            "In graph mode animation begins only after ping response (another words a bit later then in normal mode).");

        Properties.RegProp(DefaultHostProperty, "google.com", "Ping this host when no known apps in foreground.");
        Properties.RegProp(PerAppHostsProperty, "LolClient.exe @ 185.40.64.69 | LeagueClientUx.exe @ 185.40.64.69 | Blade & Soul @ 109.105.133.67",
            "Ping special host (i.e. game server) when certain app is in foreground." + NewLine +
            "Enter process name or window title, then \"@\" followed by host." + NewLine +
            "Elevated processes can't be detected only by window title." + NewLine +
            "Separate apps with \"|\".");

        Properties.RegProp(MaxPingProperty, 400L, "Such pings or higher will fill full bar.", 50L, 3000L);
        Properties.RegProp(SignalColorProperty, new RealColor(Color.Blue), "Color of ping signal");
        Properties.RegProp(SignalWidthProperty, 17L, "Width of ping signal", 0L, 100L);
        Properties.RegProp(ShadowWidthProperty, 17L, "Width of shadow preceding ping signal", 0L, 100L);
        Properties.RegProp(FailDurationProperty, 2000L, "Duration of failed ping animation in (ms)", 200L, 5000L);
        Properties.RegProp(SuccessDurationProperty, 500L, "Duration of succeeded ping animation in (ms)", 200L, 5000L);
        Properties.RegProp(RequestDelayProperty, 1000L, "Minimum delay to make a new request from start of the last request.", 200L, 10000L);
        Properties.RegProp(AnimationDelayProperty, 500L, "Minimum delay to make a new request from last animation end. (ms)", 0L, 10000L);

        Properties.RegProp(BarGradientProperty, "#FF00FF00 | #FFFFA500 | #FFFF0000",
            "Gradient that is used for effect. Separate color points with \"|\"." + NewLine +
            "Optionally set point position with \"@\" symbol.");
        Properties.RegProp(FailGradientProperty, "#00FF0000 | #FFFF0000 | #FF000000 | #FFFF0000 | #FF000000",
            "Gradient that is used for animation failed ping. Separate color points with \"|\"." + NewLine +
            "Optionally set point position with \"@\" symbol.");
        Properties.RegProp(GraphCountProperty, 10L, "Amount of last pings that will be used to display graph.", 1, 50);

        _layer = new BitmapEffectLayer(ID, true);
    }

    public object UpdateLights(VariableRegistry properties, IGameState? state = null)
    {
        var settings = ReadSettings(properties);
        _lastSettings = settings;

        _layer.Clear();
        Render(_layer, in settings);
        return _layer;
    }

    public void Render(BitmapEffectLayer effectLayer)
    {
        var settings = _lastSettings ?? ReadSettings(Properties);
        Render(effectLayer, in settings);
    }

    public float GetKeyBlend(float leftEdge, float pos, float rightEdge) =>
        GetKeyBlend(leftEdge, pos, rightEdge, (_lastSettings?.Keys ?? Properties.GetVariable<KeySequence>(KeysProperty)).Keys.Count);

    public ColorSpectrum GraphGradient(int?[] replies, int count, int shift)
    {
        var settings = _lastSettings ?? ReadSettings(Properties);
        return GraphGradient(replies, count, shift, in settings);
    }

    private static RenderSettings ReadSettings(VariableRegistry properties) => new(
        properties.GetVariable<KeySequence>(KeysProperty),
        properties.GetVariable<bool>(GraphModeProperty),
        properties.GetString(DefaultHostProperty),
        properties.GetString(PerAppHostsProperty),
        Math.Max(1L, properties.GetVariable<long>(MaxPingProperty)),
        properties.GetVariable<long>(SignalWidthProperty) / 100f,
        properties.GetVariable<long>(ShadowWidthProperty) / 100f,
        properties.GetVariable<RealColor>(SignalColorProperty).GetDrawingColor(),
        Math.Max(1L, properties.GetVariable<long>(FailDurationProperty)),
        Math.Max(1L, properties.GetVariable<long>(SuccessDurationProperty)),
        properties.GetVariable<long>(RequestDelayProperty),
        properties.GetVariable<long>(AnimationDelayProperty),
        Gradients.GetOrAdd(properties.GetString(BarGradientProperty), ScriptHelper.StringToSpectrum),
        Gradients.GetOrAdd(properties.GetString(FailGradientProperty), ScriptHelper.StringToSpectrum),
        (int)Math.Clamp(properties.GetVariable<long>(GraphCountProperty), 1, 50));

    private static void Render(BitmapEffectLayer effectLayer, in RenderSettings settings)
    {
        var animations = Animations.GetOrCreateValue(settings.Keys);
        var animation = animations.GetOrAdd((settings.DefaultHost, settings.PerAppHosts),
            static host => new AnimationState(new PingEffectRequest(host.DefaultHost, host.PerAppHosts)));

        RenderFrame frame;
        lock (animation)
        {
            var time = Time.GetMillisecondsSinceEpoch();
            animation.Advance(in settings, time);
            frame = animation.GetFrame(in settings, time);
        }

        if (settings.Keys.Type == KeySequenceType.FreeForm)
        {
            RenderFreeform(effectLayer, in settings, in frame);
        }
        else
        {
            RenderKeys(effectLayer, in settings, in frame);
        }
    }

    private static void RenderFreeform(BitmapEffectLayer effectLayer, in RenderSettings settings, in RenderFrame frame)
    {
        var gradients = new PingGradientCascade();
        var oldBarStart = Math.Max(0, frame.PingPosition);
        gradients.Add(frame.OldGradient, oldBarStart, frame.OldBarEnd, oldBarStart, frame.OldBarEnd);

        if (frame.NewGradient is { } newGradient)
        {
            gradients.Add(newGradient, 0, frame.NewBarEnd, 0, frame.NewBarEnd);
        }

        if (frame.IsAnimating)
        {
            var signalGradient = SignalGradients.GetOrAdd(settings.SignalColor,
                static color => new ColorSpectrum(Color.FromArgb(0, color), color));
            gradients.Add(signalGradient, 0, 1, frame.PingPosition - settings.SignalWidth, frame.PingPosition);
            gradients.Add(ShadowGradient, 0, 1, frame.PingPosition, frame.PingPosition + settings.ShadowWidth);
        }

        if (frame.FailureColor is { } failureColor)
        {
            gradients.Add(new ColorSpectrum(failureColor), 0, 1, 0, 1);
        }

        gradients.Draw(settings.Keys.Freeform, effectLayer);
    }

    private static void RenderKeys(BitmapEffectLayer effectLayer, in RenderSettings settings, in RenderFrame frame)
    {
        var keys = settings.Keys.Keys;
        var count = keys.Count;
        var pingPosition = frame.PingPosition;
        var signalStart = pingPosition - settings.SignalWidth;

        for (var index = 0; index < count; index++)
        {
            var position = index / Math.Max(1f, count - 1f);
            var keyColor = ColorUtils.BlendColors(Color.Transparent, frame.OldGradient.GetColorAt(position),
                GetKeyBlend(pingPosition, index, frame.OldBarEnd, count));

            if (frame.NewGradient is { } newGradient)
            {
                keyColor = ColorUtils.BlendColors(keyColor, newGradient.GetColorAt(position),
                    GetKeyBlend(0, index, frame.NewBarEnd, count));
            }

            if (settings.ShadowWidth > 0f)
            {
                var shadow = 1 - (index / (float)count - pingPosition) / settings.ShadowWidth;
                keyColor = ColorUtils.BlendColors(keyColor, Color.Black,
                    GetKeyBlend(pingPosition, index, pingPosition + settings.ShadowWidth, count) * shadow);
            }

            if (settings.SignalWidth > 0f)
            {
                var signal = ((index + 1) / (float)count - signalStart) / settings.SignalWidth;
                keyColor = ColorUtils.BlendColors(keyColor, settings.SignalColor,
                    GetKeyBlend(signalStart, index, pingPosition, count) * signal);
            }

            if (frame.FailureColor is { } failureColor)
            {
                keyColor = CommonColorUtils.AddColors(keyColor, failureColor);
            }

            effectLayer.Set(keys[index], in keyColor);
        }
    }

    private static float GetKeyBlend(float leftEdge, float pos, float rightEdge, int count)
    {
        if (count == 0)
        {
            return 0;
        }

        var left = Math.Clamp(((1 + pos) / count - leftEdge) * count, 0, 1);
        var right = Math.Clamp((rightEdge - pos / count) * count, 0, 1);
        return left + right - 1;
    }

    private static ColorSpectrum GraphGradient(int?[] replies, int count, int shift, in RenderSettings settings)
    {
        var gradient = new ColorSpectrum();
        for (var index = 0; index < count; index++)
        {
            var replyIndex = index - (count - replies.Length) + shift;
            var reply = replyIndex >= 0 && replyIndex < replies.Length ? replies[replyIndex] : null;
            var color = reply.HasValue
                ? settings.BarGradient.GetColorAt(Math.Min(1, (float)reply.Value / settings.MaxPing))
                : TransparentBlack;
            gradient.SetColorAt(index / Math.Max(1f, count - 1f), color);
            if (count == 1)
            {
                gradient.SetColorAt(1, color);
            }
        }

        return gradient;
    }

    private sealed class AnimationState(PingEffectRequest request)
    {
        private readonly LinkedList<int?> _replies = new();
        private AnimationPhase _phase;
        private PingReply? _previousReply;
        private long _successStart;
        private long _failureStart;
        private long _animationEnd;
        private long _nextRequest;

        internal void Advance(in RenderSettings settings, long time)
        {
            switch (_phase)
            {
                case AnimationPhase.WaitingForRequest when time > _nextRequest:
                    request.Start();
                    if (!settings.GraphMode)
                    {
                        var cycleWidth = 1f + settings.SignalWidth + settings.ShadowWidth;
                        var reserve = Math.Max(0, (long)(settings.MaxPing -
                            settings.SuccessDuration * (1f + settings.ShadowWidth) / cycleWidth));
                        _successStart = request.StartedAt + AnimationReserveDelay + reserve;
                        _animationEnd = _successStart + settings.SuccessDuration;
                    }
                    _phase = AnimationPhase.WaitingForReply;
                    break;

                case AnimationPhase.WaitingForReply when request.IsComplete:
                    FinishRequest(in settings, time);
                    break;

                case AnimationPhase.CompletingSuccess or AnimationPhase.CompletingFailure when time > _animationEnd:
                    if (settings.GraphMode)
                    {
                        _replies.AddLast((int?)null);
                        while (_replies.Count > settings.GraphCount + 1)
                        {
                            _replies.RemoveFirst();
                        }
                    }

                    _previousReply = request.Reply;
                    _phase = AnimationPhase.WaitingForRequest;
                    break;
            }
        }

        private void FinishRequest(in RenderSettings settings, long time)
        {
            var reply = request.Reply;
            if (settings.GraphMode)
            {
                if (reply is { Status: IPStatus.Success })
                {
                    if (_replies.Count > 0)
                    {
                        _replies.RemoveLast();
                    }
                    _replies.AddLast((int)reply.RoundtripTime);
                }

                _successStart = time;
            }

            _successStart = Math.Min(time, _successStart);
            _animationEnd = _successStart + settings.SuccessDuration;
            _phase = AnimationPhase.CompletingSuccess;

            if (reply is not { Status: IPStatus.Success })
            {
                _failureStart = Math.Max(time, _successStart);
                _animationEnd = _failureStart + settings.FailDuration;
                _phase = AnimationPhase.CompletingFailure;
            }

            _nextRequest = Math.Max(_animationEnd + settings.AnimationDelay, request.StartedAt + settings.RequestDelay);
        }

        internal RenderFrame GetFrame(in RenderSettings settings, long time)
        {
            var failing = _phase == AnimationPhase.CompletingFailure;
            var isAnimating = time >= _successStart && time <= _animationEnd;
            var pingPosition = -settings.ShadowWidth;
            var newBarEnd = 0f;
            if (isAnimating && (!settings.GraphMode || !failing))
            {
                var progress = Math.Min(1, (time - _successStart) / (float)settings.SuccessDuration);
                pingPosition += progress * (1f + settings.SignalWidth + settings.ShadowWidth);
                newBarEnd = request.Reply is { Status: IPStatus.Success } reply
                    ? Math.Max(0, Math.Min(pingPosition, Math.Min(1f, reply.RoundtripTime / (float)settings.MaxPing)))
                    : pingPosition;
            }

            Color? failureColor = failing && time >= _failureStart && time <= _animationEnd
                ? settings.FailGradient.GetColorAt(Math.Min(1, (time - _failureStart) / (float)settings.FailDuration))
                : null;

            if (settings.GraphMode)
            {
                var shift = failing && time - _failureStart > settings.FailDuration / 2 ? 0 : -1;
                var replies = _replies.ToArray();
                var oldGradient = GraphGradient(replies, settings.GraphCount, shift, in settings);
                var newGradient = failing ? null : GraphGradient(replies, settings.GraphCount, 0, in settings);
                return new RenderFrame(pingPosition, 1, pingPosition, isAnimating, failureColor, oldGradient, newGradient);
            }

            var oldBarEnd = _previousReply is { Status: IPStatus.Success } previous
                ? Math.Min(1f, previous.RoundtripTime / (float)settings.MaxPing)
                : 0f;
            return new RenderFrame(pingPosition, oldBarEnd, newBarEnd, isAnimating, failureColor,
                settings.BarGradient, settings.BarGradient);
        }
    }
}
