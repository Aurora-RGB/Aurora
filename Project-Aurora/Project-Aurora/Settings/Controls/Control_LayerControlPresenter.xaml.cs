using System;
using System.ComponentModel;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using AuroraRgb.EffectsEngine;
using AuroraRgb.Settings.Layers;
using AuroraRgb.Settings.Layers.Controls;

namespace AuroraRgb.Settings.Controls;

public partial class Control_LayerControlPresenter
{
    private readonly LayerEditorViewModel _viewModel = new();
    private int _editorRequest;

    public Layer? Layer
    {
        get => _viewModel.Layer;
        set
        {
            if (ReferenceEquals(value, _viewModel.Layer))
                return;

            var previousHandler = _viewModel.Handler;
            _viewModel.IsLoadingEditor = true;
            _viewModel.Layer = value;

            if (ReferenceEquals(previousHandler, _viewModel.Handler))
                _ = RefreshEditor();
        }
    }

    public Control_LayerControlPresenter()
    {
        InitializeComponent();
        DataContext = _viewModel;
        _viewModel.PropertyChanged += ViewModelPropertyChanged;
    }

    private void ViewModelPropertyChanged(object? sender, PropertyChangedEventArgs args)
    {
        if (args.PropertyName == nameof(LayerEditorViewModel.Handler))
            _ = RefreshEditor();
    }

    private async Task RefreshEditor()
    {
        var request = ++_editorRequest;
        _viewModel.IsLoadingEditor = true;
        if (CtrlLayerTypeConfig.Content is DefinedLayerEditor previousEditor)
            previousEditor.SetLayer(null);
        CtrlLayerTypeConfig.Content = null;
        try
        {
            if (_viewModel.Handler is not { } handler)
                return;

            var editor = await handler.Control;
            if (request != _editorRequest)
                return;

            if (editor is DefinedLayerEditor generatedEditor)
                generatedEditor.SetLayer(_viewModel.Layer);
            CtrlLayerTypeConfig.Content = editor;
            UpdateResourceHints(handler);
        }
        catch (Exception exception)
        {
            Global.logger.Error(exception, "Could not load layer settings");
            if (request == _editorRequest)
                CtrlLayerTypeConfig.Content = new TextBlock { Text = "Could not load layer settings." };
        }
        finally
        {
            if (request == _editorRequest)
                _viewModel.IsLoadingEditor = false;
        }
    }

    private void UpdateResourceHints(ILayerHandler handler)
    {
        var effectLayerType = handler.GetEffectLayerType();
        if (effectLayerType == typeof(NoRenderLayer))
        {
            PowerTooltip.Visibility = Visibility.Visible;
            PowerTooltip.Text = "🍃";
            PowerTooltip.CircleBackground = Brushes.Green;
            PowerTooltip.HintTooltip = "Non-rendering layer. Minimum background usage";
        }
        else if (effectLayerType == typeof(BitmapEffectLayer))
        {
            PowerTooltip.Visibility = Visibility.Visible;
            PowerTooltip.Text = "🍂";
            PowerTooltip.CircleBackground = Brushes.Chocolate;
            PowerTooltip.HintTooltip = "Rendering layer. Background usage may be high depending how often the visual changes";
        }
        else
        {
            PowerTooltip.Visibility = Visibility.Hidden;
        }

        HighUsageTooltip.Visibility = handler.HighResource() ? Visibility.Visible : Visibility.Hidden;
    }

    private void CmbLayerType_OnSelectionChanged(object? sender, SelectionChangedEventArgs args)
    {
        if (!IsLoaded || _viewModel.IsLoadingEditor || CmbLayerType.SelectedItem is not LayerHandlerMeta metadata
            || metadata.Type == _viewModel.HandlerType)
            return;

        if (_viewModel.ResetLayerCommand.CanExecute(metadata))
            _viewModel.ResetLayerCommand.Execute(metadata);
    }
}
