// CLATR - CL Audio Tools for Unity
// Copyright (c) 2018-2026 Christopher Lane
// Licensed under the MIT License. See LICENSE at the repository root.

using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace CLATR
{
	/// <summary>
	/// Events an envelope raises. Reach it through an envelope's <see cref="AudioEnvelopeBase.envelopeEventDispatcher"/>.
	/// </summary>
	public class EnvelopeEventDispatcher
	{
		/// <summary>Raised each time the envelope starts its attack.</summary>
		public event EnvelopeDidRestart OnEnvelopeDidRestart;
		/// <summary>Raised when the envelope turns off, after its release or a stop.</summary>
		public event EnvelopeDidStop OnEnvelopeDidStop;

		/// <summary>Raises <see cref="OnEnvelopeDidRestart"/>. Called by envelope implementations.</summary>
		public void SendOnEnvelopeDidRestart()
        {
			if (OnEnvelopeDidRestart != null)
            {
				OnEnvelopeDidRestart();
            }
        }

		/// <summary>Raises <see cref="OnEnvelopeDidStop"/>. Called by envelope implementations.</summary>
		public void SendOnEnvelopeDidStop()
        {
            if (OnEnvelopeDidStop != null)
            {
                OnEnvelopeDidStop();
            }
        }
	}
}
