// CLATR - CL Audio Tools for Unity
// Copyright (c) 2018-2026 Christopher Lane
// Licensed under the MIT License. See LICENSE at the repository root.

using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace CLATR
{
	[AddComponentMenu("CLATR/Modulation/Envelope to Sampler Mods")]
	public class EnvelopeToSamplerMods : MonoBehaviour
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

        [SerializeField]
        private EnvelopeInterpolationStyle interpolationStyle = EnvelopeInterpolationStyle.FastExponential;

        [SerializeField]
		private CLATRSampler sampler;

        public bool triggerFromSampler = true;

		public enum ModulationTarget
		{
			Pitch,
			Volume
		};

        [SerializeField]
        private UpdateRate updateRate;
                    
		[SerializeField]
        private ModulationTarget target = ModulationTarget.Volume;  
        
        [SerializeField]
		private bool remapOutputValue = false;

        [SerializeField]
        private float outputStart = 0f;

        [SerializeField]
        private float outputEnd = 1f;

        [SerializeField]
        private bool controlSamplerStop;

		[SerializeField]
		private bool releaseExtendsSamplerStop;

        AHDSREnvelopeModulationProcessor envelopeProcessor;

		FloatModulator modulator;

        IEnumerator scheduledStopRoutine = null;
        IEnumerator scheduledStartRoutine = null;

        private bool isInitialized;
        
        void Awake()
		{
            AssignChosenEnvelopeSource();
            modulator = new FloatModulator();
            envelopeProcessor = new AHDSREnvelopeModulationProcessor(activeEnvelopeData, interpolationStyle);
            envelopeProcessor.Init();
            if (controlSamplerStop) 
            {
                envelopeProcessor.OnEnvelopeFinished += StopSampler;
            }
		}

		void OnEnable()
		{
			if (sampler == null) sampler = CLATRRuntimeTools.FindNearbyInstanceOfClass<CLATRSampler>(this, sampler);
            if (sampler == null) return;

            if (!isInitialized)
            {
                sampler.OnSamplerInitialized += Init;
                if (sampler.IsInitialized)
                {
                    Init();
                }    
            }
            
        }
        
        private void OnDisable()
        {
            if (sampler == null) return;
            
            if (!isInitialized) return;
            
            
            UnregisterModulatorWithSampler();
            if (triggerFromSampler) 
            {
                RemoveSamplerEventListeners();
            }

            isInitialized = false;
        }

        private void Init()
        {
            RegisterModulatorWithSampler();
            if (triggerFromSampler) 
            {
                SetupSamplerEventListeners();
            }
            
            sampler.OnSamplerInitialized -= Init;

            isInitialized = true;
        }
        
        void SetupSamplerEventListeners() 
        {
            sampler.samplerEventDispatcher.OnSamplerDidRequestPlay += StartEnvelope;
            sampler.samplerEventDispatcher.OnSamplerDidRequestStop += StopEnvelope;
            if (releaseExtendsSamplerStop)
			{
				sampler.samplerEventDispatcher.OnSamplerWillRequestStop += AddStopDelayToSampler;            
			}
        }

        void RemoveSamplerEventListeners() 
        {
            sampler.samplerEventDispatcher.OnSamplerDidRequestPlay -= StartEnvelope;
            sampler.samplerEventDispatcher.OnSamplerDidRequestStop -= StopEnvelope;
			if (releaseExtendsSamplerStop)
			{
				sampler.samplerEventDispatcher.OnSamplerWillRequestStop -= AddStopDelayToSampler;            
			}         
        }

        void RegisterModulatorWithSampler() 
        {
            switch (target) 
            {
                case ModulationTarget.Pitch:
                    sampler.RegisterPitchModulator(modulator);
                    break;
                case ModulationTarget.Volume:
                    sampler.RegisterVolumeModulator(modulator);
                    break;
            }
        }

        void UnregisterModulatorWithSampler() 
        {
            switch (target) 
            {
                case ModulationTarget.Pitch:
                    sampler.UnregisterPitchModulator(modulator);
                    break;
                case ModulationTarget.Volume:
                    sampler.UnregisterVolumeModulator(modulator);
                    break;
            }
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
                UpdateEnvelope(Time.deltaTime);
            }
        }

        void FixedUpdate() {
            if (updateRate == UpdateRate.FixedUpdate) 
            {
                UpdateEnvelope(Time.deltaTime);
            }
        }

        private void UpdateEnvelope(float timeSinceLastUpdate) 
        {
            float newEnvelopeValue = 0f;
            if (envelopeProcessor.UpdateValue(ref newEnvelopeValue, timeSinceLastUpdate)) 
            {
                if (remapOutputValue) 
                {
					newEnvelopeValue = CLMath.ScaleValue(newEnvelopeValue, 0, activeEnvelopeData.MaxValue(), outputStart, outputEnd);
                }
                modulator.SetValue(newEnvelopeValue);
            }
        }

        public void StartEnvelope() 
        {
            // Cancel any previously scheduled stop, so it doesn't bite us after this one.
            if (scheduledStopRoutine != null)
            {
                StopCoroutine(scheduledStopRoutine);
                scheduledStopRoutine = null;
            }

            double scheduledStartTime = sampler.GetScheduledStart();
            if (scheduledStartTime > AudioSettings.dspTime) 
            {
                float startDelay = (float)(scheduledStartTime - AudioSettings.dspTime);
                scheduledStartRoutine = StartEnvelopeProcessing(startDelay);
                StartCoroutine(scheduledStartRoutine);
            }
            else 
            {
                envelopeProcessor.Start();
            }
        }

        IEnumerator StartEnvelopeProcessing(float startDelay = 0) 
        {
            yield return new WaitForSecondsRealtime(startDelay);
            envelopeProcessor.Start();
            scheduledStartRoutine = null;
        }

        public void SetReleaseOverrideTime(float releaseOverrideTime)
        {
            if (releaseOverrideTime > envelopeProcessor.GetCurrentReleaseTime())
            {
                // If the override is longer than the current stop, we need to add more stop delay on the sampler.
                sampler.AddEventStopDelay(releaseOverrideTime - envelopeProcessor.GetCurrentReleaseTime());
            }
            envelopeProcessor.SetReleaseTimeOverride(releaseOverrideTime);
            activeEnvelopeData.DirtySettings();
        }

        public void StopEnvelope() 
        {
            // Cancel any previously scheduled stop, so it doesn't bite us after this one.
            if (scheduledStopRoutine != null)
            {
                StopCoroutine(scheduledStopRoutine);
            }

            // Here, we subtract the release time, because we added that time to the sampler stop delay earlier.
            double scheduledStopTime= sampler.GetScheduledStop() - envelopeProcessor.GetCurrentReleaseTime();
            if (scheduledStopTime > AudioSettings.dspTime) {
                float stopDelay = (float)(scheduledStopTime - AudioSettings.dspTime);
                scheduledStopRoutine = StopEnvelopeProcessing(stopDelay);
                StartCoroutine(scheduledStopRoutine);
            } else {
                scheduledStopRoutine = StopEnvelopeProcessing(0);
                StartCoroutine(scheduledStopRoutine);
            }
        }

        IEnumerator StopEnvelopeProcessing(float stopDelay = 0) 
        {
            yield return new WaitForSecondsRealtime(stopDelay);
            if (envelopeProcessor.GetState() != AHDSREnvelopeState.Off) 
            {
                envelopeProcessor.Stop();
            }
            scheduledStopRoutine = null;
        }

        private void AddStopDelayToSampler()
        {
            sampler.AddEventStopDelay(envelopeProcessor.GetCurrentReleaseTime());
        }

        private void StopSampler() 
        {
            if (sampler.IsPlaying()) 
            {
                sampler.Stop(0);
            }
        }

        public void SetOutputRange(float start, float end) 
        {
            outputStart = start;
            outputEnd = end;
        }
    }
}