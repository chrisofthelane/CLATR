// CLATR - CL Audio Tools for Unity
// Copyright (c) 2018-2026 Christopher Lane
// Licensed under the MIT License. See LICENSE at the repository root.

using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace CLATR
{
	/// <summary>
	/// Something whose volume can follow modulators continuously while it plays, such as a sampler or a voice pool.
	/// </summary>
	public interface IVolumeModulationDestination
	{
		/// <summary>
        /// Registers a continuous volume modulator. This modulator will update the sampler's volume whenever the modulator's value changes.
        /// </summary>
        /// <param name="modulator">The modulator to register.</param>
        void RegisterVolumeModulator(CLATRModulator<float> modulator);


        /// <summary>
        /// Unregisters a continuous volume modulator.
        /// </summary>
        /// <param name="modulator">The modulator to unregister.</param>
        void UnregisterVolumeModulator(CLATRModulator<float> modulator);
	}
}
