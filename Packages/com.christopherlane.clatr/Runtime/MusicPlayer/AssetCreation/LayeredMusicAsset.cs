// CLATR - CL Audio Tools for Unity
// Copyright (c) 2018-2026 Christopher Lane
// Licensed under the MIT License. See LICENSE at the repository root.

using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace CLATR
{      
	/// <summary>
	/// A piece of layered music for <see cref="LayeredMusicPlayer"/>: its layers, their volume groups, and the fade and transition settings.
	/// </summary>
	[CreateAssetMenu(fileName = "New Layered Music Asset", menuName = "CLATR/Music/Layered Music Asset", order = 1)]
	public class LayeredMusicAsset : ScriptableObject
	{
		/// <summary>
		/// <para>Whether to use the Simple or Advanced settings.</para>
		/// <para>Simple: A single fade time is used for all layers to start/stop and fade.</para>
		/// <para>Advanced: Additional settings for each layer's start/stop/fade times, and custom Transitions per layer.</para>
        /// </summary>
		public FeatureMode featureMode;

        /// <summary>
        /// The list of music layers that make up this asset.
        /// </summary>
		public List<MusicLayerAssignment> musicLayerAssignments = new List<MusicLayerAssignment>();

        /// <summary>
        /// A single fade time used for all layers when in Simple feature mode. 
        /// </summary>
		[Range(0.0f, 10.0f)]
		public float simpleFadeTime = 2.0f;

        /// <summary>
        /// The transitions to play for layers that use the shared transitions instead of custom ones.
        /// </summary>
		public MusicTransitionsAsset sharedTransitions;

        /// <summary>Adds a new layer with default settings.</summary>
        public void AddNewLayer(){
	        musicLayerAssignments.Add(new MusicLayerAssignment());
        }
	}
}