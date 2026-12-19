/*****************   NCore Softwares Pvt. Ltd., India   **************************

   ColorBox

   Copyright (C) 2013 NCore Softwares Pvt. Ltd.

   This program is provided to you under the terms of the Microsoft Public
   License (Ms-PL) as published at http://colorbox.codeplex.com/license

***********************************************************************************/

using System.Windows.Controls;
using System.Windows.Input;

namespace ColorBox.Implementation;

internal class GradientStopAdder : Button
{
    protected override void OnPreviewMouseLeftButtonDown(MouseButtonEventArgs e)
    {
        base.OnPreviewMouseLeftButtonDown(e);

        if (ActualWidth > 0 && TemplatedParent is ColorBox picker)
            picker.Editor.InsertStop(e.GetPosition(this).X / ActualWidth);
    }
}
