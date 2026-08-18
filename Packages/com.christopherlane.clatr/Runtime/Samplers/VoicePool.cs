// CLATR - CL Audio Tools for Unity
// Copyright (c) 2018-2026 Christopher Lane
// Licensed under the MIT License. See LICENSE at the repository root.

using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace CLATR
{
	public class VoicePool : MonoBehaviour, IEventPitchModulationDestination, IPitchModulationDestination, IVolumeModulationDestination
	{
		/// <summary>
        /// Text area where notes about the specific instance's implementation. 
        /// It's helpful in a modular system like this to leave notes about what a specific component is being used for.
        /// </summary>
        [SerializeField]
        [TextArea]
        private string implementationNotes;

		public GameObject voicePrefab;

		public bool stopNextVoiceEarly;

		public int maxVoices = 1;

		List<VoicePoolVoice> voices = new List<VoicePoolVoice>();
		IntLinearCycle voiceCycler = new IntLinearCycle();
        
		AudioClip nextAudioClip;

		VoicePoolVoice nextVoice;

		//Voices played at a fixed world position can't stay parented to the pool, or they would follow
		//it around. They get parked here instead: a scene-root object this pool owns and destroys, so
		//detached voices can't outlive it.
		GameObject worldPositionedVoiceContainer;

		private void Awake()
		{
			if (voicePrefab != null)
			{
				InstantiateVoices();
			}
		}

		private void OnDestroy()
		{
			if (worldPositionedVoiceContainer != null)
			{
				Destroy(worldPositionedVoiceContainer);
			}
		}

		public Transform WorldPositionedVoiceContainer()
		{
			if (worldPositionedVoiceContainer == null)
			{
				worldPositionedVoiceContainer = new GameObject("World-positioned audio from " + gameObject.name);
			}

			return worldPositionedVoiceContainer.transform;
		}

        public List<VoicePoolVoice> Voices()
		{
			return voices;
		}

		public void InstantiateVoices()
		{
			//Remove any existing game objects created previously by VoicePool, and clear the list.
			if (voices.Count > 0)
			{
				for (int i = voices.Count - 1; i >= 0; --i)
				{
					Destroy(voices[i].GameObject());
				}

				voices.Clear();
			}

			if (voicePrefab.GetComponent<CLATRSampler>() == null)
			{
				Debug.LogError("No CLATRSampler present on voice prefab. Aborting Voice pool contruction.");
				return;
			}

			for (int i = 0; i < maxVoices; ++i)
			{
				GameObject newVoiceGameObject = Instantiate(voicePrefab);
				VoicePoolVoice newVoice = new VoicePoolVoice(this, newVoiceGameObject.GetComponent<CLATRSampler>());
				newVoice.AttachToPoolTransform();
				voices.Add(newVoice);
			}

			voiceCycler.Init(voices.Count);

			SetupNextFreeVoice();
		}

		public void Play(float volume = 1.0f, float pitch = 1.0f, double scheduledTime = 0.0, bool looping = false, bool randomClipPosition = false)
		{
			if (nextAudioClip != null)
            {
                nextVoice.LoadClip(nextAudioClip);
                nextAudioClip = null;
            }
			nextVoice.SetLooping(looping);
			nextVoice.Play(volume: volume, pitch: pitch, scheduledTime: scheduledTime, randomClipPosition: randomClipPosition);

			SetupNextFreeVoice();
		}

		public void PlayAtWorldPosition(Vector3 worldPosition, float volume = 1.0f, float pitch = 1.0f, double scheduledTime = 0.0, bool looping = false, bool randomClipPosition = false)
		{
			if (nextAudioClip != null)
			{
				nextVoice.LoadClip(nextAudioClip);
				nextAudioClip = null;
			}
			nextVoice.SetLooping(looping);
			nextVoice.PlayAtWorldPosition(worldPosition: worldPosition, volume: volume, pitch: pitch, scheduledTime: scheduledTime, randomClipPosition: randomClipPosition);

			SetupNextFreeVoice();         
		}

		public void PlayOnObject(GameObject objectToAttachTo, float volume = 1.0f, float pitch = 1.0f, double scheduledTime = 0.0, bool looping = false, bool worldPositionStays = false, bool randomClipPosition = false)
		{
			if (nextAudioClip != null)
            {
				nextVoice.LoadClip(nextAudioClip);
                nextAudioClip = null;
            }
			nextVoice.SetLooping(looping);
			nextVoice.PlayOnObject(objectToAttachTo: objectToAttachTo, volume: volume, pitch: pitch, scheduledTime: scheduledTime,worldPositionStays: worldPositionStays, randomClipPosition: randomClipPosition);

			SetupNextFreeVoice();
		}

		public void StopAllVoices(double scheduledTime = 0, float releaseTimeOverride = 0)
		{
			foreach (VoicePoolVoice voice in voices)
			{
				voice.Stop(scheduledTime, releaseTimeOverride);
			}
		}

		public void SetNextClip(AudioClip clip)
		{
			nextAudioClip = clip;
		}

		public bool IsPlaying()
		{
			for (int i = 0; i < voices.Count; ++i)
			{
				if (voices[i].IsPlaying())
				{
					return true;
				}
			}

			return false;
		}

		private void SetupNextFreeVoice()
		{
			nextVoice = voices[voiceCycler.GetNext()];
            
			// If there is more than one voice in the pool, we can stop the next-to-play voice ahead of time so that it gets to fully envelope out.
			if (stopNextVoiceEarly && voices.Count > 1)
            {
                nextVoice.Stop();
            }
		}

        public VoicePoolVoice GetNextVoice()
        {
			return nextVoice;
        }

		public void RegisterEventPitchModulator(CLATRModulator<float> modulator)
        {
			foreach (var voice in voices)
			{
				voice.Sampler().RegisterEventPitchModulator(modulator);
			}
        }

        public void RegisterPitchModulator(CLATRModulator<float> modulator)
        {
            foreach (var voice in voices)
            {
                voice.Sampler().RegisterPitchModulator(modulator);
            }
        }

        public void RegisterVolumeModulator(CLATRModulator<float> modulator)
        {         
            foreach (var voice in voices)
            {
                voice.Sampler().RegisterVolumeModulator(modulator);
            }
        }

        public void UnregisterEventPitchModulator(CLATRModulator<float> modulator)
        {            
            foreach (var voice in voices)
            {
                voice.Sampler().UnregisterEventPitchModulator(modulator);
            }
        }

        public void UnregisterPitchModulator(CLATRModulator<float> modulator)
        {
            foreach (var voice in voices)
            {
                voice.Sampler().UnregisterPitchModulator(modulator);
            }
        }

        public void UnregisterVolumeModulator(CLATRModulator<float> modulator)
        {
            foreach (var voice in voices)
            {
                voice.Sampler().UnregisterVolumeModulator(modulator);
            }
        }
	}
}