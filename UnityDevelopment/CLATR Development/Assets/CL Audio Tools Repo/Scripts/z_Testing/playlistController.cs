// CLATR - CL Audio Tools for Unity
// Copyright (c) 2018-2026 Christopher Lane
// Licensed under the MIT License. See LICENSE at the repository root.

using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class playlistController : MonoBehaviour {

	public CLATR.MusicPlaylistPlayer player;

	[Range(0, 100)]
	public int intensityControl;

	public int playlistIndex;

	public bool play;
	public bool stop;

    [Range(0, 1.0f)]
	public float volume;

	public int skipAmount;
	public bool skip;

	// Update is called once per frame
	void Update () 
	{
		player.SetIntensity(intensityControl);
		player.ManualPlaylistIndex = playlistIndex;
		player.SetVolume(volume);

		if (play)
		{
			player.Play();
			play = false;
		}

		if (stop)
		{
			player.Stop();
			stop = false;
		}

		if (skip)
		{
			skip = false;
			(player as CLATR.MusicPlaylistPlayer).QueueNextTrack(skipAmount);
		}
	}
}
