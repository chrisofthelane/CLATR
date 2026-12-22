// CLATR - CL Audio Tools for Unity
// Copyright (c) 2018-2026 Christopher Lane
// Licensed under the MIT License. See LICENSE at the repository root.

using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace CLATR
{
	/// <summary>
	/// Starts an <see cref="EnvelopeToSamplerMods"/> envelope when a float value rises above a threshold, and (unless one-shot) stops it when the value falls back below the reset threshold.
	/// </summary>
	[AddComponentMenu("CLATR/Triggers/Trigger Envelope Sampler Mods By Float")]
	public class TriggerEnvelopeSamplerModsByFloat : MonoBehaviour
	{
		/// <summary>
        /// Text area where notes about the specific instance's implementation. 
        /// It's helpful in a modular system like this to leave notes about what a specific component is being used for.
        /// </summary>
        [SerializeField]
        [TextArea]
        private string implementationNotes;

		[SerializeField]
		private EnvelopeToSamplerMods envelopeToSamplerMods;
		[SerializeField]
		private FloatReference floatTrigger;

		/// <summary>
        /// <para>Whether to trigger envelope as oneshots.</para>
        /// <para>If false, envelope will stop when the value drops below the reset threshold.</para>
        /// </summary>
        public bool oneshot;

        /// <summary>
        /// The minimum value to trigger playing the sampler.
        /// </summary>
		[Range(0.0f, 20.0f)]
		public float startThreshold = 3.0f;
        
		/// <summary>
        /// The minimum playtime of a sound when triggered.
        /// </summary>
		[Range(0.0f, 20.0f)]
		public float minPlaytime = 0.0f;

        /// <summary>
        /// After being triggered, the value must drop below this reset threshold before the sampler can trigger again.
        /// </summary>
		[Range(0.0f, 20.0f)]
		public float resetThreshold = 3.0f;
        
		[SerializeField]
		ValueFilter inputFilter = new ValueFilter();
        
		bool triggered;
		float minPlayEndTime;

		void Update()
		{
			float inputValue = 0.0f;
			inputValue = floatTrigger.Value;
   
			if (inputFilter.ProcessInput(ref inputValue))
			{
				if (!triggered)
                {
                    if (inputValue > startThreshold)
                    {
                        triggered = true;
                        envelopeToSamplerMods.StartEnvelope();
                        minPlayEndTime = oneshot ? 0 : Time.realtimeSinceStartup + minPlaytime;
                    }
                }
                else
                {
                    if (MinTimeExpired() && inputValue < resetThreshold)
                    {
                        triggered = false;
                        if (!oneshot)
                        {
                            envelopeToSamplerMods.StopEnvelope();
                        }
                    }
                }	
			}
		}

		bool MinTimeExpired()
		{
			return Time.realtimeSinceStartup > minPlayEndTime;
		}
	}
}