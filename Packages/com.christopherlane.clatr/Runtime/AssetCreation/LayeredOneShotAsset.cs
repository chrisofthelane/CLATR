// CLATR - CL Audio Tools for Unity
// Copyright (c) 2018-2026 Christopher Lane
// Licensed under the MIT License. See LICENSE at the repository root.

using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace CLATR
{      
	/// <summary>
	/// A layered one-shot sound for <see cref="LayeredOneShotSampler"/>: several layers that play together, each with its own zone map, delay and volume settings.
	/// </summary>
	[CreateAssetMenu(fileName = "New Layered OneShot Asset", menuName = "CLATR/Sampler/Layered OneShot Asset", order = 1)]
	public class LayeredOneShotAsset : ScriptableObject
	{
		
        /// <summary>The layers that make up the sound.</summary>
        public List<OneShotSamplerLayer> layers = new List<OneShotSamplerLayer>();

        /// <summary>Adds a new layer with default settings.</summary>
        /// <param name="layerName">Name of the new layer.</param>
        public void AddNewLayer(string layerName){
	        layers.Add(new OneShotSamplerLayer(layerName));
        }
	}
}