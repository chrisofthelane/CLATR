// CLATR - CL Audio Tools for Unity
// Copyright (c) 2018-2026 Christopher Lane
// Licensed under the MIT License. See LICENSE at the repository root.

using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace CLATR
{
	[System.Serializable]
    public class ValueFilter
    {
		public ValueFilter(float inMin = 0f, float inMax = 1f, float visibleMin = 0f, float visibleMax = 5f)
		{
			inputMin = inMin;
            inputMax = inMax;
			displayMin = visibleMin;
			displayMax = visibleMax;
		}

        public enum FilterStyle
        {
            Clamp,
            Cull,
            Open,
            Closed,
            Bypass
        };

        /// <summary>
		/// <para>The filter style.</para>
		/// <para>Clamp: values above or below the input range use the min or max values of the range.</para>
		/// <para>Cull: Ignore values above or below the input range</para>
		/// <para>Open: Allow all values.</para>
		/// <para>Closed: Allow no values (filter blocks all messages when closed)</para>
        /// </summary>
        public FilterStyle filterStyle;

        /// <summary>
        /// Whether to ignore repeated values.
        /// </summary>
        public bool filterRepeatedValues;      
        public enum Curve
        {
            Linear,
            GentleExponential,
            SteepExponential
        }
        /// <summary>
		/// <para>How much to curve the output of the filter.</para>
		/// <para>Gentle uses an exponential power of 2.0. Steep uses an exponential power of 4.0.</para>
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
        
        
        /// <summary>
		/// Filter/modify the value by reference, and return a bool of whether the value passes the filter.
        /// </summary>
        /// <returns><c>true</c>, if input passed the filter, <c>false</c> otherwise.</returns>
        /// <param name="value">Value to process</param>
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

    [System.Serializable]
    public class ScaledValueFilter
    {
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

        public enum FilterStyle
        {
            Clamp,
            Cull,
            Open,
            Closed,
            Bypass
        };

		/// <summary>
        /// <para>The filter style.</para>
        /// <para>Clamp: values above or below the input range use the min or max values of the range.</para>
        /// <para>Cull: Ignore values above or below the input range</para>
        /// <para>Open: Allow all values.</para>
        /// <para>Closed: Allow no values (filter blocks all messages when closed)</para>
        /// </summary>
        public FilterStyle filterStyle;

		/// <summary>
        /// Whether to ignore repeated values.
        /// </summary>
        public bool filterRepeatedValues;
        public enum Curve
        {
            Linear,
            GentleExponential2,
            ModerateExponential4,
			SteepExponential10,
            Log2,
            Log10
        }

		/// <summary>
        /// <para>How much to curve the output of the filter.</para>
        /// <para>Gentle uses an exponential power of 2.0. Steep uses an exponential power of 4.0.</para>
        /// </summary>
        public Curve curve;

		/// <summary>
        /// The minimum value of the filter input range.
        /// </summary>
        public float inputMin;

		/// <summary>
        /// The maximum value of the filter input range.
        /// </summary>
        public float inputMax = 5.0f;
        
		/// <summary>
        /// The maximum scaled value of the filter output range.
        /// </summary>
		public float outputMin;
        
		/// <summary>
        /// The minimum scaled value of the filter output range.
        /// </summary>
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

       	/// <summary>
        /// Filter/modify the value by reference, scale it by the current scaling factors, and return a bool of whether the value passes the filter.
        /// </summary>
        /// <returns><c>true</c>, if input passed the filter, <c>false</c> otherwise.</returns>
        /// <param name="value">Value to process</param>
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

        public float GetLastOutputValue()
		{
			return lastOutputValue;
		}
    }
}