// CLATR - CL Audio Tools for Unity
// Copyright (c) 2018-2026 Christopher Lane
// Licensed under the MIT License. See LICENSE at the repository root.

using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using CLATR;

public class CubeKicker : MonoBehaviour {

	Rigidbody rb;   

	void Start () 
	{
		rb = GetComponent<Rigidbody>();
	}

	void Update () 
	{
		if (Input.GetKeyDown(KeyCode.K))
        {
			rb.linearVelocity = Vector3.zero;
			rb.angularVelocity = Vector3.zero;
            rb.AddForce(new Vector3(Random.Range(-50.0f, 50.0f), Random.Range(300.0f, 700.0f), Random.Range(-50.0f, 50.0f)));
			rb.AddTorque(transform.up * Random.Range(0.0f, 10.0f));
			rb.AddTorque(transform.right * Random.Range(0.0f, 10.0f));
        }		

		if (Input.GetKeyDown(KeyCode.J))
        {
            rb.linearVelocity = Vector3.zero;
            rb.angularVelocity = Vector3.zero;
            rb.AddForce(new Vector3(Random.Range(-40.0f, 40.0f), Random.Range(100.0f, 250.0f), Random.Range(-40.0f, 40.0f)));
            rb.AddTorque(transform.up * Random.Range(0.0f, 10.0f));
            rb.AddTorque(transform.right * Random.Range(0.0f, 10.0f));
        }       

		if (Input.GetKeyDown(KeyCode.H))
        {
            rb.linearVelocity = Vector3.zero;
            rb.angularVelocity = Vector3.zero;
            rb.AddForce(new Vector3(Random.Range(-20.0f, 20.0f), Random.Range(30.0f, 75.0f), Random.Range(-20.0f, 20.0f)));
            rb.AddTorque(transform.up * Random.Range(0.0f, 10.0f));
            rb.AddTorque(transform.right * Random.Range(0.0f, 10.0f));
        }       

		if (Input.GetKey(KeyCode.U))
        {
            rb.AddForce(new Vector3(0, Random.Range(100.0f, 200.0f), 0));
        }     

		if (Input.GetKey(KeyCode.Y))
        {
            rb.AddForce(new Vector3(0, Random.Range(-200.0f, -100.0f), 0));
        }     

        
	}
   
}
