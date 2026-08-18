// CLATR - CL Audio Tools for Unity
// Copyright (c) 2018-2026 Christopher Lane
// Licensed under the MIT License. See LICENSE at the repository root.

using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using CLATR;
public class MusicController : MonoBehaviour {

	LayeredMusicPlayer player;
    [Range(0, 100)]
	public int intensity;

	public bool send0;
	public bool send40;
	public bool send80;

	// Use this for initialization
	void Start () 
	{
		player = GetComponent<LayeredMusicPlayer>();
	}
	
	// Update is called once per frame
	void OnValidate () 
	{
		if (player)
    		player.Intensity = intensity;
		if (send0)
        {
            player.Intensity = 0;
            send0 = false;
        }
		if (send40)
		{
			player.Intensity = 40;
			send40 = false;
		}
		if (send80)
        {
            player.Intensity = 80;
            send80 = false;
        }
	}
}
