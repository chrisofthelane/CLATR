// CLATR - CL Audio Tools for Unity
// Copyright (c) 2018-2026 Christopher Lane
// Licensed under the MIT License. See LICENSE at the repository root.

using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace CLATR
{
    /// <summary>Helpers for working with Unity components.</summary>
    public class CLATRUnityHelpers
    {
        /// <summary>
        /// <para>Copies an AudioSource's settings, including its custom curves and mixer output, onto another AudioSource.</para>
        /// <para>Also copies the GameObject tag and the enabled state.</para>
        /// </summary>
        /// <param name="original">The AudioSource to copy from.</param>
        /// <param name="destination">The AudioSource to copy to. Its GameObject's tag is changed to match.</param>
        /// <param name="copyClip">If true, the clip is copied too.</param>
        public static void CopyAudioSourceSettings(AudioSource original, AudioSource destination, bool copyClip = false)
        {
            destination.bypassEffects = original.bypassEffects;
            destination.bypassListenerEffects = original.bypassListenerEffects;
            destination.bypassReverbZones = original.bypassReverbZones;
            destination.dopplerLevel = original.dopplerLevel;
            destination.maxDistance = original.maxDistance;
            destination.minDistance = original.minDistance;
            destination.outputAudioMixerGroup = original.outputAudioMixerGroup;
            destination.panStereo = original.panStereo;
            destination.pitch = original.pitch;
            destination.priority = original.priority;
            destination.reverbZoneMix = original.reverbZoneMix;
            destination.rolloffMode = original.rolloffMode;
            destination.spatialBlend = original.spatialBlend;
            destination.spatialize = original.spatialize;
            destination.spatializePostEffects = original.spatializePostEffects;
            destination.spread = original.spread;

            //Custom curves are copied after their scalar counterparts (spatialBlend, spread, reverbZoneMix):
            //setting one of those scalars replaces the matching curve with a flat one, which would discard the copied curve.
            destination.SetCustomCurve(AudioSourceCurveType.CustomRolloff, original.GetCustomCurve(AudioSourceCurveType.CustomRolloff));
            destination.SetCustomCurve(AudioSourceCurveType.ReverbZoneMix, original.GetCustomCurve(AudioSourceCurveType.ReverbZoneMix));
            destination.SetCustomCurve(AudioSourceCurveType.SpatialBlend, original.GetCustomCurve(AudioSourceCurveType.SpatialBlend));
            destination.SetCustomCurve(AudioSourceCurveType.Spread, original.GetCustomCurve(AudioSourceCurveType.Spread));

            //Note: tag is a GameObject property, not an AudioSource setting. It is copied so pooled voices carry the
            //same tag as the template (useful with tag-based filtering), and this changes the destination GameObject's tag.
            destination.tag = original.tag;
            destination.velocityUpdateMode = original.velocityUpdateMode;
            destination.volume = original.volume;
            destination.enabled = original.enabled;

            if (copyClip) destination.clip = original.clip;
        }
    }
}
