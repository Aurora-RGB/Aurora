using System;
using System.Linq;
using System.Windows;
using System.Windows.Controls;

namespace AuroraRgb.Settings.Layers.Controls
{
    /// <summary>
    /// Editor for wrapper key cloning.
    /// </summary>
    public partial class Control_WrapperLightsLayer : UserControl
    {
        private bool settingsset = false;

        public Control_WrapperLightsLayer()
        {
            InitializeComponent();
        }

        public Control_WrapperLightsLayer(WrapperLightsLayerHandler datacontext) : this()
        {
            this.DataContext = datacontext;
        }

        private WrapperLightsLayerHandler Context => DataContext as WrapperLightsLayerHandler;

        public void SetSettings()
        {
            if(this.DataContext is WrapperLightsLayerHandler && !settingsset)
            {
                CloneSourceKS.Sequence = new KeySequence(Context.Properties.CloningMap.Keys.ToArray());
                settingsset = true;
            }
        }

        private void UserControl_Loaded(object? sender, RoutedEventArgs e)
        {
            SetSettings();
            this.Loaded -= UserControl_Loaded;
        }

        private void CloneSourceKS_SequenceKeysChange(object? sender, EventArgs e) {
            // If any items ARE in the clone map but NOT in the sequence, remove them
            // We dont need to worry about adding items to the clone map since CloneDestKS_SequenceUpdated takes care of that
            var toRemove = Context.Properties.CloningMap.Keys.Where(key => !CloneSourceKS.Sequence.Keys.Contains(key)).ToList();
            foreach (var key in toRemove)
                Context.Properties.CloningMap.Remove(key);
        }

        private void CloneDestKS_SequenceKeysChange(object? sender, EventArgs e) {
            // Adds or updates the sequnce in the cloning map at the source key
            if (CloneSourceKS.SelectedItems.Count() == 1)
                Context.Properties.CloningMap[CloneSourceKS.SelectedItems.First()] = CloneDestKS.Sequence;
        }

        private void CloneSourceKS_SelectionChanged(object? sender, SelectionChangedEventArgs e) {
            int selectedCount = CloneSourceKS.SelectedItems.Count();
            // The destination can only be edited for one source at a time
            CloneDestKS.IsEnabled = selectedCount == 1;

            // Set the destination sequence to be the sequence from the cloning map if a sequence for the source key exists
            CloneDestKS.Sequence = selectedCount == 1 && Context.Properties.CloningMap.ContainsKey(CloneSourceKS.SelectedItems.First())
                ? Context.Properties.CloningMap[CloneSourceKS.SelectedItems.First()]
                : null;
        }
    }
}
