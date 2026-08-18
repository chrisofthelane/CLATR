// CLATR - CL Audio Tools for Unity
// Copyright (c) 2018-2026 Christopher Lane
// Licensed under the MIT License. See LICENSE at the repository root.

using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace CLATR
{
	public class SamplerEventDispatcher
	{
		public event SamplerWillRequestPlay OnSamplerWillRequestPlay;
		public event SamplerDidRequestPlay OnSamplerDidRequestPlay;
		public event SamplerWillRequestStop OnSamplerWillRequestStop;
		public event SamplerDidRequestStop OnSamplerDidRequestStop;

		public void SendOnSamplerWillRequestPlay()
		{
			if (OnSamplerWillRequestPlay != null)
            {
				OnSamplerWillRequestPlay();
            }
		}

		public void SendOnSamplerDidRequestPlay()
        {
            if (OnSamplerDidRequestPlay != null)
            {
				OnSamplerDidRequestPlay();
            }
        }

		public void SendOnSamplerWillRequestStop()
        {
            if (OnSamplerWillRequestStop != null)
            {
				OnSamplerWillRequestStop();
            }
        }

		public void SendOnSamplerDidRequestStop()
        {
            if (OnSamplerDidRequestStop != null)
            {
				OnSamplerDidRequestStop();
            }
        }
	}
}
