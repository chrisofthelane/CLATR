// CLATR - CL Audio Tools for Unity
// Copyright (c) 2018-2026 Christopher Lane
// Licensed under the MIT License. See LICENSE at the repository root.

using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using CLATR;

public class SamplerControlDEBUG : MonoBehaviour {

	public CLATRSampler sampler;
	public AudioEnvelopeBase envelopeBase;
	public float stopDelay;
	
	MusicalSamplerTrigger musicalSamplerTrigger;

	
    public bool play;
    public bool stop;

	void Awake () {
		sampler = CLATRRuntimeTools.FindNearbyInstanceOfClass<CLATRSampler>(this, sampler);
		musicalSamplerTrigger = CLATRRuntimeTools.FindNearbyInstanceOfClass<MusicalSamplerTrigger>(this);
	}

	void Update () {
        if (play)
        {
            play = false;
            sampler.Play();
        }

        if (stop)
        {
            stop = false;
            sampler.Stop(scheduledTime: AudioSettings.dspTime + stopDelay);
        }

		if(Input.GetKeyDown(KeyCode.P))
		{
			sampler.Play();
		}
		if (Input.GetKeyDown(KeyCode.O))
        {
            sampler.Stop();
        }

		if (Input.GetKeyDown(KeyCode.M))
        {
			if (musicalSamplerTrigger != null) musicalSamplerTrigger.TriggerStart();

        }
        if (Input.GetKeyDown(KeyCode.N))
        {
			if (musicalSamplerTrigger != null) musicalSamplerTrigger.TriggerStop();
        }

		if (Input.GetKeyDown(KeyCode.E))
		{
			if (envelopeBase != null) envelopeBase.StartEnvelope();
		}
		if (Input.GetKeyDown(KeyCode.R))
        {
			if (envelopeBase != null) envelopeBase.ReleaseEnvelope();
        }
		if (Input.GetKeyDown(KeyCode.T))
        {
            if (envelopeBase != null) envelopeBase.StopEnvelope();
        }
  
	}
}
