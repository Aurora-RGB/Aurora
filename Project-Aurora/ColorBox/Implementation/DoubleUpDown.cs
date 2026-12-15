/*****************   NCore Softwares Pvt. Ltd., India   **************************

   ColorBox

   Copyright (C) 2013 NCore Softwares Pvt. Ltd.

   This program is provided to you under the terms of the Microsoft Public
   License (Ms-PL) as published at http://colorbox.codeplex.com/license

***********************************************************************************/

using System;
using System.Globalization;
using System.Windows;

namespace ColorBox.Implementation
{
    class DoubleUpDown : UpDownBase
    {
        protected delegate double FromText(string s, NumberStyles style, IFormatProvider? provider);
        protected delegate double FromDecimal(decimal d);

        private readonly FromText _fromText;
        private readonly FromDecimal _fromDecimal;
        private readonly Func<double, double, bool> _fromLowerThan;
        private readonly Func<double, double, bool> _fromGreaterThan;

        protected DoubleUpDown(FromText fromText, FromDecimal fromDecimal, Func<double, double, bool> fromLowerThan, Func<double, double, bool> fromGreaterThan)
        {
            _fromText = fromText;
            _fromDecimal = fromDecimal;
            _fromLowerThan = fromLowerThan;
            _fromGreaterThan = fromGreaterThan;
        }

        protected static void UpdateMetadata(Type type, double? increment, double? minValue, double? maxValue)
        {
            DefaultStyleKeyProperty.OverrideMetadata(type, new FrameworkPropertyMetadata(type));
            IncrementProperty.OverrideMetadata(type, new FrameworkPropertyMetadata(increment));
            MaximumProperty.OverrideMetadata(type, new FrameworkPropertyMetadata(maxValue));
            MinimumProperty.OverrideMetadata(type, new FrameworkPropertyMetadata(minValue));
        }

        private bool IsLowerThan(double? value1, double? value2)
        {
            if (value1 == null || value2 == null)
                return false;

            return _fromLowerThan(value1.Value, value2.Value);
        }

        private bool IsGreaterThan(double? value1, double? value2)
        {
            if (value1 == null || value2 == null)
                return false;

            return _fromGreaterThan(value1.Value, value2.Value);
        }

        private void Spin(bool increase)
        {
            if (Value is not { } value)
            {
                Value = CoerceValueMinMax(DefaultValue.GetValueOrDefault());
            }
            else if (Increment is { } increment)
            {
                Value = CoerceValueMinMax(increase ? value + increment : value - increment);
            }
        }

        private double CoerceValueMinMax(double value)
        {
            if (IsLowerThan(value, Minimum))
                return Minimum;
            if (IsGreaterThan(value, Maximum))
                return Maximum;
            return value;
        }

        private void ValidateDefaultMinMax(double? value)
        {           
            if (Equals(value, DefaultValue))
                return;

            if (IsLowerThan(value, Minimum))
                throw new ArgumentOutOfRangeException(nameof(value), string.Format(CultureInfo.CurrentCulture, "Value must be greater than MinValue of {0}", Minimum));
            if (IsGreaterThan(value, Maximum))
                throw new ArgumentOutOfRangeException(nameof(value), string.Format(CultureInfo.CurrentCulture, "Value must be less than MaxValue of {0}", Maximum));
        }

        #region Base Class Overrides

        protected override void OnIncrement() => Spin(increase: true);

        protected override void OnDecrement() => Spin(increase: false);

        protected override string ConvertValueToText()
        {
            return Value?.ToString(FormatString, CultureInfo) ?? string.Empty;
        }

        protected override double? ConvertTextToValue(string text)
        {
            double? result = 0;

            if (string.IsNullOrEmpty(text))
                return result;

            var currentValueText = ConvertValueToText();
            if (Equals(currentValueText, text))
                return Value;
    
            result = FormatString?.Contains('P') == true
              ? _fromDecimal(ParsePercent(text, CultureInfo))
              : _fromText(text, ParsingNumberStyle, CultureInfo);

            ValidateDefaultMinMax(result);

            return result;
        }

        protected override void SetValidSpinDirection()
        {
            var validDirections = ValidSpinDirections.None;
            
            if ((Increment != null) && !IsReadOnly)
            {
                if (IsLowerThan(Value, Maximum) || !Value.HasValue)
                    validDirections |= ValidSpinDirections.Increase;

                if (IsGreaterThan(Value, Minimum) || !Value.HasValue)
                    validDirections |= ValidSpinDirections.Decrease;
            }

            if (Spinner != null)
                Spinner.ValidSpinDirection = validDirections;
        }

        #endregion

        #region Constructors

        static DoubleUpDown()
        {
            UpdateMetadata(typeof(DoubleUpDown), 1d, double.NegativeInfinity, double.PositiveInfinity);
        }

        public DoubleUpDown()
            : this(double.Parse, decimal.ToDouble, (v1, v2) => v1 < v2, (v1, v2) => v1 > v2)
        {

        }

        #endregion       
    }
}
