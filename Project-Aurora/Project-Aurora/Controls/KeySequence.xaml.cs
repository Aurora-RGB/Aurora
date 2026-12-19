using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using AuroraRgb.Settings;
using AuroraRgb.Utils;
using Common.Devices;

namespace AuroraRgb.Controls;

public partial class KeySequence
{
    public string Title
    {
        get;
        set
        {
            field = value;
            UpdateTitle(value);
        }
    } = "";

    public string RecordingTag { get; set; } = "";
    public ObservableCollection<DeviceKeys> List
    {
        get
        {
            if (Sequence == null)
                Sequence = new Settings.KeySequence();

            return Sequence.Keys;
        }
        set
        {
            if (Sequence == null)
                Sequence = new Settings.KeySequence(value.ToArray());
            else {
                Sequence.Keys = value;
            }
            SequenceKeysChange?.Invoke(this, EventArgs.Empty);
        }
    }
    private bool _allowListRefresh = true;

    #region Sequence Dependency Property
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Content)]
    public static readonly DependencyProperty SequenceProperty = DependencyProperty.Register(nameof(Sequence), typeof(Settings.KeySequence), typeof(UserControl), new PropertyMetadata(new Settings.KeySequence(), SequencePropertyChanged));

    public Settings.KeySequence Sequence {
        get => (Settings.KeySequence)GetValue(SequenceProperty);
        set => SetValue(SequenceProperty, value);
    }

    private static void SequencePropertyChanged(DependencyObject sender, DependencyPropertyChangedEventArgs e) {
        var source = (KeySequence)sender;
        if (e.NewValue is not Settings.KeySequence @new) {
            source.SetCurrentValue(SequenceProperty, new Settings.KeySequence());
            return;
        }

        // If the old sequence is a region, remove that region from the editor
        if (e.OldValue is Settings.KeySequence {Type: KeySequenceType.FreeForm} old)
            LayerEditor.RemoveKeySequenceElement(old.Freeform);

        // Handle the new sequence. If a region, this will add it to the editor
        source.sequence_updateToLayerEditor();

        // Manually update the keysequence list. Gross
        if (source._allowListRefresh) {
            source.keys_keysequence.Items.Clear();
            foreach (var key in @new.Keys)
                source.keys_keysequence.Items.Add(key);
        }

        // Manually update the "Use freestyle instead" checkbox state
        source.sequence_freestyle_checkbox.IsChecked = @new.Type == KeySequenceType.FreeForm;

        // Fire an event? Dunno if this is really neccessary but since it was already there I feel like I should keep it
        source.SequenceUpdated?.Invoke(source, new RoutedPropertyChangedEventArgs<Settings.KeySequence?>((Settings.KeySequence?)e.OldValue, source.Sequence));
    }
    #endregion

    public IEnumerable<DeviceKeys> SelectedItems => keys_keysequence.SelectedItems.Cast<DeviceKeys>();

    public bool FreestyleEnabled
    {
        get;
        set
        {
            field = value;
            sequence_freestyle_checkbox.IsEnabled = value;
            sequence_freestyle_checkbox.ToolTip = value ? null : "Freestyle has been disabled.";
        }
    }

    // Drawn freeform object bounds will only appear if this is true.
    public bool ShowOnCanvas
    {
        get;
        set
        {
            field = value;
            sequence_updateToLayerEditor();
        }
    } = true;
    /// <summary>Fired whenever the KeySequence object is changed or re-created. Does NOT trigger when keys are changed.</summary>
    public event RoutedPropertyChangedEventHandler<Settings.KeySequence?>? SequenceUpdated;
    /// <summary>Fired whenever keys are changed.</summary>
    public event EventHandler? SequenceKeysChange;
    public event SelectionChangedEventHandler? SelectionChanged;

    public KeySequence()
    {
        InitializeComponent();
        UpdateTitle(Title);
    }

    private void UpdateTitle(string value)
    {
        if (TitleText == null)
        {
            return;
        }
        if (string.IsNullOrWhiteSpace(value))
        {
            TitleText.Visibility = Visibility.Collapsed;
        }
        else
        {
            TitleText.Visibility = Visibility.Visible;
            TitleText.Text = value;
        }
    }

    private void sequence_remove_keys_Click(object? sender, RoutedEventArgs e)
    {
        if (UIUtils.ListBoxRemoveSelected(keys_keysequence))
        {
            _allowListRefresh = false;
            AddDeviceKeys();
            _allowListRefresh = true;
        }
    }

    private void sequence_up_keys_Click(object? sender, RoutedEventArgs e)
    {
        if (UIUtils.ListBoxMoveSelectedUp(keys_keysequence))
        {
            _allowListRefresh = false;
            AddDeviceKeys();
            _allowListRefresh = true;
        }
    }

    private void sequence_down_keys_Click(object? sender, RoutedEventArgs e)
    {
        if (UIUtils.ListBoxMoveSelectedDown(keys_keysequence))
        {
            _allowListRefresh = false;
            AddDeviceKeys();
            _allowListRefresh = true;
        }
    }

    private void btnReverseOrder_Click(object? sender, RoutedEventArgs e)
    {
        if (UIUtils.ListBoxReverseOrder(keys_keysequence))
        {
            _allowListRefresh = false;
            AddDeviceKeys();
            _allowListRefresh = true;
        }

    }

    private void sequence_record_keys_Click(object? sender, RoutedEventArgs e)
    {
        if (sender is not Button button) return;
        RecordKeySequence(RecordingTag, button, keys_keysequence);
        _allowListRefresh = false;
        AddDeviceKeys();
        _allowListRefresh = true;
    }

    private void AddDeviceKeys()
    {
        List.Clear();
        foreach (DeviceKeys key in keys_keysequence.Items)
        {
            List.Add(key);
        }
    }

    private void RecordKeySequence(string whoisrecording, Button button, ListBox sequence_listbox)
    {
        if (Global.key_recorder.IsRecording())
        {
            if (Global.key_recorder.GetRecordingType().Equals(whoisrecording))
            {
                Global.key_recorder.StopRecording();

                button.Content = "Assign Keys";

                var recordedKeys = Global.key_recorder.GetKeys();

                if (sequence_listbox.SelectedIndex > 0 && sequence_listbox.SelectedIndex < (sequence_listbox.Items.Count - 1))
                {
                    var insertpos = sequence_listbox.SelectedIndex;
                    foreach (var key in recordedKeys)
                    {
                        sequence_listbox.Items.Insert(insertpos, key);
                        insertpos++;
                    }
                }
                else
                {
                    foreach (var key in recordedKeys)
                        sequence_listbox.Items.Add(key);
                }

                Global.key_recorder.Reset();
            }
            else
            {
                MessageBox.Show("You are already recording a key sequence for " + Global.key_recorder.GetRecordingType());
            }
        }
        else
        {
            Global.key_recorder.StartRecording(whoisrecording);
            button.Content = "Stop Assigning";
        }
    }

    private void sequence_freestyle_checkbox_Checked(object? sender, RoutedEventArgs e)
    {
        var seq = Sequence;
        if (seq != null && sender is CheckBox { IsChecked: { } isChecked })
        {
            seq.Type = isChecked ? KeySequenceType.FreeForm : KeySequenceType.Sequence;
            sequence_updateToLayerEditor();
        }
    }

    private void sequence_updateToLayerEditor()
    {
        if (Sequence != null && IsInitialized && IsVisible && IsEnabled)
        {
            if (Sequence.Type == KeySequenceType.FreeForm && ShowOnCanvas)
            {
                Sequence.Freeform.ValuesChanged -= freeform_updated;
                Sequence.Freeform.ValuesChanged += freeform_updated;
                LayerEditor.AddKeySequenceElement(Sequence.Freeform, Color.FromRgb(255, 255, 255), Title);
            }
            else
            {
                Sequence.Freeform.ValuesChanged -= freeform_updated;
                LayerEditor.RemoveKeySequenceElement(Sequence.Freeform);
            }
        }
    }

    private void freeform_updated(object? sender, FreeFormChangedEventArgs eventArgs)
    {
        if(eventArgs.FreeForm != null)
        {
            Sequence.Freeform = eventArgs.FreeForm;

            SequenceUpdated?.Invoke(this, new RoutedPropertyChangedEventArgs<Settings.KeySequence?>(Sequence, Sequence));
        }
    }

    private void sequence_removeFromLayerEditor()
    {
        if (Sequence != null && IsInitialized)
        {
            if (Sequence.Type == KeySequenceType.FreeForm)
            {
                Sequence.Freeform.ValuesChanged -= freeform_updated;
                LayerEditor.RemoveKeySequenceElement(Sequence.Freeform);
            }
        }
    }

    private void UserControl_Loaded(object? sender, RoutedEventArgs e)
    {
        sequence_updateToLayerEditor();
    }

    private void UserControl_Unloaded(object? sender, RoutedEventArgs e)
    {
        sequence_removeFromLayerEditor();
    }

    private void UserControl_IsEnabledChanged(object? sender, DependencyPropertyChangedEventArgs e)
    {
        if (e.NewValue is not bool newValue) return;
        keys_keysequence.IsEnabled = newValue;
        sequence_record.IsEnabled = newValue;
        sequence_up.IsEnabled = newValue;
        sequence_down.IsEnabled = newValue;
        sequence_remove.IsEnabled = newValue;
        sequence_freestyle_checkbox.IsEnabled = newValue;
        //this.sequence_freestyle_checkbox.IsEnabled = (bool)e.NewValue && FreestyleEnabled;

        if (newValue)
            sequence_updateToLayerEditor();
        else
            sequence_removeFromLayerEditor();
    }

    private void keys_keysequence_SelectionChanged(object? sender, SelectionChangedEventArgs e)
    {
        if(keys_keysequence.SelectedItems.Count <= 1)
        {
            sequence_up.IsEnabled = IsEnabled && true;
            sequence_down.IsEnabled = IsEnabled && true;
        }
        else
        {
            sequence_up.IsEnabled = IsEnabled && false;
            sequence_down.IsEnabled = IsEnabled && false;
        }

        // Bubble the selection changed event
        SelectionChanged?.Invoke(this, e);
    }

    private void UserControl_IsVisibleChanged(object? sender, DependencyPropertyChangedEventArgs e)
    {
        if (e.NewValue is bool)
        {
            if ((bool)e.NewValue)
            {
                sequence_updateToLayerEditor();
                if (Sequence != null)
                {
                    //this.keys_keysequence.InvalidateVisual();
                    keys_keysequence.Items.Clear();
                    foreach (var key in Sequence.Keys)
                        keys_keysequence.Items.Add(key);
                }
            }
            else
                sequence_removeFromLayerEditor();
        }
                
    }
}