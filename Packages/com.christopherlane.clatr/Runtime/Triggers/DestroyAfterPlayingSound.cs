// CLATR - CL Audio Tools for Unity
// Copyright (c) 2018-2026 Christopher Lane
// Licensed under the MIT License. See LICENSE at the repository root.

using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace CLATR
{
	/// <summary>
	/// Destroys this GameObject once its AudioSource has played and finished. Waits for the AudioSource to start first, so it can be added before playing.
	/// </summary>
	[AddComponentMenu("CLATR/Triggers/Destroy After Playing Sound")]
	[RequireComponent(typeof(AudioSource))]
	public class DestroyAfterPlayingSound : MonoBehaviour
	{      
		bool startedPlaying;
		private AudioSource audioSource;

		private void Start()
		{
			audioSource = GetComponent<AudioSource>();
		}

		// Update is called once per frame
		private void Update()
		{
			//If marked as not started, check for a playing audioSource.
			if (!startedPlaying)
            {
				startedPlaying = audioSource.isPlaying;
            }
			else
			{
				//AudioSource started, so check for not playing anymore
				if (!audioSource.isPlaying)
				{
					Destroy(this.gameObject);
				}
			}
		}
	}
}