// CLATR - CL Audio Tools for Unity
// Copyright (c) 2018-2026 Christopher Lane
// Licensed under the MIT License. See LICENSE at the repository root.

using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace CLATR
{
	/// <summary>
	/// Events a sampler raises around each play and stop request. Reach it through a sampler's <see cref="CLATRSampler.samplerEventDispatcher"/>.
	/// </summary>
	public class SamplerEventDispatcher
	{
		/// <summary>
		/// Raised before a play is scheduled. Listeners can delay the start with <see cref="ISampler.AddEventStartDelay"/>.
		/// </summary>
		public event SamplerWillRequestPlay OnSamplerWillRequestPlay;
		/// <summary>Raised after a play has been scheduled.</summary>
		public event SamplerDidRequestPlay OnSamplerDidRequestPlay;
		/// <summary>
		/// Raised before a stop is scheduled. Listeners can delay the stop with <see cref="ISampler.AddEventStopDelay"/>.
		/// </summary>
		public event SamplerWillRequestStop OnSamplerWillRequestStop;
		/// <summary>Raised after a stop has been scheduled.</summary>
		public event SamplerDidRequestStop OnSamplerDidRequestStop;

		/// <summary>Raises <see cref="OnSamplerWillRequestPlay"/>. Called by sampler implementations.</summary>
		public void SendOnSamplerWillRequestPlay()
		{
			if (OnSamplerWillRequestPlay != null)
            {
				OnSamplerWillRequestPlay();
            }
		}

		/// <summary>Raises <see cref="OnSamplerDidRequestPlay"/>. Called by sampler implementations.</summary>
		public void SendOnSamplerDidRequestPlay()
        {
            if (OnSamplerDidRequestPlay != null)
            {
				OnSamplerDidRequestPlay();
            }
        }

		/// <summary>Raises <see cref="OnSamplerWillRequestStop"/>. Called by sampler implementations.</summary>
		public void SendOnSamplerWillRequestStop()
        {
            if (OnSamplerWillRequestStop != null)
            {
				OnSamplerWillRequestStop();
            }
        }

		/// <summary>Raises <see cref="OnSamplerDidRequestStop"/>. Called by sampler implementations.</summary>
		public void SendOnSamplerDidRequestStop()
        {
            if (OnSamplerDidRequestStop != null)
            {
				OnSamplerDidRequestStop();
            }
        }
	}
}
