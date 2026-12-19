using System;
using System.Windows;
using System.Windows.Controls;
using AuroraRgb.Modules.Icue;

namespace AuroraRgb.Settings.Controls.Wrappers;

public partial class Control_IcueGameVariables
{
    private IcueGsiStateStore? _gameStorage;
    
    public Control_IcueGameVariables()
    {
        InitializeComponent();
    }

    private void OnGameStorageChanged(object sender, DependencyPropertyChangedEventArgs e)
    {
        if (IsLoaded)
            SetGameStorage(e.NewValue as IcueGsiStateStore);
    }

    private void OnLoaded(object sender, RoutedEventArgs e)
    {
        SetGameStorage(DataContext as IcueGsiStateStore);
    }

    private void Control_IcueGameVariables_OnUnloaded(object? sender, RoutedEventArgs e)
    {
        SetGameStorage(null);
    }

    private void SetGameStorage(IcueGsiStateStore? store)
    {
        if (_gameStorage is not null)
            _gameStorage.StateChanged -= GameStorageOnStateChanged;

        _gameStorage = store;
        if (store != null)
            store.StateChanged += GameStorageOnStateChanged;

        RefreshLists();
    }

    private void GameStorageOnStateChanged(object? sender, EventArgs e)
    {
        Dispatcher.Invoke(RefreshLists);
    }

    private void RefreshLists()
    {
        if (_gameStorage is null) { ClearLists(); return; }

        StatesList.Children.Clear();
        foreach (var state in _gameStorage.States)
            StatesList.Children.Add(new TextBlock { Text = state });

        EventsList.Children.Clear();
        foreach (var ev in _gameStorage.Events)
            EventsList.Children.Add(new TextBlock { Text = ev });
    }

    private void ClearLists()
    {
        StatesList.Children.Clear();
        EventsList.Children.Clear();
    }
}
