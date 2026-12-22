// CLATR - CL Audio Tools for Unity
// Copyright (c) 2018-2026 Christopher Lane
// Licensed under the MIT License. See LICENSE at the repository root.

using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace CLATR
{
	/// <summary>
	/// A modulation source: a value that other components read, with an event raised when it changes.
	/// </summary>
	public abstract class CLATRModulator<T>
	{
		/// <summary>Signature of <see cref="OnValueChanged"/>.</summary>
		public delegate void ValueChanged();
        /// <summary>
        /// Event that is raised when this modulator's value is changed.
        /// </summary>
        public event ValueChanged OnValueChanged;

        /// <summary>
        /// Gets the current value of the modulator.
        /// </summary>
        /// <returns>The current value.</returns>
		public abstract T GetValue();

        /// <summary>
        /// Sets the value of the modulator.
        /// </summary>
        /// <param name="newValue">The new value.</param>
		public abstract void SetValue(T newValue);
        
		/// <summary>Raises <see cref="OnValueChanged"/>. Subclasses call this when the value changes.</summary>
		protected void RaiseValueChangedEvent()
		{
			if (OnValueChanged != null)
			{
				OnValueChanged();
			}
		}
	}

	/// <summary>
	/// A float modulation source. Starts at 1 (no change), since destinations multiply their modulators together.
	/// </summary>
	public class FloatModulator : CLATRModulator<float>
	{        
		float value = 1.0f;
             
        /// <summary>
        /// Gets the current value of the modulator.
        /// </summary>
        /// <returns>The current value.</returns>
		public override float GetValue()
		{
			return value;
		}

        /// <summary>
		/// <para>Sets the value of the modulator.</para>      
		/// <para>Ignores repeated values.</para>
		/// <para>This method also raises the ValueChanged event, alerting downstream receivers it has changed.</para>
		/// </summary>
        /// <param name="newValue">New value.</param>
		public override void SetValue(float newValue)
		{
			if (!Mathf.Approximately(value, newValue))
			{
				value = newValue;
				RaiseValueChangedEvent();
			}
		}
	}

	/// <summary>
	/// Combines any number of float modulators into one value by multiplying them together. The product is cached and only recalculated after a modulator changes.
	/// </summary>
	public class FloatModulationDestination
	{      
		float currentModulationAmount;
		List<CLATRModulator<float>> modulators;
		bool isDirty;

        /// <summary>
        /// Initializes a new instance of the <see cref="T:CLATR.FloatModulationDestination"/> class.
        /// </summary>
		public FloatModulationDestination()
		{
			modulators = new List<CLATRModulator<float>>();
		}
        
        /// <summary>
		/// <para>Adds the modulator to the list of modulator sources.</para>      
		/// <para>Also subscribes the destination to the OnValueChanged event from a modulation source.</para>
		/// </summary>
        /// <param name="modulator">The Modulator to add.</param>
		public void AddModulator(CLATRModulator<float> modulator)
		{
			if (!modulators.Contains(modulator))
			{
				modulators.Add(modulator);	
				modulator.OnValueChanged += SetDirty;
				SetDirty();
			}
		}

        /// <summary>
        /// Removes the modulator from the list of modulator sources.
        /// </summary>
        /// <param name="modulator">The Modulator to remove.</param>
		public void RemoveModulator(CLATRModulator<float> modulator)
		{
			bool modulatorRemoved = modulators.Remove(modulator);
			if (modulatorRemoved)
			{
				modulator.OnValueChanged -= SetDirty;
				SetDirty();
			}
		}

        /// <summary>
		/// <para>Gets the current total amount of modulation, accounting for all registered modulation sources.</para>
		/// <para>Automatically updates the current modulation amount if any sources have changed.</para>
		/// </summary>
        /// <returns>The current modulation amount. Returns 1.0f if no sources are found.</returns>
		public float GetModulation()
		{
			if (modulators.Count == 0)
			{
				return 1.0f;
			}
            
			if (isDirty)
			{
				UpdateModulationAmount();
			}
			return currentModulationAmount;
		}
        
		void UpdateModulationAmount()
		{
			currentModulationAmount = 1.0f;
			foreach (CLATRModulator<float> modulator in modulators)
			{
				currentModulationAmount *= modulator.GetValue();
			}
			isDirty = false;
		}

		void SetDirty()
		{
			isDirty = true;
		}
	}   
}