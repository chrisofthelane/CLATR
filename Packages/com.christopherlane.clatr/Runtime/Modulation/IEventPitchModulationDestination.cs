// CLATR - CL Audio Tools for Unity
// Copyright (c) 2018-2026 Christopher Lane
// Licensed under the MIT License. See LICENSE at the repository root.

using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace CLATR
{
	/// <summary>
	/// Something whose pitch can be set by modulators that are read once at the start of each sound, such as a sampler or a voice pool.
	/// </summary>
	public interface IEventPitchModulationDestination
	{
		/// <summary>
		/// Registers an event-rate pitch modulator. This modulator's value is only read/applied at the start of new events.
		/// </summary>
		/// <param name="modulator">The modulator to register.</param>
		void RegisterEventPitchModulator(CLATRModulator<float> modulator);

		/// <summary>
        /// Unregisters an event-rate pitch modulator.
        /// </summary>
        /// <param name="modulator">The modulator to unregister.</param>
        void UnregisterEventPitchModulator(CLATRModulator<float> modulator);
	}
}
