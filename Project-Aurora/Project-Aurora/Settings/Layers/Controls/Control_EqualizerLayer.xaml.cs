using System;
using System.Drawing.Imaging;
using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Threading;
using AuroraRgb.Bitmaps.GdiPlus;
using AuroraRgb.EffectsEngine;
using AuroraRgb.Modules.AudioCapture;
using Image = System.Windows.Controls.Image;
using MessageBox = System.Windows.MessageBox;

namespace AuroraRgb.Settings.Layers.Controls;

/// <summary>
/// Interaction logic for Control_EqualizerLayer.xaml
/// </summary>
public partial class ControlEqualizerLayer
{
    private Window? _previewWindow;
    private readonly Image _previewImage = new();
    private static bool _previewWindowOpen;

    public ControlEqualizerLayer()
    {
        InitializeComponent();
    }

    public ControlEqualizerLayer(EqualizerLayerHandler dataContext)
    {
        InitializeComponent();

        DataContext = dataContext;
    }

    private void UserControl_Loaded(object? sender, RoutedEventArgs e)
    {
        lstbx_frequencies.ItemsSource = ((EqualizerLayerHandler)DataContext).Properties.Frequencies;
        SetDeviceComboBoxSource();

        Loaded -= UserControl_Loaded;
    }

    private void btn_AddFreq_Click(object? sender, RoutedEventArgs e)
    {
        if (!float.TryParse(txtBox_newFreqValue.Text, out var value))
        {
            MessageBox.Show("Entered value is not a number!");
            return;
        }

        if (value is < 0.0f or > 20000.0f)
        {
            MessageBox.Show("Frequency must be in-between 0 Hz and 20000 Hz");
            return;
        }

        ((EqualizerLayerHandler)DataContext).Properties.Frequencies.Add(value);

        lstbx_frequencies.Items.Refresh();
    }

    private void btn_DeleteFreq_Click(object? sender, RoutedEventArgs e)
    {
        if (lstbx_frequencies.SelectedItem == null) return;
        ((EqualizerLayerHandler)DataContext).Properties.Frequencies.Remove((float)lstbx_frequencies.SelectedItem);

        lstbx_frequencies.Items.Refresh();
    }

    private void btn_ShowPreviewWindow_Click(object? sender, RoutedEventArgs e)
    {
        if(_previewWindow == null)
        {
            if(_previewWindowOpen)
            {
                MessageBox.Show("Equalizer preview already open for another layer.\r\nPlease close it.");
                return;
            }

            _previewWindow = new Window();
            _previewWindow.Closed += Preview_window_Closed;
            _previewWindow.ResizeMode = ResizeMode.NoResize;
            _previewWindow.SizeToContent = SizeToContent.WidthAndHeight;

            _previewWindow.Title = "Equalizer preview";
            _previewWindow.Background = new SolidColorBrush(Color.FromArgb(255, 0, 0, 0));
            ((EqualizerLayerHandler)DataContext).NewLayerRender += Control_EqualizerLayer_NewLayerRender;

            _previewImage.SnapsToDevicePixels = true;
            _previewImage.HorizontalAlignment = HorizontalAlignment.Stretch;
            _previewImage.VerticalAlignment = VerticalAlignment.Stretch;
            _previewImage.MinWidth = Effects.Canvas.Width;
            _previewImage.MinHeight = Effects.Canvas.Height;
            _previewImage.Width = Effects.Canvas.Width * 4;
            _previewImage.Height = Effects.Canvas.Height * 4;

            _previewWindow.Content = _previewImage;

            _previewWindow.UpdateLayout();
            _previewWindow.Show();
        }
        else
        {
            _previewWindow.BringIntoView();
        }

        _previewWindowOpen = true;
    }

    private void Preview_window_Closed(object? sender, EventArgs e)
    {
        _previewWindow = null;
        ((EqualizerLayerHandler)DataContext).NewLayerRender -= Control_EqualizerLayer_NewLayerRender;
        _previewWindowOpen = false;
    }

    private void Control_EqualizerLayer_NewLayerRender(GdiBitmap bitmap)
    {
        try
        {
            Dispatcher.Invoke(
                () =>
                {
                    using var memory = new MemoryStream();
                    bitmap.Bitmap.Save(memory, ImageFormat.Png);
                    memory.Position = 0;
                    var bitmapImage = new BitmapImage();
                    bitmapImage.BeginInit();
                    bitmapImage.StreamSource = memory;
                    bitmapImage.CacheOption = BitmapCacheOption.OnLoad;
                    bitmapImage.EndInit();

                    _previewImage.Source = bitmapImage;
                }, DispatcherPriority.Render);
        }
        catch (Exception ex)
        {
            Global.logger.Warning(ex, "Error in equalizer layer render");
        }
    }

    private void InputOutput_OnSelectionChanged(object? sender, SelectionChangedEventArgs e)
    {
        if (!IsLoaded || InputOutputComboBox.SelectedValue is not DeviceFlow deviceFlow)
        {
            return;
        }

        var layerHandler = (EqualizerLayerHandler)DataContext;
        layerHandler.Properties.DeviceFlow = deviceFlow;

        SetDeviceComboBoxSource();
    }

    private void SetDeviceComboBoxSource()
    {
        switch (InputOutputComboBox.SelectedValue)
        {
            case DeviceFlow.Input:
                DeviceComboBox.ItemsSource = AudioDevices.RecordingDevices;
                break;
            case DeviceFlow.Output:
                DeviceComboBox.ItemsSource = AudioDevices.PlaybackDevices;
                break;
        }
    }


}
