// CLATR - CL Audio Tools for Unity
// Copyright (c) 2018-2026 Christopher Lane
// Licensed under the MIT License. See LICENSE at the repository root.

using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace CLATR
{   
	[System.Serializable]
	public class MusicLayer
    {
	    public MusicLayer(){
		    intensityVolumeCurve = new AnimationCurve(new Keyframe[]
			    {new Keyframe(0, 0f), new Keyframe(0.5f, 1f), new Keyframe(1f, 0f)});
	    }
		/// <summary>
        /// The name of the music layer. Used primarily for information only.
        /// </summary>
		public string name;
        public enum PlaybackMode
		{
			LoopSynced,
			LoopStartFresh,
			LoopStartRandom,
			OneShotOnStart,
			OneShotOnStop
		}
        /// <summary>
		/// <para>The play mode for this layer.</para>
		/// <para>Loop: The audio will loop endlessly until stopped.</para>
		/// <para>OneShotOnStart/Stop: The audio plays only once, triggered either on Play or Stop only.
        /// </summary>
		public PlaybackMode playMode;

        /// <summary>
        /// The collection of intensity ranges under which this layer shoud play.
        /// </summary>
		public List<ValueRange> intensityRanges;
		
        /// <summary>
        /// Whether volume scaling can be mapped across the valid intensity ranges.
        /// </summary>
        public bool scaleVolumeOverIntensity;

        /// <summary>
        /// Volume scaling curve to apply within a given IntensityRange 
        /// </summary>
        public AnimationCurve intensityVolumeCurve;
        
        /// <summary>
        /// The audio clip this layer plays.
        /// </summary>
        public AudioClip audioClip;

        public enum FadeStyle
        {
	        AudioEffect,
	        SamplerModulation
        }

        /// <summary>
        /// Whether to use an AudioRate component for fader control, or an update-rate modulation of the sampler volume. AudioRate is smoother but more costly, but may not work for ambisonic sounds or other special cases.
        /// </summary>
        public FadeStyle fadeStyle;
        
        /// <summary>
		/// In Advanced mode: The time (in seconds) for the FadeIn when first starting playback.
        /// </summary>
		[Range(0.0f, 10.0f)]
        public float startFadeTime = 0.0f;      

        /// <summary>
		/// In Advanced mode: The time (in seconds) for the FadeOut when playback is stopped.
        /// </summary>
		[Range(0.0f, 10.0f)]
        public float stopFadeTime = 0.0f;      

        /// <summary>
		/// In Advanced mode: The time (in seconds) spent silent before starting the start FadeIn. This is useful for allowing start transitions to play without clashing with the main layer.
        /// </summary>
		[Range(0.0f, 10.0f)]      
        public float startDelay = 0.0f;

        /// <summary>
		/// In Advanced mode: The time (in seconds) spent after Stop is received but before starting the final FadeOut. This is useful for allowing stop transitions to enter slowly before the main layer fades out.
        /// </summary>
		[Range(0.0f, 10.0f)]
        public float stopDelay = 0.0f;

        /// <summary>
		/// In Advanced mode: The time (in seconds) taken for a mid-playback fade up.
        /// </summary>
		[Range(0.0f, 10.0f)]
		public float fadeUpTime = 2.0f;

        /// <summary>
		/// In Advanced mode: The time (in seconds) taken for a mid-playback fade down.
        /// </summary>
		[Range(0.0f, 10.0f)]
		public float fadeDownTime = 2.0f;

        /// <summary>
		/// In Advanced mode: The time (in seconds) spent silent before starting the Fade Up. This is useful for allowing fade transitions to play without clashing with the main layer.
        /// </summary>
		[Range(0.0f, 10.0f)]
		public float fadeUpDelay = 0.0f;

        /// <summary>
		/// In Advanced mode: The time (in seconds) spent silent before starting the Fade Down. This is useful for allowing fade transitions to play without clashing with the main layer.
        /// </summary>
		[Range(0.0f, 10.0f)]
		public float fadeDownDelay = 0.0f;

        /// <summary>
        /// Whether the layer should use no transitions, custom transitions, or a general set of shared transitions.
        /// </summary>
		public TransitionSource transitionSource;

        /// <summary>
        /// The transitions asset containing the data needed for playing transitions.
        /// </summary>
		public MusicTransitionsAsset transitionsData;
        [Range(0.0f, 1.0f)]

        /// <summary>
        /// Volume offset for transitions in this layer.
        /// </summary>
		public float transitionsVolume = 1.0f;
        
		[SerializeField, Range(0.0f, 1.0f)]
		private float layerVolume = 1.0f;
		
		/// <summary>
        /// Gets the current volume of this layer.
        /// </summary>
        /// <returns>The current volume.</returns>
        public float GetVolume()
		{
			return layerVolume;
		}

		/// <summary>
        /// Checks if the layer should be heard at a given intensity.
        /// </summary>
        /// <returns><c>true</c>, if the intensity is in range, <c>false</c> otherwise.</returns>
        /// <param name="intensity">The intensity to evaluate.</param>
        public bool IntensityInRange(int intensity)
        {
			// If no intensity ranges are set, always play.
			if (intensityRanges.Count == 0)
			{
				return true;
			}
                     
            foreach (ValueRange intensityRange in intensityRanges)
            {
	            if (intensityRange.InRange(intensity)) return true;
            }
            return false;
        }
		
		public float IntensityVolumeInRange(int intensity)
		{
			// If no intensity ranges are set, always play.
			if (intensityRanges.Count == 0)
			{
				return 1f;
			}
                     
			foreach (ValueRange intensityRange in intensityRanges)
			{
				if (intensityRange.InRange(intensity)) { ;
					var progress = CLMath.ScaleValue(
						intensity, 
						intensityRange.rangeMin,
						intensityRange.rangeMax,
						0f,
						1f);
					return intensityVolumeCurve.Evaluate(progress);
				}
			}
			return 0f;
		}
    }
}