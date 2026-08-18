// CLATR - CL Audio Tools for Unity
// Copyright (c) 2018-2026 Christopher Lane
// Licensed under the MIT License. See LICENSE at the repository root.

using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using CLATR;

public class MusicLoader : MonoBehaviour {


	public LayeredMusicAsset track1;
	public LayeredMusicAsset track2;
	public LayeredMusicAsset track3;

	public bool play1;
	public bool play2;
	public bool play3;
	public bool play1Faded;
	public bool play2Faded;
	public bool play3Faded;
	public float fadeOverride1 = 2f;
	public float fadeOverride2 = 4f;
	public float fadeOverride3 = 8f;
	public float startDelay = 0f;

	public bool stop;
	public float stopDelay = 0f;
	public bool stopFaded;
	public float stopFadeOverride = 2f;
	
	private LayeredMusicPlayer player;

	// Use this for initialization
	void Start () 
	{
		player = GetComponent<LayeredMusicPlayer>();	
	}
	
	// Update is called once per frame
	void Update () 
	{
		if (play1)
		{
			if (player.musicStack != track1) player.LoadMusic(track1);
			player.Play(AudioSettings.dspTime + startDelay);
			play1 = false;
		}
		if (play2)
        {
	        if (player.musicStack != track2) player.LoadMusic(track2);
	        player.Play(AudioSettings.dspTime + startDelay);
	        play2 = false;
        }
		if (play3)
        {
	        if (player.musicStack != track3) player.LoadMusic(track3);
	        player.Play(AudioSettings.dspTime + startDelay);
			play3 = false;
        }

		if (play1Faded)
		{
			play1Faded = false;
			if (player.musicStack != track1) player.LoadMusic(track1);
			player.Play(fadeOverride1, AudioSettings.dspTime + startDelay);
		}
		if (play2Faded)
		{
			play2Faded = false;
			if (player.musicStack != track2) player.LoadMusic(track2);
			player.Play(fadeOverride2, AudioSettings.dspTime + startDelay);
		}
		if (play3Faded)
		{
			play3Faded = false;
			if (player.musicStack != track3) player.LoadMusic(track3);
			player.Play(fadeOverride3, AudioSettings.dspTime + startDelay);
		}
		if (stop)
		{
			player.Stop(AudioSettings.dspTime + stopDelay);
			stop = false;
		}

		if (stopFaded)
		{
			player.Stop(stopFadeOverride, AudioSettings.dspTime + stopDelay);
			stopFaded = false;
		}
	}
}
