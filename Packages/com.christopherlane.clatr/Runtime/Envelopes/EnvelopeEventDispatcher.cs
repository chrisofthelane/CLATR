// CLATR - CL Audio Tools for Unity
// Copyright (c) 2018-2026 Christopher Lane
// Licensed under the MIT License. See LICENSE at the repository root.

using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace CLATR
{
	public class EnvelopeEventDispatcher
	{
		public event EnvelopeDidRestart OnEnvelopeDidRestart;
		public event EnvelopeDidStop OnEnvelopeDidStop;

		public void SendOnEnvelopeDidRestart()
        {
			if (OnEnvelopeDidRestart != null)
            {
				OnEnvelopeDidRestart();
            }
        }

		public void SendOnEnvelopeDidStop()
        {
            if (OnEnvelopeDidStop != null)
            {
                OnEnvelopeDidStop();
            }
        }
	}
}
