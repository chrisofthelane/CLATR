// CLATR - CL Audio Tools for Unity
// Copyright (c) 2018-2026 Christopher Lane
// Licensed under the MIT License. See LICENSE at the repository root.

using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace CLATR
{   
	[AddComponentMenu("CLATR/Triggers/Play Sound On Start Or Destroy")]
	public class PlaySoundOnStartOrDestroy : MonoBehaviour
	{
		/// <summary>
        /// Text area where notes about the specific instance's implementation. 
        /// It's helpful in a modular system like this to leave notes about what a specific component is being used for.
        /// </summary>
        [SerializeField]
        [TextArea]
        private string implementationNotes;

		public enum PlayBehavior
		{
			OnStart,
            OnDestroy,
            OnEnable,
            OnDisable
		}
		public PlayBehavior playBehavior;

        public enum PlayLocation
		{
			thisObjectPositionWhenPlayed,
			thisObjectAttached,
			worldPosition,
            otherObjectPositionWhenPlayed,
			otherObjectAttached
		}      
		public PlayLocation playLocation;
		public bool play2D;

		public AudioClip audioClip;
		public enum StopBehavior
		{
			soundDonePlaying,
            playTimeInSeconds

		}
		public StopBehavior stopBehavior;
		public float playTimeInSeconds;
		public Transform otherTransform;
		public Vector3 worldPositionToPlaySound;
              
        [SerializeField] private GameObject voicePrefab;
        [SerializeField] private bool destroyVoiceAfterPlaying = true;

		[Range(0f, 3f)]
		public float volume = 1.0f;

		[Range(-3f, 3f)]
		public float pitch = 1.0f;
        
		public float playDelay = 0.0f;
	
        private void Start()
		{
			if (playBehavior == PlayBehavior.OnStart)
			{
				PlaySound();
			}
		}

		private void OnDestroy()
		{
			if (playBehavior == PlayBehavior.OnDestroy)
			{
				PlaySound();
			}
		}

		private void OnEnable()
        {
            if (playBehavior == PlayBehavior.OnEnable)
            {
                PlaySound();
            }
        }

        private void OnDisable()
        {
            if (playBehavior == PlayBehavior.OnDisable)
            {
                PlaySound();
            }
        }

        private void PlaySound()
		{
			GameObject voice = voicePrefab == null ? new GameObject("SoundVoice") : Instantiate(voicePrefab);

			//Place the voice based on the requested Play Location
			SetVoicePlayPosition(voice);

			//First check for a full CLATR sampler to play on the voice.
			CLATRSampler sampler = voice.GetComponent<CLATRSampler>();
			if (sampler != null)
			{
				PlaySoundOnVoiceSampler(voice, sampler);
			}
			else
			//If there isn't a sampler, check for (or create) an AudioSource
			{
				PlaySoundOnVoiceAudioSource(voice);
			}
		}

		private void SetVoicePlayPosition(GameObject voice)
		{
			switch (playLocation)
			{
				case PlayLocation.thisObjectPositionWhenPlayed:
					voice.transform.position = transform.position;
					voice.transform.rotation = transform.rotation;
					break;
				case PlayLocation.thisObjectAttached:
					voice.transform.SetParent(transform);
					voice.transform.localPosition = Vector3.zero;
					voice.transform.localRotation = Quaternion.identity;
					break;               
				case PlayLocation.worldPosition:
					voice.transform.position = worldPositionToPlaySound;
					break;
				case PlayLocation.otherObjectPositionWhenPlayed:
					if (otherTransform != null)
					{
						voice.transform.position = otherTransform.position;
						voice.transform.rotation = otherTransform.rotation;
					}
					break;
				case PlayLocation.otherObjectAttached:
					if (otherTransform != null)
					{
						voice.transform.SetParent(otherTransform);
                        voice.transform.localPosition = Vector3.zero;
                        voice.transform.localRotation = Quaternion.identity;
					}               
					break;
			}
		}

		private void PlaySoundOnVoiceSampler(GameObject voice, CLATRSampler sampler)
		{
			if (audioClip != null)
            {
                sampler.LoadClip(audioClip);
            }
			sampler.Play(volume, pitch, scheduledTime: AudioSettings.dspTime + playDelay);
            if (stopBehavior == StopBehavior.playTimeInSeconds)
            {
				sampler.Stop(scheduledTime: AudioSettings.dspTime + playTimeInSeconds + playDelay);
            }

            if (destroyVoiceAfterPlaying && voice.GetComponent<DestroyAfterPlayingSampler>() == null)
            {
                DestroyAfterPlayingSampler destroyer = voice.AddComponent<DestroyAfterPlayingSampler>();
                destroyer.SetSampler(sampler);
            }
		}

		private void PlaySoundOnVoiceAudioSource(GameObject voice)
		{
			AudioSource audioSource = voice.GetComponent<AudioSource>();
			if (audioSource == null)
			{
				audioSource = voice.AddComponent<AudioSource>();          
			}
			if (audioClip != null)
			{
				audioSource.clip = audioClip;
			}
			audioSource.spatialBlend = play2D ? 0f : 1f;  
			audioSource.volume *= volume;
			audioSource.pitch *= pitch;
			audioSource.PlayScheduled(AudioSettings.dspTime + playDelay);
			if (stopBehavior == StopBehavior.playTimeInSeconds)
			{
				audioSource.SetScheduledEndTime(AudioSettings.dspTime + playTimeInSeconds + playDelay);
			}

			if (destroyVoiceAfterPlaying && voice.GetComponent<DestroyAfterPlayingSound>() == null)
			{
				voice.AddComponent<DestroyAfterPlayingSound>();
			}
		}
	}
}