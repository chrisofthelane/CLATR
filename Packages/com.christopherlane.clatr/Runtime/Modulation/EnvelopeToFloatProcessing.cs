// CLATR - CL Audio Tools for Unity
// Copyright (c) 2018-2026 Christopher Lane
// Licensed under the MIT License. See LICENSE at the repository root.

using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace CLATR
{
	/// <summary>
    /// Allows an envelope signal to be turned into a generically-useable float processor.
    /// </summary>
	[AddComponentMenu("CLATR/Modulation/Envelope to Float Processor")]
	public class EnvelopeToFloatProcessing : MonoBehaviour  
    {
		/// <summary>
        /// Text area where notes about the specific instance's implementation. 
        /// It's helpful in a modular system like this to leave notes about what a specific component is being used for.
        /// </summary>
        [SerializeField]
        [TextArea]
        private string implementationNotes;

		/// <summary>Where the envelope settings come from.</summary>
		public enum EnvelopeDataSource
        {
            /// <summary>An AHDSREnvelopeDataAsset, which can be shared between objects.</summary>
            Asset,
            /// <summary>An AHDSREnvelopeDataComponent on a GameObject.</summary>
            Component
        }
        [SerializeField]
        private EnvelopeDataSource envelopeDataSource;

        [SerializeField]
        private AHDSREnvelopeDataAsset envelopeDataAsset;
        [SerializeField]
        private AHDSREnvelopeDataComponent envelopeDataComponent;
        private IAHDSREnvelopeData activeEnvelopeData;
		AHDSREnvelopeModulationProcessor envelopeProcessor;
        
        [SerializeField]
        private EnvelopeInterpolationStyle interpolationStyle = EnvelopeInterpolationStyle.FastExponential;
  
		[SerializeField]
        private bool remapOutputRange = false;

        [SerializeField]
        private float outputStart = 0f;

        [SerializeField]
        private float outputEnd = 1f;

        /// <summary>
        /// The out float source.
        /// </summary>
		[SerializeField]
		private FloatReference outFloat;

        /// <summary>
        /// Which update cycle to grab new values during.
        /// </summary>
		public UpdateRate updateRate;

		private bool envelopeActive;

		void Awake()
        {
            AssignChosenEnvelopeSource();
            if (activeEnvelopeData == null)
            {
                Debug.LogWarning("Envelope to Float Processing has no envelope data assigned; it will be disabled.", this);
                enabled = false;
                return;
            }
            envelopeProcessor = new AHDSREnvelopeModulationProcessor(activeEnvelopeData, interpolationStyle);
            envelopeProcessor.Init();
			envelopeProcessor.OnEnvelopeFinished += HandleEnvelopeEnd;
        }

		/// <summary>
		/// Picks the envelope settings (asset or component) chosen by the data source setting. Called in Awake; calling it later does not change the envelope already in use.
		/// </summary>
		public void AssignChosenEnvelopeSource()
        {
            switch (envelopeDataSource)
            {
                case EnvelopeDataSource.Asset:
                    activeEnvelopeData = envelopeDataAsset;
                    break;
                case EnvelopeDataSource.Component:
                    activeEnvelopeData = envelopeDataComponent;
                    break;
            }
        }

        void Update()
		{
			if (updateRate == UpdateRate.Update)
			{
				if (envelopeActive)
				{
					//Unscaled, like EnvelopeToSamplerMods, to stay in step with DSP-scheduled audio, which Time.timeScale doesn't affect.
					UpdateEnvelope(Time.unscaledDeltaTime);
				}            
			}
        }

		void FixedUpdate()
		{
			if (updateRate == UpdateRate.FixedUpdate)
			{
				if (envelopeActive)
                {
					//Real time, like the Update path. Unity does not run FixedUpdate at all while Time.timeScale is 0.
					UpdateEnvelope(Time.fixedUnscaledDeltaTime);
                }
			}
		}

        /// <summary>Starts the envelope from its attack.</summary>
        public void StartEnvelope()
		{
			if (envelopeProcessor == null) return;
			envelopeActive = true;
			envelopeProcessor.Start();
		}

		/// <summary>Starts the envelope's release.</summary>
		/// <param name="releaseOverrideTime">Release time in seconds, used until the next start. 0 uses the envelope's own release.</param>
		public void StopEnvelope(float releaseOverrideTime = 0)
		{
            if (envelopeProcessor == null) return;
            if (releaseOverrideTime > 0)
            {
                envelopeProcessor.SetReleaseTimeOverride(releaseOverrideTime);
            }

            if (envelopeProcessor.GetState() != AHDSREnvelopeState.Off)
            {
                envelopeProcessor.Stop();
            }         
		}

		private void UpdateEnvelope(float timeSinceLastUpdate)
        {
			float newEnvelopeValue = envelopeProcessor.GetCurrentValue();
            if (envelopeProcessor.UpdateValue(ref newEnvelopeValue, timeSinceLastUpdate))
            {
				outFloat.Value = RemapEnvelopeValue(newEnvelopeValue);
            }
        }

        //Maps from 0 to the envelope's highest possible peak (MaxValue, as EnvelopeToSamplerMods does), so a ranged
        //envelope's random peak still varies the output instead of every note reaching outputEnd.
        private float RemapEnvelopeValue(float envelopeValue)
        {
            if (!remapOutputRange) return envelopeValue;
            return CLMath.ScaleValue(envelopeValue, 0, activeEnvelopeData.MaxValue(), outputStart, outputEnd);
        }

        private void HandleEnvelopeEnd()
		{
			//Remapped like every other value, so the output ends at outputStart rather than jumping to the raw envelope value.
			outFloat.Value = RemapEnvelopeValue(envelopeProcessor.GetCurrentValue());
			envelopeActive = false;
		}

		/// <summary>The value last written to the output float.</summary>
		/// <returns>The output value.</returns>
		public float GetCurrentOutputValue()
        {
            return outFloat.Value;
        }
	}

}
