// CLATR - CL Audio Tools for Unity
// Copyright (c) 2018-2026 Christopher Lane
// Licensed under the MIT License. See LICENSE at the repository root.

using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace CLATR
{
    /// <summary>
    /// A layer in a <see cref="LayeredMusicAsset"/>, together with the volume group it belongs to.
    /// </summary>
	[System.Serializable]
    public class MusicLayerAssignment
    {
        [SerializeField]
        private MusicLayer musicLayer;
        /// <summary>The layer.</summary>
        public MusicLayer MusicLayer { get { return musicLayer; } }

        [SerializeField]
        private LetteredGroup volumeGroup;
        /// <summary>
        /// The volume group the layer belongs to, set with <see cref="LayeredMusicPlayer.SetGroupVolume"/>. None means the layer is in no group.
        /// </summary>
        public LetteredGroup VolumeGroup { get { return volumeGroup; } }

        /// <summary>Creates an assignment holding a new layer with default settings.</summary>
        public MusicLayerAssignment(){
            musicLayer = new MusicLayer();
        }
        
    }
}
