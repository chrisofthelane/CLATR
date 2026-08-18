// CLATR - CL Audio Tools for Unity
// Copyright (c) 2018-2026 Christopher Lane
// Licensed under the MIT License. See LICENSE at the repository root.

using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using CLATR;

public class VelocityToFloatTracker : MonoBehaviour {

	Rigidbody rb;
	FloatTracker floatTracker;

	// Use this for initialization
	void Start () {
		rb = GetComponent<Rigidbody>();
		floatTracker = GetComponent<FloatTracker>();
	}
	
	// Update is called once per frame
	void FixedUpdate () 
	{
		floatTracker.SetInputValue(rb.linearVelocity.magnitude);
	}
}
