using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Drawing;
using System.Linq;
using AuroraRgb.Bitmaps.GdiPlus;
using AuroraRgb.BrushAdapters;
using AuroraRgb.EffectsEngine;
using AuroraRgb.Settings.Layers.Editor;
using AuroraRgb.Settings.Overrides;
using AuroraRgb.Utils;
using Common;
using Newtonsoft.Json;

namespace AuroraRgb.Settings.Layers {

    /// <summary>
    /// Properties for the particle layer handler that handles "simple" particles. Simple particles are ones that just support velocity,
    /// acceleration and drag and whose alive state is determined by their life span.<para />
    /// This class can be overriden and the subclass should pass itself as the <typeparamref name="TSelf"/> parameter.
    /// </summary>
    public partial class SimpleParticleLayerProperties<TSelf> : ParticleLayerPropertiesBase<TSelf> where TSelf : SimpleParticleLayerProperties<TSelf> {

        // Override the default key sequence property so that we can make it trigger a property change notification
        [JsonProperty("_Sequence"), LogicOverridable("Spawn region")]
        [LayerProperty(Stored = true)]
        public override partial KeySequence StoredSequence { get; set; }

        [JsonProperty("_MinSpawnTime")]
        [LogicOverridable]
        [LayerProperty(.5f)]
        public partial float MinSpawnTime { get; set; }

        [JsonProperty("_MaxSpawnTime")]
        [LogicOverridable] 
        [LayerProperty(1f)]
        public partial float MaxSpawnTime { get; set; }

        [JsonProperty("_MinSpawnAmount")]
        [LogicOverridable] 
        [LayerProperty(1)]
        public partial int MinSpawnAmount { get; set; }

        [JsonProperty("_MaxSpawnAmount")]
        [LogicOverridable] 
        [LayerProperty(1)]
        public partial int MaxSpawnAmount { get; set; }

        [JsonProperty("_MinInitialVelocityX")]
        [LogicOverridable] 
        [LayerProperty]
        public partial float MinInitialVelocityX { get; set; }

        [JsonProperty("_MaxInitialVelocityX")]
        [LogicOverridable] 
        [LayerProperty]
        public partial float MaxInitialVelocityX { get; set; }

        [JsonProperty("_MinInitialVelocityY")]
        [LogicOverridable] 
        [LayerProperty]
        public partial float MinInitialVelocityY { get; set; }

        [JsonProperty("_MaxInitialVelocityY")]
        [LogicOverridable] 
        [LayerProperty]
        public partial float MaxInitialVelocityY { get; set; }

        [JsonProperty("_MinLifetime")]
        [LogicOverridable] 
        [LayerProperty(3f)]
        public partial float MinLifetime { get; set; }

        [JsonProperty("_MaxLifetime")]
        [LogicOverridable] 
        [LayerProperty(3f)]
        public partial float MaxLifetime { get; set; }

        [JsonProperty("_AccelerationX")]
        [LogicOverridable] 
        [LayerProperty]
        public partial float AccelerationX { get; set; }

        [JsonProperty("_AccelerationY")]
        [LogicOverridable] 
        [LayerProperty(-1f)]
        public partial float AccelerationY { get; set; }

        [JsonProperty("_DragX")]
        [LogicOverridable] 
        [LayerProperty]
        public partial float DragX { get; set; }

        [JsonProperty("_DragY")]
        [LogicOverridable] 
        [LayerProperty]
        public partial float DragY { get; set; }

        // The smallest initial size of the particles.
        [JsonProperty("_MinSize")]
        [LogicOverridable] 
        [LayerProperty(6)]
        public partial float MinSize { get; set; }

        // The largest initial size of the particles.
        [JsonProperty("_MaxSize")]
        [LogicOverridable] 
        [LayerProperty(6)]
        public partial float MaxSize { get; set; }

        [JsonProperty("_DeltaSize")]
        [LogicOverridable] 
        [LayerProperty]
        public partial float DeltaSize { get; set; }

        // Where the particles will spawn from
        [JsonProperty("_SpawnLocation")]
        [LogicOverridable] 
        [LayerProperty(ParticleSpawnLocations.BottomEdge)]
        public partial ParticleSpawnLocations SpawnLocation { get; set; }

