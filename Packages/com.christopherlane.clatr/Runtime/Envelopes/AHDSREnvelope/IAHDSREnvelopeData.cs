// CLATR - CL Audio Tools for Unity
// Copyright (c) 2018-2026 Christopher Lane
// Licensed under the MIT License. See LICENSE at the repository root.

using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace CLATR 
{   
	public interface IAHDSREnvelopeData
    {
		AHDSREnvelopeData.EnvelopeStartMode StartMode();
		float Peak();
        float Attack();
        float Hold();
        float Decay();
        float Sustain();
        float Release();
		float MaxValue();

		AnimationCurve AttackCurve();
		AnimationCurve DecayCurve();
		AnimationCurve ReleaseCurve();
		
		void UpdateValues();
		bool SettingsDirtied();
		void UndirtySettings();
        void DirtySettings();
    }
}

