// CLATR - CL Audio Tools for Unity
// Copyright (c) 2018-2026 Christopher Lane
// Licensed under the MIT License. See LICENSE at the repository root.

using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace CLATR
{
    /// <summary>
    /// Filters a stream of values: can clamp or block values outside a range, skip repeats, and curve the result. Used by triggers and modulators to clean up their input.
    /// </summary>
	[System.Serializable]
    public class ValueFilter
    {
		/// <summary>Creates a filter with an input range and Inspector slider range.</summary>
		/// <param name="inMin">Bottom of the input range.</param>
		/// <param name="inMax">Top of the input range.</param>
		/// <param name="visibleMin">Lowest value the Inspector range slider shows.</param>
		/// <param name="visibleMax">Highest value the Inspector range slider shows.</param>
		public ValueFilter(float inMin = 0f, float inMax = 1f, float visibleMin = 0f, float visibleMax = 5f)
		{
			inputMin = inMin;
            inputMax = inMax;
			displayMin = visibleMin;
			displayMax = visibleMax;
		}

        /// <summary>How values outside the input range are handled.</summary>
        public enum FilterStyle
        {
            /// <summary>Clamps values to the input range. Every value passes.</summary>
            Clamp,
            /// <summary>Blocks values outside the input range.</summary>
            Cull,
            /// <summary>Passes every value; the curve is still applied.</summary>
            Open,
            /// <summary>Blocks every value.</summary>
            Closed,
            /// <summary>Passes every value unchanged: no repeat filtering and no curve.</summary>
            Bypass
        };

        /// <summary>
        /// <para>The filter style.</para>
        /// <para>Clamp: values outside the input range are clamped to it.</para>
        /// <para>Cull: values outside the input range are blocked.</para>
        /// <para>Open: every value passes.</para>
        /// <para>Closed: no value passes.</para>
        /// <para>Bypass: every value passes unchanged.</para>
        /// </summary>
        public FilterStyle filterStyle;

        /// <summary>If true, a value (nearly) equal to the last value that passed is blocked.</summary>
        public bool filterRepeatedValues;      
        /// <summary>The curve applied to values within the input range.</summary>
        public enum Curve
        {
            /// <summary>No curve.</summary>
            Linear,
            /// <summary>Power curve with an exponent of 2.</summary>
            GentleExponential,
            /// <summary>Power curve with an exponent of 4.</summary>
            SteepExponential
        }
        /// <summary>
        /// The curve applied to values within the input range. Gentle uses an exponent of 2; Steep uses 4.
        /// </summary>
        public Curve curve;

        /// <summary>
        /// The minimum value of the filter range.
        /// </summary>
        public float inputMin;

		/// <summary>
        /// The maximum value of the filter range.
        /// </summary>
		public float inputMax = 5.0f;

		//ignore warning that these values are never assigned, as they are used only in the editor
		#pragma warning disable 0414
		[SerializeField]
		private float displayMin;
		[SerializeField]
		private float displayMax = 20.0f;
		[SerializeField]
		private bool showCustomRanges;
		#pragma warning restore 0414

        float lastValue;
        bool hasLastValue;
        
        
		/// <summary>Filters a value and applies the curve.</summary>
		/// <param name="value">The value to process. Changed in place when it is clamped or curved.</param>
		/// <returns>True if the value passed the filter.</returns>
		public bool ProcessInput(ref float value)
        {
            bool valuePassed = false;
            switch (filterStyle)
            {
                // Clamps the input, and always passes a value.
                case FilterStyle.Clamp:
                    float clampedValue = Mathf.Clamp(value, inputMin, inputMax);
                    value = clampedValue;
                    valuePassed = true;
                    break;
                // Only pass a value if it is within the specified range
                case FilterStyle.Cull:
                    valuePassed = (value < inputMin || value > inputMax) ? false : true;
                    break;
                // Totally open, no filtering occurs, but any output curve is still applied.
                case FilterStyle.Open:
                    valuePassed = true;
                    break;
                // Totally closed.
                case FilterStyle.Closed:
                    return false;
				case FilterStyle.Bypass:
					return true;
                default:
                    break;
            }
            //Only compare once a value has actually been seen; otherwise a first value of 0 would be treated as a repeat.
            if (filterRepeatedValues && hasLastValue && Mathf.Approximately(lastValue, value))
            {
                valuePassed = false;
            }

            if (valuePassed)
            {
                lastValue = value;
                hasLastValue = true;
            }

            switch (curve)
            {
                case Curve.Linear:
                    break;
                case Curve.GentleExponential:
                    value = CLMath.ApplyPowerCurveToRange(value, inputMin, inputMax, 2.0f);
                    break;
                case Curve.SteepExponential:
                    value = CLMath.ApplyPowerCurveToRange(value, inputMin, inputMax, 4.0f);
                    break;
            }

            return valuePassed;
        }

        /// <summary>
        /// Sets the input range of the filter.
        /// </summary>
        /// <param name="min">Minimum.</param>
        /// <param name="max">Max.</param>
        public void SetRange(float min, float max)
        {
            inputMin = min;
            inputMax = max;
        }
    }

    /// <summary>
    /// Like <see cref="ValueFilter"/>, but also maps passing values from the input range to an output range, along a choice of curves.
    /// </summary>
    [System.Serializable]
    public class ScaledValueFilter
    {
		/// <summary>Creates a filter with input and output ranges, and their Inspector slider ranges.</summary>
		/// <param name="inMin">Bottom of the input range.</param>
		/// <param name="inMax">Top of the input range.</param>
		/// <param name="outMin">Output value for inMin.</param>
		/// <param name="outMax">Output value for inMax.</param>
		/// <param name="visibleInMin">Lowest value the Inspector input slider shows.</param>
		/// <param name="visibleInMax">Highest value the Inspector input slider shows.</param>
		/// <param name="visibleOutMin">Lowest value the Inspector output slider shows.</param>
		/// <param name="visibleOutMax">Highest value the Inspector output slider shows.</param>
		public ScaledValueFilter(float inMin = 0f, float inMax = 1f, float outMin = 0f, float outMax = 1f, float visibleInMin = 0f, float visibleInMax = 1f, float visibleOutMin = 0f, float visibleOutMax = 1f)
		{
			inputMin = inMin;
			inputMax = inMax;
			outputMin = outMin;
			outputMax = outMax;
			displayInputMin = visibleInMin;
			displayInputMax = visibleInMax;
			displayOutputMin = visibleOutMin;
			displayOutputMax = visibleOutMax;
		}

        /// <summary>How values outside the input range are handled.</summary>
        public enum FilterStyle
        {
            /// <summary>Clamps values to the input range. Every value passes.</summary>
            Clamp,
            /// <summary>Blocks values outside the input range.</summary>
            Cull,
            /// <summary>Passes every value, still scaled.</summary>
            Open,
            /// <summary>Blocks every value.</summary>
            Closed,
            /// <summary>Passes every value unchanged: no repeat filtering, curve or scaling.</summary>
            Bypass
        };

        /// <summary>
        /// <para>The filter style.</para>
        /// <para>Clamp: values outside the input range are clamped to it.</para>
        /// <para>Cull: values outside the input range are blocked.</para>
        /// <para>Open: every value passes.</para>
        /// <para>Closed: no value passes.</para>
        /// <para>Bypass: every value passes unchanged.</para>
        /// </summary>
        public FilterStyle filterStyle;

        /// <summary>If true, a value (nearly) equal to the last value that passed is blocked.</summary>
        public bool filterRepeatedValues;
        /// <summary>The curve used to map the input range to the output range.</summary>
        public enum Curve
        {
            /// <summary>Straight mapping.</summary>
            Linear,
            /// <summary>Power curve with an exponent of 2: changes slowly at the bottom of the range.</summary>
            GentleExponential2,
            /// <summary>Power curve with an exponent of 4.</summary>
            ModerateExponential4,
			/// <summary>Power curve with an exponent of 10.</summary>
			SteepExponential10,
            /// <summary>Base-2 log curve: changes quickly at the bottom of the range.</summary>
            Log2,
            /// <summary>Base-10 log curve: steeper than Log2.</summary>
            Log10
        }

        /// <summary>The curve used to map the input range to the output range.</summary>
        public Curve curve;

		/// <summary>
        /// The minimum value of the filter input range.
        /// </summary>
        public float inputMin;

		/// <summary>
        /// The maximum value of the filter input range.
        /// </summary>
        public float inputMax = 5.0f;
        
		/// <summary>The output value for <see cref="inputMin"/>.</summary>
		public float outputMin;
        
		/// <summary>The output value for <see cref="inputMax"/>.</summary>
		public float outputMax = 1.0f;

        //ignore warning that these values are never assigned, as they are used only in the editor
		#pragma warning disable 0414
		[SerializeField]
		private float displayInputMin;
		[SerializeField]
		private float displayInputMax = 20.0f;
		[SerializeField]
		private float displayOutputMin;
		[SerializeField]
		private float displayOutputMax = 1.0f;      
		[SerializeField]
		private bool showCustomRanges;
		#pragma warning restore 0414
              
        float lastInputValue;
		float lastOutputValue;
        bool hasLastInputValue;

        /// <summary>Filters a value and, if it passes, maps it to the output range.</summary>
        /// <param name="value">The value to process. Replaced with the scaled value when it passes.</param>
        /// <returns>True if the value passed the filter.</returns>
        public bool ProcessInput(ref float value)
        {
            bool valuePassed = false;
            switch (filterStyle)
            {
                // Clamps the input, and always passes a value.
                case FilterStyle.Clamp:
                    float clampedValue = Mathf.Clamp(value, inputMin, inputMax);
                    value = clampedValue;
                    valuePassed = true;
                    break;
                // Only pass a value if it is within the specified range
                case FilterStyle.Cull:
                    valuePassed = (value < inputMin || value > inputMax) ? false : true;
                    break;
                // Totally open, no filtering occurs
                case FilterStyle.Open:
                    valuePassed = true;
                    break;
                // Totally closed.
                case FilterStyle.Closed:
                    valuePassed = false;
                    break;
				case FilterStyle.Bypass:
                    return true;
                default:
                    break;
            }
            //Only compare once a value has actually been seen; otherwise a first value of 0 would be treated as a repeat.
            if (filterRepeatedValues && hasLastInputValue && Mathf.Approximately(lastInputValue, value))
            {
                valuePassed = false;
            }

            if (valuePassed)
            {
                lastInputValue = value;
                hasLastInputValue = true;
                float scaledValue = 1.0f;
                switch (curve)
                {
                    case Curve.Linear:
                        scaledValue = CLMath.ScaleValue(value, inputMin, inputMax, outputMin, outputMax);
                        break;
                    case Curve.GentleExponential2:
                        scaledValue = CLMath.ScaleValue(value, inputMin, inputMax, outputMin, outputMax, 2.0f);
                        break;
					case Curve.ModerateExponential4:
                        scaledValue = CLMath.ScaleValue(value, inputMin, inputMax, outputMin, outputMax, 4.0f);
                        break;
                    case Curve.SteepExponential10:
                        scaledValue = CLMath.ScaleValue(value, inputMin, inputMax, outputMin, outputMax, 10.0f);
                        break;
					case Curve.Log2:
						scaledValue = ScaleValueWithLogCurve(value, 2f);
						break;
					case Curve.Log10:
                        scaledValue = ScaleValueWithLogCurve(value, 10f);
                        break;
                }

                value = scaledValue;
				lastOutputValue = value;
            }

            return valuePassed;
        }

        /// <summary>
		/// <para>Applies a logarithmic curve across the input range, then scales to the output range.</para>
		/// <para>The input is normalized to 0-1 before the curve is applied, so both ends of the input
		/// range map exactly to outputMin/outputMax - the same way the exponential curves preserve
		/// their range. Taking the log of the raw value instead would neither reach outputMax nor
		/// survive an input of zero (log(0) is negative infinity).</para>
        /// </summary>
        /// <returns>The curved, scaled value.</returns>
        /// <param name="value">Value to curve.</param>
        /// <param name="logBase">Base of the logarithm (2 or 10).</param>
		float ScaleValueWithLogCurve(float value, float logBase)
		{
			float normalized = Mathf.Clamp01(CLMath.ScaleValue(value, inputMin, inputMax, 0.0f, 1.0f));
			//Mapping 0-1 onto 1-base keeps the log argument >= 1, so the result stays within 0-1.
			float curvedValue = Mathf.Log(1.0f + (normalized * (logBase - 1.0f)), logBase);
			return CLMath.ScaleValue(curvedValue, 0.0f, 1.0f, outputMin, outputMax);
		}

        /// <summary>
        /// Sets the input range of the filter.
        /// </summary>
        /// <param name="min">Minimum.</param>
        /// <param name="max">Max.</param>
        public void SetInputRange(float min, float max)
        {
            inputMin = min;
            inputMax = max;
        }

        /// <summary>
        /// Sets the output range to scale values to.
        /// </summary>
        /// <param name="min">Minimum.</param>
        /// <param name="max">Max.</param>
        public void SetOutputRange(float min, float max)
        {
            outputMin = min;
            outputMax = max;
        }
  
        /// <summary>
        /// Sets the displayed range for input and output sliders.
        /// </summary>
        /// <param name="newDisplayInputMin">New display input minimum.</param>
        /// <param name="newDisplayInputMax">New display input max.</param>
        /// <param name="newDisplayOutputMin">New display output minimum.</param>
        /// <param name="newDisplayOutputMax">New display output max.</param>
		public void SetDisplayRange(float newDisplayInputMin = 0.0f, float newDisplayInputMax = 20.0f, float newDisplayOutputMin = 0.0f, float newDisplayOutputMax = 20.0f)
		{
			displayInputMin = newDisplayInputMin;
			displayInputMax = newDisplayInputMax;
			displayOutputMin = newDisplayOutputMin;
			displayOutputMax = newDisplayOutputMax;
		}

        /// <summary>The last value that passed the filter, after scaling.</summary>
        /// <returns>The last output value, or 0 if none has passed yet.</returns>
        public float GetLastOutputValue()
		{
			return lastOutputValue;
		}
    }
}