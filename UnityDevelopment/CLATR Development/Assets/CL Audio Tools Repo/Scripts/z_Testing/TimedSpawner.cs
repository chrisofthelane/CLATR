// CLATR - CL Audio Tools for Unity
// Copyright (c) 2018-2026 Christopher Lane
// Licensed under the MIT License. See LICENSE at the repository root.

using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class TimedSpawner : MonoBehaviour {

	public bool spawningOn;
	public GameObject prefabToSpawn;
    [Range(0.0f, 10f)]
	public float timerMin;
	[Range(0.0f, 10f)]
	public float timerMax;

	private float timeOfNextSpawn;
	private int spawnCount;
	
	void Update () {
		if (spawningOn && Time.time > timeOfNextSpawn)
		{
			spawnCount++;
			var spawnedObject = Instantiate(prefabToSpawn, transform);
			spawnedObject.transform.name = spawnedObject.transform.name + " " + spawnCount;
			timeOfNextSpawn = GetNextSpawnTime();
		}
	}

    float GetNextSpawnTime()
	{
		return Time.time + Random.Range(timerMin, timerMax);
	}
}
