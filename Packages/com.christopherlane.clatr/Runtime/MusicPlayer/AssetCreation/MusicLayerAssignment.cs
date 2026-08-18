// CLATR - CL Audio Tools for Unity
// Copyright (c) 2018-2026 Christopher Lane
// Licensed under the MIT License. See LICENSE at the repository root.

using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace CLATR
{
	[System.Serializable]
    public class MusicLayerAssignment
    {
        [SerializeField]
        private MusicLayer musicLayer;
        public MusicLayer MusicLayer { get { return musicLayer; } }

        [SerializeField]
        private LetteredGroup volumeGroup;
        public LetteredGroup VolumeGroup { get { return volumeGroup; } }

        public MusicLayerAssignment(){
            musicLayer = new MusicLayer();
        }
        
    }
}