        // The color gradient stops for the particle. Note this is sorted by offset when set using _ParticleColorStops. Not using a linear brush here because:
        //   1) there are multithreading issues when trying to access a Media brush's gradient collection since it belongs to the UI thread
        //   2) We don't actually need the gradient as a brush since we're not drawing particles as gradients, only a solid color based on their lifetime, so we only need to access the color stops
        [JsonProperty("_ParticleColorStops")]
        [LogicOverridable] 
        [LayerProperty(FallbackMember = nameof(DefaultParticleColor), NotifyPropertyChangedFor = nameof(ParticleBrush))]
        public partial ColorStopCollection ParticleColorStops { get; set; }

        // An override proxy for setting the particle color stops
        [JsonIgnore, LogicOverridable("Color over time")]
        public EffectBrush ParticleBrush
        {
            get => new(EffectBrush.BrushType.Linear)
            {
                End = new PointF(1, 1),
                ColorGradients = EffectBrush.PadGradientStops(ParticleColorStops.GetGradientStops()
                    .Select(stop => KeyValuePair.Create((double)stop.Key, stop.Value)))
            };
            set
            {
                if (Equals(ParticleBrush, value))
                    return;

                _particleColorStops = value == null ? null : value.Type switch
                {
                    EffectBrush.BrushType.Linear or EffectBrush.BrushType.Radial =>
                        new ColorStopCollection(value.ColorGradients.Select(stop => KeyValuePair.Create((float)stop.Key, stop.Value))),
                    EffectBrush.BrushType.Solid => new ColorStopCollection { { 0f, value.ColorGradients[0.0] } },
                    _ => new ColorStopCollection { { 0f, Color.Red } }
                };
                OnPropertyChanged();
            }
        }

        private static readonly ColorStopCollection DefaultParticleColor = new()
        {
            {0f, Color.White },
            {1f,  Color.FromArgb(0, Color.White) }
        };

        partial void OnDependentLogicPropertiesChanged() => OnPropertyChanged(nameof(ParticleBrush));

        public override void Default() {
            base.Default();
            _spawnLocation = ParticleSpawnLocations.BottomEdge;
            _particleColorStops = DefaultParticleColor;
            _minSpawnTime = _maxSpawnTime = .1f;
            _minSpawnAmount = _maxSpawnAmount = 1;
            _minLifetime = 0; _maxLifetime = 2;
            _minInitialVelocityX = _maxInitialVelocityX = 0;
            _minInitialVelocityY = _maxInitialVelocityY = -1;
            _accelerationX = 0;
            _accelerationY = .5f;
            _dragX = 0;
            _dragY = 0;
            _minSize = 6; _maxSize = 6;
            _deltaSize = 0;
            StoredSequence = new KeySequence(Effects.Canvas.WholeFreeForm);
        }
    }

    /// <summary>
    /// Properties for the particle layer handler that handles "simple" particles. Simple particles are ones that just support velocity,
    /// acceleration and drag and whose alive state is determined by their life span.
    /// </summary>
    public partial class SimpleParticleLayerProperties : SimpleParticleLayerProperties<SimpleParticleLayerProperties>;

    /// <summary>
    /// Layer handler for the simple particles. It uses time-based spawning and despawning logic.
    /// </summary>
    [LayerHandlerMeta(Name = "Particle", IsDefault = true)]
    [LogicOverrideIgnoreProperty(nameof(LayerHandlerProperties.StoredPrimaryColor))]
    public class SimpleParticleLayerHandler : ParticleLayerHandlerBase<SimpleParticle, SimpleParticleLayerProperties>, ILayerEditorSource {

        private double _nextSpawnInterval; // How many seconds until next set of particle spawns
        
