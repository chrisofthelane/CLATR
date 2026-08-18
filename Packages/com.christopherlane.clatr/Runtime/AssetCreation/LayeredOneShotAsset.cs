// CLATR - CL Audio Tools for Unity
// Copyright (c) 2018-2026 Christopher Lane
// Licensed under the MIT License. See LICENSE at the repository root.

using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace CLATR
{      
	[CreateAssetMenu(fileName = "New Layered OneShot Asset", menuName = "CLATR/Sampler/Layered OneShot Asset", order = 1)]
	public class LayeredOneShotAsset : ScriptableObject
	{
		
        /// <summary>
        /// The list of music layers that make up this asset.
        /// </summary>
        public List<OneShotSamplerLayer> layers = new List<OneShotSamplerLayer>();

        public void AddNewLayer(string layerName){
	        layers.Add(new OneShotSamplerLayer(layerName));
        }
	}
}