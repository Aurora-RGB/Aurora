/*****************   NCore Softwares Pvt. Ltd., India   **************************

   ColorBox

   Copyright (C) 2013 NCore Softwares Pvt. Ltd.

   This program is provided to you under the terms of the Microsoft Public
   License (Ms-PL) as published at http://colorbox.codeplex.com/license

***********************************************************************************/

using System;

namespace ColorBox.Utils
{
    internal delegate void InputValidationErrorEventHandler(object? sender, InputValidationErrorEventArgs e);

    internal class InputValidationErrorEventArgs : EventArgs
    {
        public InputValidationErrorEventArgs(Exception e)
        {
            Exception = e;
        }

        public Exception Exception { get; }
        public bool ThrowException { get; set; }
    }

    internal interface IValidateInput
    {
        event InputValidationErrorEventHandler? InputValidationError;
        bool CommitInput();
    }
}
