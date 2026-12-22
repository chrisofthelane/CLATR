// CLATR - CL Audio Tools for Unity
// Copyright (c) 2018-2026 Christopher Lane
// Licensed under the MIT License. See LICENSE at the repository root.

using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace CLATR
{
	/// <summary>
	/// Shapes a sampler's volume or pitch with an AHDSR envelope. The envelope can follow the sampler's own play and stop requests, including scheduled ones, and can keep the sampler playing until its release ends.
	/// </summary>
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

        [SerializeField]
        private EnvelopeInterpolationStyle interpolationStyle = EnvelopeInterpolationStyle.FastExponential;

        [SerializeField]
		private CLATRSampler sampler;

        /// <summary>
        /// If true, the envelope starts and stops with the sampler's play and stop requests. If false, call <see cref="StartEnvelope"/> and <see cref="StopEnvelope"/> yourself.
        /// </summary>
        public bool triggerFromSampler = true;

		/// <summary>What the envelope modulates.</summary>
		public enum ModulationTarget
		{
			/// <summary>The sampler's pitch.</summary>
			Pitch,
			/// <summary>The sampler's volume.</summary>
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
        double scheduledStartRoutineTime;

        private bool isInitialized;
        
        void Awake()
		{
            AssignChosenEnvelopeSource();
            modulator = new FloatModulator();
            if (activeEnvelopeData == null)
            {
                Debug.LogWarning("Envelope to Sampler Mods has no envelope data assigned; it will be disabled.", this);
                enabled = false;
                return;
            }
            envelopeProcessor = new AHDSREnvelopeModulationProcessor(activeEnvelopeData, interpolationStyle);
            envelopeProcessor.Init();
            if (controlSamplerStop) 
            {
                envelopeProcessor.OnEnvelopeFinished += StopSampler;
            }
		}

		void OnEnable()
		{
			if (envelopeProcessor == null) return;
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
                //Unscaled, to stay in step with DSP-scheduled sampler playback (and the realtime delays below),
                //which are unaffected by Time.timeScale.
                UpdateEnvelope(Time.unscaledDeltaTime);
            }
        }

        void FixedUpdate() {
            if (updateRate == UpdateRate.FixedUpdate) 
            {
                //Real time, like the Update path (in slow motion fixed steps are further apart in real time).
                //Note that Unity does not run FixedUpdate at all while Time.timeScale is 0; use Update to keep running when paused.
                UpdateEnvelope(Time.fixedUnscaledDeltaTime);
            }
        }

        private void UpdateEnvelope(float timeSinceLastUpdate) 
        {
            if (envelopeProcessor == null) return;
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

        /// <summary>
        /// Starts the envelope from its attack. If the sampler's play is scheduled for later, the envelope waits until then. Cancels a pending start or stop.
        /// </summary>
        public void StartEnvelope() 
        {
            // Cancel any previously scheduled stop or start, so they don't bite us after this one.
            if (scheduledStopRoutine != null)
            {
                StopCoroutine(scheduledStopRoutine);
                scheduledStopRoutine = null;
            }
            CancelScheduledStart();

            double scheduledStartTime = sampler.GetScheduledStart();
            if (scheduledStartTime > AudioSettings.dspTime) 
            {
                float startDelay = (float)(scheduledStartTime - AudioSettings.dspTime);
                scheduledStartRoutine = StartEnvelopeProcessing(startDelay);
                scheduledStartRoutineTime = scheduledStartTime;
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
            scheduledStartRoutine = null;
            envelopeProcessor.Start();
        }

        void CancelScheduledStart()
        {
            if (scheduledStartRoutine != null)
            {
                StopCoroutine(scheduledStartRoutine);
                scheduledStartRoutine = null;
            }
        }

        /// <summary>
        /// Uses a different release time until the next start. If the new release is longer, the sampler's stop is pushed back to fit it.
        /// </summary>
        /// <param name="releaseOverrideTime">Release time in seconds.</param>
        public void SetReleaseOverrideTime(float releaseOverrideTime)
        {
            if (releaseOverrideTime > envelopeProcessor.GetCurrentReleaseTime())
            {
                // If the override is longer than the current stop, we need to add more stop delay on the sampler.
                sampler.AddEventStopDelay(releaseOverrideTime - envelopeProcessor.GetCurrentReleaseTime());
            }
            //The override lasts until the next envelope start, which re-reads the envelope settings.
            envelopeProcessor.SetReleaseTimeOverride(releaseOverrideTime);
        }

        /// <summary>
        /// Starts the envelope's release, timed so that it ends when the sampler's scheduled stop happens. Cancels a start that would come after that stop.
        /// </summary>
        public void StopEnvelope() 
        {
            // Cancel any previously scheduled stop, so it doesn't bite us after this one.
            if (scheduledStopRoutine != null)
            {
                StopCoroutine(scheduledStopRoutine);
                scheduledStopRoutine = null;
            }

            // Begin releasing early by the release time, so the release finishes exactly at the sampler's stop.
            // (When releaseExtendsSamplerStop is on, that stop was pushed back by the release time, so the release
            // starts at the originally requested stop time.)
            double scheduledStopTime = sampler.GetScheduledStop() - envelopeProcessor.GetCurrentReleaseTime();

            // A start that has not happened yet, and would happen at or after this stop, must not happen at all.
            if (scheduledStartRoutine != null && scheduledStartRoutineTime >= scheduledStopTime)
            {
                CancelScheduledStart();
            }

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

        /// <summary>Sets the range the envelope is remapped to. Only used when remap output value is on.</summary>
        /// <param name="start">Output value when the envelope is at 0.</param>
        /// <param name="end">Output value when the envelope is at its maximum value.</param>
        public void SetOutputRange(float start, float end) 
        {
            outputStart = start;
            outputEnd = end;
        }
    }
}