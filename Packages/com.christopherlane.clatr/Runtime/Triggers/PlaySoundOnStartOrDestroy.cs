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
	
        private static bool applicationIsQuitting;

		[RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
		private static void ResetQuitFlag()
		{
			//Supports Enter Play Mode without a domain reload.
			applicationIsQuitting = false;
			Application.quitting -= OnApplicationQuitting;
			Application.quitting += OnApplicationQuitting;
		}

		private static void OnApplicationQuitting()
		{
			applicationIsQuitting = true;
		}

		/// <summary>
		/// OnDestroy/OnDisable also run when a scene unloads or the application quits. Spawning a new voice object then
		/// would leak it into the next scene (or log errors on quit), so only play for genuine gameplay destroys/disables.
		/// </summary>
		private bool CanSpawnDuringTeardown()
		{
			return !applicationIsQuitting && gameObject.scene.isLoaded;
		}

        private void Start()
		{
			if (playBehavior == PlayBehavior.OnStart)
			{
				PlaySound();
			}
		}

		private void OnDestroy()
		{
			if (playBehavior == PlayBehavior.OnDestroy && CanSpawnDuringTeardown())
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
            if (playBehavior == PlayBehavior.OnDisable && CanSpawnDuringTeardown())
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
					if (playBehavior == PlayBehavior.OnDestroy || playBehavior == PlayBehavior.OnDisable)
					{
						//This object is going away (or inactive); a voice parented to it would be destroyed or silenced too.
						//Play where it was instead.
						voice.transform.position = transform.position;
						voice.transform.rotation = transform.rotation;
						break;
					}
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

			if (play2D)
			{
				//Force 2D on the voice's AudioSource. When play2D is off, the voice prefab's own 3D settings are kept.
				AudioSource voiceSource = voice.GetComponent<AudioSource>();
				if (voiceSource != null) voiceSource.spatialBlend = 0f;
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