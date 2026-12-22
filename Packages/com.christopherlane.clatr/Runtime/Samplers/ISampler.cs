// CLATR - CL Audio Tools for Unity
// Copyright (c) 2018-2026 Christopher Lane
// Licensed under the MIT License. See LICENSE at the repository root.

using UnityEngine;
using System.Collections;

namespace CLATR
{
	/// <summary>
	/// The common interface for every CLATR sampler: play and stop scheduling, per-note variation, and base volume and pitch.
	/// </summary>
	public interface ISampler
	{      
        /// <summary>
		/// Load an audio clip into the sampler.
        /// </summary>
        /// <param name="clip">audio clip.</param>
		void LoadClip(AudioClip clip);

        /// <summary>
		/// <para>Sets the loop mode of the sampler.</para> This is the same loop behavior as an AudioSource.
        /// </summary>
        /// <param name="loopState">If set to <c>true</c>, the sampler will loop, otherwise it will play as a one-shot.</param>
		void SetLoopMode(bool loopState);

		/// <summary>
        /// <para>Gets the loop mode of the sampler.</para> This is the same loop behavior as an AudioSource.
        /// </summary>
        bool GetLoopMode();

		/// <summary>
		/// Plays the sampler, optionally scaled in volume and pitch, and optionally scheduled on the DSP clock.
		/// </summary>
		/// <param name="volumeScale">Volume multiplier for this note, 0 to 1.</param>
		/// <param name="pitchScale">Pitch multiplier for this note (1 = unchanged, 2 = an octave up).</param>
		/// <param name="scheduledTime">DSP time (<see cref="UnityEngine.AudioSettings.dspTime"/>) to start at, for sample-accurate timing. 0, or a time already past, plays now.</param>
		/// <param name="randomClipPosition">If true, start from a random point in the clip instead of the configured start position range.</param>
		void Play(float volumeScale = 1.0f, float pitchScale = 1.0f, double scheduledTime = 0, bool randomClipPosition = false);

        /// <summary>
        /// Stop the sampler playback, optionally with a scheduled end time.
        /// </summary>
		/// <param name="scheduledTime">Scheduled time: Used to syncronize stop times to the dsp clock.</param>
        /// <param name="releaseTimeOverride">Release Time Override: Used to optionally change the release envelope time for this stop request.</param>
		void Stop(double scheduledTime = 0, float releaseTimeOverride = 0);

        /// <summary>
        /// Set the pan position to use when playing in stereo mode.
        /// </summary>
        /// <param name="panPosition">The pan position, ranging from -1.0 (fully left), to 1.0 (fully right), with 0.0 as center.</param>
		void SetPanPosition(float panPosition);

        /// <summary>
        /// Sets the main "home" pitch of the sampler. This is the base pitch before any other modulation is applied.
        /// </summary>
        /// <param name="pitch">Pitch.</param>
		void SetMasterPitch(float pitch);

        /// <summary>
		/// Sets the main "home" volume of the sampler. This is the base volume before any other modulation is applied.
        /// </summary>
        /// <param name="volume">Volume.</param>
		void SetMasterVolume(float volume);

        /// <summary>
        /// Returns whether the sampler is currently playing.
        /// </summary>
        /// <returns><c>true</c>, if the sampler is playing, <c>false</c> otherwise.</returns>
		bool IsPlaying();

        /// <summary>
		/// <para>Sets the start position range with a min and max between 0.0 and 1.0.</para>
		/// <para>These are start times in the audio file, as percents. So, a range of 0.0 to 0.5 means the audio will start playback at a random point of the first half of the audio clip.</para>
        /// </summary>
        /// <param name="min">Minimum start position, 0.0 to 1.0, as a percentage into the audio file.</param>
		/// <param name="max">Max start position, 0.0 to 1.0, as a percentage into the audio file.</param>
		void SetStartPositionRange(float min, float max);

        /// <summary>
		/// <para>Sets a range of seconds to delay starting the sound when triggered.</para> 
		/// <para>Useful for staggering multiple sounds triggered at the same time, or providing random timing variation.</para>
        /// </summary>
		/// <param name="min">Minimum delay (in seconds).</param>
		/// <param name="max">Maximum delay (in seconds).</param>
		void SetStartDelayRange(float min, float max);

        /// <summary>
		/// <para>Sets the pitch variation strength. Useful to add some natural variation to a sound over repeated plays.</para>
		/// <para>This is the amount of random pitch offset to apply at the start of a new play command. 0.0 to 1.0 scale, where 1.0 means pitch could be scaled up or down by 100%.</para>
        /// </summary>
		/// <param name="amount">Amount: 0.0 to 1.0.</param>
		void SetPitchVariation(float amount);

        /// <summary>
		/// <para>Sets the volume variation strength. Useful to add some natural variation to a sound over repeated plays.</para>
		/// <para>This is the amount of random volume offset to apply at the start of a new play command. 0.0 to 1.0 scale, where 1.0 means volume is totally random.</para>
		/// </summary>
		/// <param name="amount">Amount: 0.0 to 1.0.</param>
		void SetVolumeVariation(float amount);
        
        /// <summary>
        /// Sets the probability that a play command will play the audio in reverse.
        /// </summary>
		/// <param name="chance">Chance : 0.0 to 1.0 as percentages, where 1.0 will always play in reverse.</param>
		void SetReverseChance(float chance);

        /// <summary>
		/// <para>Gets the game object hosting this ISampler instance.</para>
		/// <para>This is useful for cases where an interface like ISampler cannot be passed, but a game object can.</para>
        /// </summary>
        /// <returns>The game object.</returns>
		GameObject GetGameObject();

		/// <summary>
		/// The DSP time (<see cref="UnityEngine.AudioSettings.dspTime"/>) the most recent play request is scheduled to start, including any start delays.
		/// </summary>
		/// <returns>The scheduled start, in DSP seconds.</returns>
		double GetScheduledStart();
		/// <summary>
		/// Pushes back the start of the play request being made. Only takes effect when called from an OnSamplerWillRequestPlay listener; the delay is reset at the start of each play request.
		/// </summary>
		/// <param name="delayInSeconds">Seconds to add to the scheduled start.</param>
		void AddEventStartDelay(float delayInSeconds);

		/// <summary>
		/// The DSP time the most recent stop request is scheduled to take effect, including any stop delays.
		/// </summary>
		/// <returns>The scheduled stop, in DSP seconds.</returns>
		double GetScheduledStop();
		/// <summary>
		/// Pushes back the stop request being made, for example to leave time for a release. Only takes effect when called from an OnSamplerWillRequestStop listener; the delay is reset at the start of each stop request.
		/// </summary>
		/// <param name="delayInSeconds">Seconds to add to the scheduled stop.</param>
		void AddEventStopDelay(float delayInSeconds);
	}
}