        private static readonly LayerEditorDefinition Definition = new(
            new LayerEditorColumn(
                new LayerEditorPanel("Spawning",
                    LayerEditorField.For("Spawn Location", (SimpleParticleLayerProperties properties) => properties.SpawnLocation),
                    LayerEditorField.For("Color (over time)", (SimpleParticleLayerProperties properties) => properties.ParticleColorStops)
                        with { OverridePropertyName = nameof(SimpleParticleLayerProperties.ParticleBrush) },
                    LayerEditorField.For("Spawn Time Minimum", (SimpleParticleLayerProperties properties) => properties.MinSpawnTime)
                        with { Number = new(0, null, 0.1) { MaximumPath = nameof(SimpleParticleLayerProperties.MaxSpawnTime) } },
                    LayerEditorField.For("Spawn Time Maximum", (SimpleParticleLayerProperties properties) => properties.MaxSpawnTime)
                        with { Number = new(null, null, 0.1) { MinimumPath = nameof(SimpleParticleLayerProperties.MinSpawnTime) } },
                    LayerEditorField.For("Spawn Amount Minimum", (SimpleParticleLayerProperties properties) => properties.MinSpawnAmount)
                        with { Number = new(1, null, 1) { MaximumPath = nameof(SimpleParticleLayerProperties.MaxSpawnAmount) } },
                    LayerEditorField.For("Spawn Amount Maximum", (SimpleParticleLayerProperties properties) => properties.MaxSpawnAmount)
                        with { Number = new(null, null, 1) { MinimumPath = nameof(SimpleParticleLayerProperties.MinSpawnAmount) } },
                    LayerEditorField.For("Lifetime Minimum", (SimpleParticleLayerProperties properties) => properties.MinLifetime)
                        with { Number = new(null, null, 0.1) { MaximumPath = nameof(SimpleParticleLayerProperties.MaxLifetime) } },
                    LayerEditorField.For("Lifetime Maximum", (SimpleParticleLayerProperties properties) => properties.MaxLifetime)
                        with { Number = new(null, null, 0.1) { MinimumPath = nameof(SimpleParticleLayerProperties.MinLifetime) } }),
                LayerEditorField.For("Spawn Region", (SimpleParticleLayerProperties properties) => properties.StoredSequence)
                    with { RecordingTag = "ParticleSpawnRegion", CanvasOnly = true, VisibleWhen = new(nameof(SimpleParticleLayerProperties.SpawnLocation), ParticleSpawnLocations.Region) }),
            new LayerEditorColumn(
                new LayerEditorPanel("Motion",
                    LayerEditorField.For("Horizontal Velocity Minimum", (SimpleParticleLayerProperties properties) => properties.MinInitialVelocityX)
                        with { Number = new(null, null, 0.1) { MaximumPath = nameof(SimpleParticleLayerProperties.MaxInitialVelocityX) } },
                    LayerEditorField.For("Horizontal Velocity Maximum", (SimpleParticleLayerProperties properties) => properties.MaxInitialVelocityX)
                        with { Number = new(null, null, 0.1) { MinimumPath = nameof(SimpleParticleLayerProperties.MinInitialVelocityX) } },
                    LayerEditorField.For("Vertical Velocity Minimum", (SimpleParticleLayerProperties properties) => properties.MinInitialVelocityY)
                        with { Number = new(null, null, 0.1) { MaximumPath = nameof(SimpleParticleLayerProperties.MaxInitialVelocityY) } },
                    LayerEditorField.For("Vertical Velocity Maximum", (SimpleParticleLayerProperties properties) => properties.MaxInitialVelocityY)
                        with { Number = new(null, null, 0.1) { MinimumPath = nameof(SimpleParticleLayerProperties.MinInitialVelocityY) } },
                    LayerEditorField.For("Horizontal Acceleration", (SimpleParticleLayerProperties properties) => properties.AccelerationX)
                        with { Number = new(null, null, 0.1) },
                    LayerEditorField.For("Vertical Acceleration", (SimpleParticleLayerProperties properties) => properties.AccelerationY)
                        with { Number = new(null, null, 0.1) },
                    LayerEditorField.For("Horizontal Drag", (SimpleParticleLayerProperties properties) => properties.DragX)
                        with { Number = new(0, 1, null) { Slider = true } },
                    LayerEditorField.For("Vertical Drag", (SimpleParticleLayerProperties properties) => properties.DragY)
                        with { Number = new(0, 1, null) { Slider = true } }),
                new LayerEditorPanel("Size",
                    LayerEditorField.For("Initial Size Minimum", (SimpleParticleLayerProperties properties) => properties.MinSize)
                        with { Number = new(null, null, 1) { MaximumPath = nameof(SimpleParticleLayerProperties.MaxSize) } },
                    LayerEditorField.For("Initial Size Maximum", (SimpleParticleLayerProperties properties) => properties.MaxSize)
                        with { Number = new(null, null, 1) { MinimumPath = nameof(SimpleParticleLayerProperties.MinSize) } },
                    LayerEditorField.For("Size Change", (SimpleParticleLayerProperties properties) => properties.DeltaSize)
                        with { Number = new(null, null, 0.5) })),
            new LayerEditorColumn(
                new LayerEditorCustomSection("ParticlePreview")));

