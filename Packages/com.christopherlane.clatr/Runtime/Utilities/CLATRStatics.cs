// CLATR - CL Audio Tools for Unity
// Copyright (c) 2018-2026 Christopher Lane
// Licensed under the MIT License. See LICENSE at the repository root.

using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace CLATR
{
	/// <summary>Constants shared across CLATR.</summary>
	public static class CLATRStatics {
	    /// <summary>
	    /// Script execution order of CLATR's samplers (<see cref="SimpleSampler"/>, <see cref="SimplePoolSampler"/>, <see cref="Sampler2D"/> and <see cref="LayeredOneShotSampler"/>). <see cref="SyncedSamplersPlayer"/> runs 50 after it, so the samplers it plays are set up first.
	    /// </summary>
	    public const int DefaultSamplerExecutionOrder = 0;
	}
}
