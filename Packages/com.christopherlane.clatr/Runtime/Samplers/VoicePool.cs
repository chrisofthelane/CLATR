// CLATR - CL Audio Tools for Unity
// Copyright (c) 2018-2026 Christopher Lane
// Licensed under the MIT License. See LICENSE at the repository root.

using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace CLATR
{
	/// <summary>
	/// A pool of sampler voices, created from a prefab, for playing overlapping sounds. Each play uses the next voice in turn; a voice can play in place, at a world position, or attached to another object.
	/// </summary>
	public class VoicePool : MonoBehaviour, IEventPitchModulationDestination, IPitchModulationDestination, IVolumeModulationDestination
	{
		/// <summary>
        /// Text area where notes about the specific instance's implementation. 
        /// It's helpful in a modular system like this to leave notes about what a specific component is being used for.
        /// </summary>
        [SerializeField]
        [TextArea]
        private string implementationNotes;

		/// <summary>
		/// The prefab each voice is created from. It must have a <see cref="CLATRSampler"/> component.
		/// </summary>
		public GameObject voicePrefab;

		/// <summary>
		/// If true, the voice that will play next is stopped as soon as the previous voice starts, giving its release time to finish before it is reused. Needs at least two voices.
		/// </summary>
		public bool stopNextVoiceEarly;

		/// <summary>
		/// How many voices to create: the most sounds the pool can play at once. Read when the voices are created.
		/// </summary>
		public int maxVoices = 1;

		List<VoicePoolVoice> voices = new List<VoicePoolVoice>();
		IntLinearCycle voiceCycler = new IntLinearCycle();
        
		AudioClip nextAudioClip;

		VoicePoolVoice nextVoice;

		//Modulators registered with the pool. Kept so they can be applied to voices created later:
		//voices built after registration (lazy setup, or replacements for destroyed voices) still get them.
		readonly List<CLATRModulator<float>> eventPitchModulators = new List<CLATRModulator<float>>();
		readonly List<CLATRModulator<float>> pitchModulators = new List<CLATRModulator<float>>();
		readonly List<CLATRModulator<float>> volumeModulators = new List<CLATRModulator<float>>();

		//Voices played at a fixed world position can't stay parented to the pool, or they would follow
		//it around. They get parked here instead: a scene-root object this pool owns and destroys, so
		//detached voices can't outlive it.
		GameObject worldPositionedVoiceContainer;

		/// <summary>
		/// Raised for each voice the pool creates, including voices created after setup to replace destroyed ones.
		/// Owners that push settings onto voices (e.g. "override prefab settings") use this to configure new voices.
		/// </summary>
		public event System.Action<VoicePoolVoice> OnVoiceCreated;


		private void Awake()
		{
			if (voicePrefab != null && voices.Count == 0)
			{
				InstantiateVoices();
			}
		}

		private void OnDestroy()
		{
			//Voices attached to other objects (PlayOnObject) are not children of the pool, so destroy them explicitly.
			foreach (VoicePoolVoice voice in voices)
			{
				if (voice == null || voice.IsDestroyed()) continue;
				Transform voiceParent = voice.GameObject().transform.parent;
				bool ownedByPool = voiceParent == transform
					|| (worldPositionedVoiceContainer != null && voiceParent == worldPositionedVoiceContainer.transform);
				if (!ownedByPool)
				{
					Destroy(voice.GameObject());
				}
			}

			if (worldPositionedVoiceContainer != null)
			{
				Destroy(worldPositionedVoiceContainer);
			}
		}

		/// <summary>
		/// The scene-root object that holds voices played at a world position, so they do not move with the pool. Created on first use and destroyed with the pool.
		/// </summary>
		/// <returns>The container's transform.</returns>
		public Transform WorldPositionedVoiceContainer()
		{
			if (worldPositionedVoiceContainer == null)
			{
				worldPositionedVoiceContainer = new GameObject("World-positioned audio from " + gameObject.name);
			}

			return worldPositionedVoiceContainer.transform;
		}

        /// <summary>
        /// The pool's live voices, as a new list. Voices destroyed along with an object they were attached to are
        /// skipped (they are replaced when next needed to play), so every entry returned is safe to use.
        /// This never creates objects, so it is safe to call during teardown.
        /// </summary>
        public List<VoicePoolVoice> Voices()
		{
			List<VoicePoolVoice> liveVoices = new List<VoicePoolVoice>(voices.Count);
			foreach (VoicePoolVoice voice in voices)
			{
				if (voice != null && !voice.IsDestroyed()) liveVoices.Add(voice);
			}
			return liveVoices;
		}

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
		/// New voice objects must not be created while the scene unloads or the application quits (a Stop called from
		/// OnDisable, for example), or they would leak into the next scene or be reported as not cleaned up.
		/// </summary>
		private bool CanCreateVoices()
		{
			return !applicationIsQuitting && gameObject.scene.isLoaded;
		}

		/// <summary>
		/// Destroys any existing voices and creates <see cref="maxVoices"/> new ones from <see cref="voicePrefab"/>. Runs automatically in Awake, or on the first play; call it again after changing the prefab or voice count.
		/// </summary>
		public void InstantiateVoices()
		{
			//Remove any existing game objects created previously by VoicePool, and clear the list.
			if (voices.Count > 0)
			{
				for (int i = voices.Count - 1; i >= 0; --i)
				{
					if (!voices[i].IsDestroyed())
					{
						Destroy(voices[i].GameObject());
					}
				}

				voices.Clear();
			}
			nextVoice = null;

			if (voicePrefab == null || voicePrefab.GetComponent<CLATRSampler>() == null)
			{
				Debug.LogError("Voice prefab is missing, or has no CLATRSampler on it. Aborting Voice pool construction.", this);
				return;
			}

			if (maxVoices < 1)
			{
				Debug.LogWarning("Voice Pool max voices must be at least 1. Using 1.", this);
				maxVoices = 1;
			}

			for (int i = 0; i < maxVoices; ++i)
			{
				voices.Add(CreateVoice());
			}

			voiceCycler.Init(voices.Count);

			SetupNextFreeVoice();
		}

		/// <summary>
		/// Creates one voice from the prefab, parents it to the pool and applies all registered modulators.
		/// </summary>
		private VoicePoolVoice CreateVoice()
		{
			GameObject newVoiceGameObject = Instantiate(voicePrefab);
			CLATRSampler voiceSampler = newVoiceGameObject.GetComponent<CLATRSampler>();
			VoicePoolVoice newVoice = new VoicePoolVoice(this, voiceSampler);
			newVoice.AttachToPoolTransform();

			foreach (var modulator in eventPitchModulators) voiceSampler.RegisterEventPitchModulator(modulator);
			foreach (var modulator in pitchModulators) voiceSampler.RegisterPitchModulator(modulator);
			foreach (var modulator in volumeModulators) voiceSampler.RegisterVolumeModulator(modulator);

			OnVoiceCreated?.Invoke(newVoice);
			return newVoice;
		}

		/// <summary>
		/// Makes sure there is a live voice ready to play. Builds the pool on first use (so Play works even if it is
		/// called before this component's Awake), and replaces a voice that was destroyed along with an object it was
		/// attached to via PlayOnObject.
		/// </summary>
		/// <returns>True if a voice is ready.</returns>
		private bool PrepareNextVoice()
		{
			bool canCreateVoices = CanCreateVoices();
			if (voices.Count == 0 && voicePrefab != null && canCreateVoices)
			{
				InstantiateVoices();
			}

			if (nextVoice == null)
			{
				if (voices.Count == 0)
				{
					//During teardown an empty pool is expected; don't warn then.
					if (canCreateVoices) Debug.LogWarning("Voice Pool has no voices to play. Check the voice prefab.", this);
					return false;
				}
				SetupNextFreeVoice();
				if (nextVoice == null) return false;
			}

			if (nextVoice.IsDestroyed())
			{
				if (!canCreateVoices) return false;
				int index = voices.IndexOf(nextVoice);
				nextVoice = CreateVoice();
				if (index >= 0) voices[index] = nextVoice;
			}

			return true;
		}

		/// <summary>Plays the next voice in place, parented to the pool.</summary>
		/// <param name="volume">Volume multiplier for this note, 0 to 1.</param>
		/// <param name="pitch">Pitch multiplier for this note (1 = unchanged).</param>
		/// <param name="scheduledTime">DSP time to start at. 0, or a time already past, plays now.</param>
		/// <param name="looping">Whether this note loops.</param>
		/// <param name="randomClipPosition">If true, start from a random point in the clip.</param>
		public void Play(float volume = 1.0f, float pitch = 1.0f, double scheduledTime = 0.0, bool looping = false, bool randomClipPosition = false)
		{
			if (!PrepareNextVoice()) return;

			if (nextAudioClip != null)
            {
                nextVoice.LoadClip(nextAudioClip);
                nextAudioClip = null;
            }
			nextVoice.SetLooping(looping);
			nextVoice.Play(volume: volume, pitch: pitch, scheduledTime: scheduledTime, randomClipPosition: randomClipPosition);

			SetupNextFreeVoice();
		}

		/// <summary>
		/// Plays the next voice at a fixed world position. The voice doesn't move with the pool afterwards.
		/// </summary>
		/// <param name="worldPosition">Where to play the sound.</param>
		/// <param name="volume">Volume multiplier for this note, 0 to 1.</param>
		/// <param name="pitch">Pitch multiplier for this note (1 = unchanged).</param>
		/// <param name="scheduledTime">DSP time to start at. 0, or a time already past, plays now.</param>
		/// <param name="looping">Whether this note loops.</param>
		/// <param name="randomClipPosition">If true, start from a random point in the clip.</param>
		public void PlayAtWorldPosition(Vector3 worldPosition, float volume = 1.0f, float pitch = 1.0f, double scheduledTime = 0.0, bool looping = false, bool randomClipPosition = false)
		{
			if (!PrepareNextVoice()) return;

			if (nextAudioClip != null)
			{
				nextVoice.LoadClip(nextAudioClip);
				nextAudioClip = null;
			}
			nextVoice.SetLooping(looping);
			nextVoice.PlayAtWorldPosition(worldPosition: worldPosition, volume: volume, pitch: pitch, scheduledTime: scheduledTime, randomClipPosition: randomClipPosition);

			SetupNextFreeVoice();         
		}

		/// <summary>
		/// Plays the next voice parented to another object, so it follows that object. If <paramref name="objectToAttachTo"/> is null, plays in place instead.
		/// </summary>
		/// <param name="objectToAttachTo">The object the voice follows.</param>
		/// <param name="volume">Volume multiplier for this note, 0 to 1.</param>
		/// <param name="pitch">Pitch multiplier for this note (1 = unchanged).</param>
		/// <param name="scheduledTime">DSP time to start at. 0, or a time already past, plays now.</param>
		/// <param name="looping">Whether this note loops.</param>
		/// <param name="worldPositionStays">If true, the voice keeps its current world position when parented; otherwise it moves to the object.</param>
		/// <param name="randomClipPosition">If true, start from a random point in the clip.</param>
		/// <remarks>If the object is destroyed while the voice is attached, the voice is destroyed with it (cutting the sound off). The pool replaces it with a fresh voice on a later play.</remarks>
		public void PlayOnObject(GameObject objectToAttachTo, float volume = 1.0f, float pitch = 1.0f, double scheduledTime = 0.0, bool looping = false, bool worldPositionStays = false, bool randomClipPosition = false)
		{
			if (objectToAttachTo == null)
			{
				Play(volume, pitch, scheduledTime, looping, randomClipPosition);
				return;
			}

			if (!PrepareNextVoice()) return;

			if (nextAudioClip != null)
            {
				nextVoice.LoadClip(nextAudioClip);
                nextAudioClip = null;
            }
			nextVoice.SetLooping(looping);
			nextVoice.PlayOnObject(objectToAttachTo: objectToAttachTo, volume: volume, pitch: pitch, scheduledTime: scheduledTime,worldPositionStays: worldPositionStays, randomClipPosition: randomClipPosition);

			SetupNextFreeVoice();
		}

		/// <summary>Stops every voice in the pool.</summary>
		/// <param name="scheduledTime">DSP time to stop at. 0, or a time already past, stops now.</param>
		/// <param name="releaseTimeOverride">Release time in seconds for this stop only. 0 uses each voice's envelope release.</param>
		public void StopAllVoices(double scheduledTime = 0, float releaseTimeOverride = 0)
		{
			foreach (VoicePoolVoice voice in voices)
			{
				if (voice.IsDestroyed()) continue;
				voice.Stop(scheduledTime, releaseTimeOverride);
			}
		}

		/// <summary>Sets the clip for the next play only, instead of the clip the voice would choose itself.</summary>
		/// <param name="clip">The clip to play next.</param>
		public void SetNextClip(AudioClip clip)
		{
			nextAudioClip = clip;
		}

		/// <summary>Whether any voice in the pool is playing.</summary>
		/// <returns>True if at least one voice is playing.</returns>
		public bool IsPlaying()
		{
			for (int i = 0; i < voices.Count; ++i)
			{
				if (!voices[i].IsDestroyed() && voices[i].IsPlaying())
				{
					return true;
				}
			}

			return false;
		}

		private void SetupNextFreeVoice()
		{
			if (voices.Count == 0)
			{
				nextVoice = null;
				return;
			}

			int index = voiceCycler.GetNext();
			if (index < 0 || index >= voices.Count) index = 0;

			//Replace a voice that was destroyed along with an object it had been attached to.
			if (voices[index].IsDestroyed())
			{
				if (!CanCreateVoices())
				{
					nextVoice = null;
					return;
				}
				voices[index] = CreateVoice();
			}
			nextVoice = voices[index];
            
			// If there is more than one voice in the pool, we can stop the next-to-play voice ahead of time so that it gets to fully envelope out.
			if (stopNextVoiceEarly && voices.Count > 1 && nextVoice.IsPlaying())
            {
                nextVoice.Stop();
            }
		}

        /// <summary>
        /// The voice that the next Play call will use, or null if the pool has no voices.
        /// </summary>
        public VoicePoolVoice GetNextVoice()
        {
	        if (voicePrefab != null) PrepareNextVoice();
			return nextVoice != null && !nextVoice.IsDestroyed() ? nextVoice : null;
        }

		/// <summary>
		/// Registers an event-rate pitch modulator with every voice in the pool, including voices created later.
		/// </summary>
		/// <param name="modulator">The modulator to register.</param>
		public void RegisterEventPitchModulator(CLATRModulator<float> modulator)
        {
	        if (!eventPitchModulators.Contains(modulator)) eventPitchModulators.Add(modulator);
			foreach (var voice in voices)
			{
				if (voice.IsDestroyed()) continue;
				voice.Sampler().RegisterEventPitchModulator(modulator);
			}
        }

        /// <summary>
        /// Registers a continuous pitch modulator with every voice in the pool, including voices created later.
        /// </summary>
        /// <param name="modulator">The modulator to register.</param>
        public void RegisterPitchModulator(CLATRModulator<float> modulator)
        {
	        if (!pitchModulators.Contains(modulator)) pitchModulators.Add(modulator);
            foreach (var voice in voices)
            {
	            if (voice.IsDestroyed()) continue;
                voice.Sampler().RegisterPitchModulator(modulator);
            }
        }

        /// <summary>
        /// Registers a continuous volume modulator with every voice in the pool, including voices created later.
        /// </summary>
        /// <param name="modulator">The modulator to register.</param>
        public void RegisterVolumeModulator(CLATRModulator<float> modulator)
        {         
	        if (!volumeModulators.Contains(modulator)) volumeModulators.Add(modulator);
            foreach (var voice in voices)
            {
	            if (voice.IsDestroyed()) continue;
                voice.Sampler().RegisterVolumeModulator(modulator);
            }
        }

        /// <summary>Removes an event-rate pitch modulator from every voice in the pool.</summary>
        /// <param name="modulator">The modulator to remove.</param>
        public void UnregisterEventPitchModulator(CLATRModulator<float> modulator)
        {            
	        eventPitchModulators.Remove(modulator);
            foreach (var voice in voices)
            {
	            if (voice.IsDestroyed()) continue;
                voice.Sampler().UnregisterEventPitchModulator(modulator);
            }
        }

        /// <summary>Removes a continuous pitch modulator from every voice in the pool.</summary>
        /// <param name="modulator">The modulator to remove.</param>
        public void UnregisterPitchModulator(CLATRModulator<float> modulator)
        {
	        pitchModulators.Remove(modulator);
            foreach (var voice in voices)
            {
	            if (voice.IsDestroyed()) continue;
                voice.Sampler().UnregisterPitchModulator(modulator);
            }
        }

        /// <summary>Removes a continuous volume modulator from every voice in the pool.</summary>
        /// <param name="modulator">The modulator to remove.</param>
        public void UnregisterVolumeModulator(CLATRModulator<float> modulator)
        {
	        volumeModulators.Remove(modulator);
            foreach (var voice in voices)
            {
	            if (voice.IsDestroyed()) continue;
                voice.Sampler().UnregisterVolumeModulator(modulator);
            }
        }
	}
}