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

		public enum EnvelopeDataSource
        {
            Asset,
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
            envelopeProcessor = new AHDSREnvelopeModulationProcessor(activeEnvelopeData, interpolationStyle);
            envelopeProcessor.Init();
			envelopeProcessor.OnEnvelopeFinished += HandleEnvelopeEnd;
        }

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
					UpdateEnvelope(Time.deltaTime);
				}            
			}
        }

		void FixedUpdate()
		{
			if (updateRate == UpdateRate.FixedUpdate)
			{
				if (envelopeActive)
                {
					UpdateEnvelope(Time.deltaTime);
                }
			}
		}

        public void StartEnvelope()
		{
			envelopeActive = true;
			envelopeProcessor.Start();
		}

		public void StopEnvelope(float releaseOverrideTime = 0)
		{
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
                if (remapOutputRange)
                {
                    newEnvelopeValue = CLMath.ScaleValue(newEnvelopeValue, 0, activeEnvelopeData.Peak(), outputStart, outputEnd);
                }
				outFloat.Value = newEnvelopeValue;
            }
        }

        private void HandleEnvelopeEnd()
		{
			outFloat.Value = envelopeProcessor.GetCurrentValue();
			envelopeActive = false;
		}

		public float GetCurrentOutputValue()
        {
            return outFloat.Value;
        }
	}

}