        public LayerEditorDefinition GetEditorDefinition() => Definition;

        protected override void SpawnParticles(double deltaTime)
        {
            if (!Properties.SpawningEnabled) return;
            _nextSpawnInterval -= deltaTime;

            if (_nextSpawnInterval >= 0) return;

            var count = Rnd.Next(Properties.MinSpawnAmount, Properties.MaxSpawnAmount + 1);
            for (var i = 0; i < count; i++)
                SpawnParticle();
            _nextSpawnInterval = RandomBetween(Properties.MinSpawnTime, Properties.MaxSpawnTime);
        }
    }

    /// <summary>
    /// Particle definition that handles "simple" particles. Simple particles are ones that just support velocity,
    /// acceleration and drag and whose alive state is determined by their life span.
    /// </summary>
    public sealed class SimpleParticle : IParticle<SimpleParticleLayerProperties> {

        private static readonly Random Rnd = new();

        private readonly SingleColorBrush _solidBrush = new(SimpleColor.Transparent);
        
        private PointF _position;

        private float PositionX
        {
            get => _position.X;
            set => _position.X = value;
        }

        private float PositionY
        {
            get => _position.Y;
            set => _position.Y = value;
        }
        private float VelocityX { get; set; }
        private float VelocityY { get; set; }
        private float Size { get; set; }
        private double Lifetime { get; set; }
        private double MaxLifetime { get; }

        /// <summary>
        /// When the particle is created, randomise it's position and velocity according to the properties and canvas size.
        /// </summary>
        public SimpleParticle(SimpleParticleLayerProperties properties) {
            var ar = properties.Sequence.GetAffectedRegion();
            MaxLifetime = (float)(Rnd.NextDouble() * (properties.MaxLifetime - properties.MinLifetime) + properties.MinLifetime);
            VelocityX = (float)(Rnd.NextDouble() * (properties.MaxInitialVelocityX - properties.MinInitialVelocityX) + properties.MinInitialVelocityX);
            VelocityY = (float)(Rnd.NextDouble() * (properties.MaxInitialVelocityY - properties.MinInitialVelocityY) + properties.MinInitialVelocityY);
            PositionX
                = properties.SpawnLocation == ParticleSpawnLocations.LeftEdge ? 0 // For left edge, X should start at 0
                : properties.SpawnLocation == ParticleSpawnLocations.RightEdge ? Effects.Canvas.Width // For right edge, X should start at maximum width
                : properties.SpawnLocation == ParticleSpawnLocations.Region ? ar.Left + (float)(Rnd.NextDouble() * ar.Width)// For region, randomly choose X in region
                : (float)(Rnd.NextDouble() * Effects.Canvas.Width); // For top, bottom or random, randomly choose an X value
            PositionY
                = properties.SpawnLocation == ParticleSpawnLocations.TopEdge ? 0 // For top edge, Y should start at 0
                : properties.SpawnLocation == ParticleSpawnLocations.BottomEdge ? Effects.Canvas.Height // For bottom edge, Y should start at maximum height
                : properties.SpawnLocation == ParticleSpawnLocations.Region ? ar.Top + (float)(Rnd.NextDouble() * ar.Height)// For region, randomly choose Y in region
                : (float)(Rnd.NextDouble() * Effects.Canvas.Height); // For left, right or random, randomly choose a Y value
            Size = (float)(Rnd.NextDouble() * (properties.MaxSize - properties.MinSize)) + properties.MinSize;
        }

        /// <summary>
        /// The particle's life is based on it's <see cref="Lifetime"/> and <see cref="MaxLifetime"/> properties.
        /// </summary>
        public bool IsAlive() => Lifetime < MaxLifetime;

        public void Render(GdiBitmap gfx, SimpleParticleLayerProperties properties) {
            var color = properties.ParticleColorStops.GetColorAt((float)(Lifetime / MaxLifetime));
            _solidBrush.Color = (SimpleColor)color;

            var s2 = Size / 2;
            var rectangleF = new RectangleF(PositionX - s2, PositionY - s2, Size, Size);
            gfx.FillEllipse(_solidBrush, rectangleF);
        }

