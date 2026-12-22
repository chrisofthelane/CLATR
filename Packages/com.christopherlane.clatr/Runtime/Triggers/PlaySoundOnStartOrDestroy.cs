// CLATR - CL Audio Tools for Unity
// Copyright (c) 2018-2026 Christopher Lane
// Licensed under the MIT License. See LICENSE at the repository root.

using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace CLATR
{   
	/// <summary>
	/// <para>Plays a sound on a new voice object when this object starts, is destroyed, is enabled or is disabled. The voice is a fresh GameObject, or an instance of the voice prefab if one is set. A voice with a CLATR sampler plays through it; otherwise an AudioSource is used (and added if missing).</para>
	/// <para>No sound plays from OnDestroy or OnDisable while a scene is unloading or the application is quitting.</para>
	/// </summary>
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

		/// <summary>Which event plays the sound.</summary>
		public enum PlayBehavior
		{
			/// <summary>Plays in Start.</summary>
			OnStart,
            /// <summary>Plays when this object is destroyed.</summary>
            OnDestroy,
            /// <summary>Plays each time this component is enabled.</summary>
            OnEnable,
            /// <summary>Plays each time this component is disabled.</summary>
            OnDisable
		}
		/// <summary>Which event plays the sound.</summary>
		public PlayBehavior playBehavior;

        /// <summary>Where the voice is placed.</summary>
        public enum PlayLocation
		{
			/// <summary>
			/// At this object's position and rotation when the sound plays. The voice does not follow it.
			/// </summary>
			thisObjectPositionWhenPlayed,
			/// <summary>
			/// Parented to this object, so it follows it. With OnDestroy or OnDisable the voice is placed at this object's position instead, since a child would be destroyed or disabled with it.
			/// </summary>
			thisObjectAttached,
			/// <summary>At <see cref="worldPositionToPlaySound"/>.</summary>
			worldPosition,
            /// <summary>At <see cref="otherTransform"/>'s position and rotation when the sound plays.</summary>
            otherObjectPositionWhenPlayed,
			/// <summary>Parented to <see cref="otherTransform"/>, so it follows it.</summary>
			otherObjectAttached
		}      
		/// <summary>
		/// Where the voice is placed. For the other-object modes, the voice is left where it was created if otherTransform is not set.
		/// </summary>
		public PlayLocation playLocation;
		/// <summary>
		/// If true, the voice's AudioSource plays in 2D (spatial blend 0). If false, a sampler voice keeps the prefab's spatial settings and a plain AudioSource plays fully 3D.
		/// </summary>
		public bool play2D;

		/// <summary>The clip to play. If empty, the voice prefab's own clip is used.</summary>
		public AudioClip audioClip;
		/// <summary>When the sound stops.</summary>
		public enum StopBehavior
		{
			/// <summary>Plays until the sound ends by itself.</summary>
			soundDonePlaying,
            /// <summary>Stops after <see cref="playTimeInSeconds"/>.</summary>
            playTimeInSeconds

		}
		/// <summary>When the sound stops.</summary>
		public StopBehavior stopBehavior;
		/// <summary>
		/// With StopBehavior.playTimeInSeconds, how long the sound plays before it stops, in seconds from when it starts.
		/// </summary>
		public float playTimeInSeconds;
		/// <summary>The object used by the otherObject play locations.</summary>
		public Transform otherTransform;
		/// <summary>The world position used by PlayLocation.worldPosition.</summary>
		public Vector3 worldPositionToPlaySound;
              
        [SerializeField] private GameObject voicePrefab;
        [SerializeField] private bool destroyVoiceAfterPlaying = true;

		/// <summary>Volume multiplier, 0 to 3. Applied on top of the voice's own volume.</summary>
		[Range(0f, 3f)]
		public float volume = 1.0f;

		/// <summary>Pitch multiplier, -3 to 3. Applied on top of the voice's own pitch.</summary>
		[Range(-3f, 3f)]
		public float pitch = 1.0f;
        
		/// <summary>Seconds to wait after the event before the sound starts.</summary>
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