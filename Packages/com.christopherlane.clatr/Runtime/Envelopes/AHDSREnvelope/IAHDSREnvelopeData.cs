// CLATR - CL Audio Tools for Unity
// Copyright (c) 2018-2026 Christopher Lane
// Licensed under the MIT License. See LICENSE at the repository root.

using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace CLATR 
{   
	/// <summary>
	/// A source of AHDSR envelope settings. Envelopes read these when they start, so implementations can change values between notes (for example ranged envelopes re-roll in <see cref="UpdateValues"/>).
	/// </summary>
	public interface IAHDSREnvelopeData
    {
		/// <summary>How the envelope behaves when started while it is already running.</summary>
		/// <returns>The start mode.</returns>
		AHDSREnvelopeData.EnvelopeStartMode StartMode();
		/// <summary>The level reached at the end of the attack.</summary>
		/// <returns>The peak level, usually 0 to 1.</returns>
		float Peak();
        /// <summary>The attack time.</summary>
        /// <returns>Seconds to rise to the peak.</returns>
        float Attack();
        /// <summary>The hold time.</summary>
        /// <returns>Seconds to stay at the peak.</returns>
        float Hold();
        /// <summary>The decay time.</summary>
        /// <returns>Seconds to fall from the peak to the sustain level.</returns>
        float Decay();
        /// <summary>The sustain level, as a fraction of the peak.</summary>
        /// <returns>The sustain level, 0 to 1.</returns>
        float Sustain();
        /// <summary>The release time.</summary>
        /// <returns>Seconds to fall to silence after a stop.</returns>
        float Release();
		/// <summary>
		/// The highest peak these settings can produce. For ranged settings this is the top of the peak range.
		/// </summary>
		/// <returns>The maximum level.</returns>
		float MaxValue();

		/// <summary>The attack shape, used with the CustomCurves interpolation style.</summary>
		/// <returns>A curve from (0, 0) to (1, 1).</returns>
		AnimationCurve AttackCurve();
		/// <summary>The decay shape, used with the CustomCurves interpolation style.</summary>
		/// <returns>A curve from (0, 1) to (1, 0).</returns>
		AnimationCurve DecayCurve();
		/// <summary>The release shape, used with the CustomCurves interpolation style.</summary>
		/// <returns>A curve from (0, 1) to (1, 0).</returns>
		AnimationCurve ReleaseCurve();
		
		/// <summary>
		/// Called each time an envelope starts, before the settings are read. Ranged settings re-roll their values here; fixed settings do nothing.
		/// </summary>
		void UpdateValues();
		/// <summary>Whether the settings changed since they were last marked clean.</summary>
		/// <returns>True if a setting changed.</returns>
		bool SettingsDirtied();
		/// <summary>Marks the settings as read (clears the dirty flag).</summary>
		void UndirtySettings();
        /// <summary>Marks the settings as changed (sets the dirty flag).</summary>
        void DirtySettings();
    }
}