        /// <summary>
        /// Update the velocity of the particle based on the acceleration and drag. Then, update the position based on the velocity.
        /// </summary>
        public void Update(double deltaTime, SimpleParticleLayerProperties properties) {
            Lifetime += deltaTime;
            VelocityX += (float)(properties.AccelerationX * deltaTime);
            VelocityY += (float)(properties.AccelerationY * deltaTime);
            VelocityX *= (float)Math.Pow(1 - properties.DragX, deltaTime); // By powering the drag to the deltaTime, we ensure that the results are fairly consistent over different time deltas.
            VelocityY *= (float)Math.Pow(1 - properties.DragY, deltaTime); // Doing it once over a second won't be 100% the same as doing it twice over a second if acceleration is present,
                                                                           // but it should be close enough that it won't be noticed under most cicrumstances
            PositionX += VelocityX;
            PositionY += VelocityY;
            Size += (float)(properties.DeltaSize * deltaTime);
        }

        public void Dispose()
        {
            _solidBrush.Dispose();
        }
    }


    /// <summary>
    /// An enum dictating possible spawn locations for the particles.
    /// </summary>
    public enum ParticleSpawnLocations {
        [Description("Top edge")] TopEdge,
        [Description("Right edge")] RightEdge,
        [Description("Bottom edge")] BottomEdge,
        [Description("Left edge")] LeftEdge,
        Region,
        Random
    }


    /// <summary>
    /// Class that holds some preset configurations for the ParticleLayerProperties class.
    /// </summary>
    public static class ParticleLayerPresets {
        public static ReadOnlyDictionary<string, Action<SimpleParticleLayerProperties>> Presets { get; } = new ReadOnlyDictionary<string, Action<SimpleParticleLayerProperties>>(
            new Dictionary<string, Action<SimpleParticleLayerProperties>> {
                { "Fire", p => {
                    p.SpawnLocation = ParticleSpawnLocations.BottomEdge;
                    p.ParticleColorStops = new ColorStopCollection {
                        { 0f, Color.Yellow },
                        { 0.6f, Color.FromArgb(128, Color.Red) },
                        { 1f, Color.FromArgb(0, Color.Black) }
                    };
                    p.MinSpawnTime = p.MaxSpawnTime = .05f;
                    p.MinSpawnAmount = 4; p.MaxSpawnAmount = 6;
                    p.MinLifetime = .5f; p.MaxLifetime = 2;
                    p.MinInitialVelocityX = p.MaxInitialVelocityX = 0;
                    p.MinInitialVelocityY = -1.3f; p.MaxInitialVelocityY = -0.8f;
                    p.AccelerationX = 0;
                    p.AccelerationY = 0.5f;
                    p.MinSize = 8; p.MaxSize = 12;
                    p.DeltaSize = -4;
                } },
                { "Matrix", p => {
                    p.SpawnLocation = ParticleSpawnLocations.TopEdge;
                    p.ParticleColorStops = new ColorStopCollection {
                        { 0f, Color.FromArgb(0,255,0) },
                        { 1f, Color.FromArgb(0,255,0) }
                    };
                    p.MinSpawnTime = .1f; p.MaxSpawnTime = .2f;
                    p.MinSpawnAmount = 1; p.MaxSpawnAmount = 2;
                    p.MinLifetime = p.MaxLifetime = 1;
                    p.MinInitialVelocityX = p.MaxInitialVelocityX = 0;
                    p.MinInitialVelocityY = p.MaxInitialVelocityY = 3;
                    p.AccelerationX = 0;
                    p.AccelerationY = 0;
                    p.MinSize = 6; p.MaxSize = 6;
                    p.DeltaSize = 0;
                } },
                { "Rain", p => {
                    p.SpawnLocation = ParticleSpawnLocations.TopEdge;
                    p.ParticleColorStops = new ColorStopCollection {
                        { 0f, Color.Cyan },
                        { 1f, Color.Cyan }
                    };
                    p.MinSpawnTime = .1f; p.MaxSpawnTime = .2f;
                    p.MinSpawnAmount = 1; p.MaxSpawnAmount = 2;
                    p.MinLifetime = p.MaxLifetime = 1;
                    p.MinInitialVelocityX = p.MaxInitialVelocityX = 0;
                    p.MinInitialVelocityY = p.MaxInitialVelocityY = 3;
                    p.AccelerationX = 0;
                    p.AccelerationY = 0;
                    p.MinSize = 2;
                    p.MaxSize = 4;
                    p.DeltaSize = 0;
                } }
            }
        );
    }
}
