using System.Drawing.Imaging;
using System.IO;
using System.Windows;
using System.Windows.Media.Imaging;
using System.Windows.Threading;
using AuroraRgb.Bitmaps.GdiPlus;
using AuroraRgb.Settings.Layers;

namespace AuroraRgb.Controls;

/// <summary>
/// A control that is capable of rendering the preview of any layer that correctly implements <see cref="INotifyRender"/>.
/// </summary>
public partial class Control_LayerPreview
{
    private INotifyRender? _targetLayer;

    public Control_LayerPreview() {
        InitializeComponent();
        DataContextChanged += OnTargetLayerChanged;
    }

    private void OnTargetLayerChanged(object sender, DependencyPropertyChangedEventArgs e)
    {
        if (IsLoaded)
            SetTargetLayer(e.NewValue as INotifyRender);
    }

    private void UserControl_Loaded(object? sender, RoutedEventArgs e) => SetTargetLayer(DataContext as INotifyRender);

    private void UserControl_Unloaded(object? sender, RoutedEventArgs e) => SetTargetLayer(null);

    private void SetTargetLayer(INotifyRender? layer)
    {
        if (ReferenceEquals(_targetLayer, layer))
            return;

        if (_targetLayer != null)
            _targetLayer.LayerRender -= RenderLayerPreview;

        _targetLayer = layer;
        imagePreview.Source = null;
        if (layer != null)
            layer.LayerRender += RenderLayerPreview;
    }

    // Take the bitmap from the layer and transform it into a format that can be used by WPF
    private void RenderLayerPreview(object? sender, GdiBitmap bitmap)
    {
        Dispatcher.Invoke(() =>
        {
            using var ms = new MemoryStream();
            bitmap.Bitmap.Save(ms, ImageFormat.Png);
            ms.Position = 0;
            var bitmapImg = new BitmapImage();
            bitmapImg.BeginInit();
            bitmapImg.StreamSource = ms;
            bitmapImg.CacheOption = BitmapCacheOption.OnLoad;
            bitmapImg.EndInit();
            imagePreview.Source = bitmapImg;
        }, DispatcherPriority.Loaded);
    }
}
