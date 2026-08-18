// CLATR - CL Audio Tools for Unity
// Copyright (c) 2018-2026 Christopher Lane
// Licensed under the MIT License. See LICENSE at the repository root.

using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace CLATR
{
	public interface IPitchModulationDestination
	{
		/// <summary>
        /// Registers a continuous pitch modulator. This modulator will update the sampler's pitch whenever the modulator's value changes.
        /// </summary>
        /// <param name="modulator">The modulator to register.</param>
        void RegisterPitchModulator(CLATRModulator<float> modulator);

		/// <summary>
        /// Unregisters a continuous pitch modulator.
        /// </summary>
        /// <param name="modulator">The modulator to unregister.</param>
        void UnregisterPitchModulator(CLATRModulator<float> modulator);
	}
}
