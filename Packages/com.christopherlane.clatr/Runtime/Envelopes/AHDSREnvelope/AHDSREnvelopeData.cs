// CLATR - CL Audio Tools for Unity
// Copyright (c) 2018-2026 Christopher Lane
// Licensed under the MIT License. See LICENSE at the repository root.

using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace CLATR
{
	[System.Serializable]
	public class AHDSREnvelopeData
	{            
		public enum EnvelopeStartMode
		{
			Catch,
			Legato,
			Retrigger
		};

        /// <summary>
		/// <para>The start mode of the envelope when the envelope is triggered.</para>
		/// <para>Catch: Move from current envelope value towards the Attack value.</para>
		/// <para>Legato: Stay at the current sustain value during overlapping notes.</para>
		/// <para>Retrigger: Always jump to silence and start the Attack phase from scratch.</para>
        /// </summary>
		public EnvelopeStartMode startMode;

		[SerializeField]
		protected float peak = 1.0f;
		[SerializeField]
		protected float attack;
		
		[SerializeField]
		protected float hold;
		[SerializeField]
		protected float decay;
		[SerializeField, Range(0f, 1f)]
		protected float sustain = 1.0f;
		[SerializeField]
		protected float release;
		
		[SerializeField]
		protected AnimationCurve attackCurve = new AnimationCurve(new Keyframe[]{new Keyframe(0,0),new Keyframe(1,1,3,1)});
		[SerializeField]
		protected AnimationCurve decayCurve = new AnimationCurve(new Keyframe[]{new Keyframe(0,1, 1, -3),new Keyframe(1,0)});
		[SerializeField]
		protected AnimationCurve releaseCurve = new AnimationCurve(new Keyframe[]{new Keyframe(0,1, 1, -3),new Keyframe(1,0)});
		
		protected bool settingsDirtied;

		//ignore warning that these values are never assigned, as they are used only in the editor
		#pragma warning disable 0414
		[SerializeField]
		protected float peakMaxDisplay = 1.0f;
		[SerializeField]
		protected float attackMaxDisplay = 10.0f;
		[SerializeField]
		protected float holdMaxDisplay = 10.0f;
		[SerializeField]
		protected float decayMaxDisplay = 10.0f;
		[SerializeField]
		protected float releaseMaxDisplay = 10.0f;
		#pragma warning restore 0414

        /// <summary>
		/// <para>Gets or sets the Peak value.</para>
		/// <para>Typically between 0.0 and 1.0, this is the value reached at the end of the attack phase.</para> 
        /// </summary>
        /// <value>The peak.</value>
		public float Peak
		{
			get { return peak; }
			set
			{
				peak = value;
				SetSettingsDirty(true);
			}
		}

        /// <summary>
		/// Gets or sets the attack time (in seconds).
        /// </summary>
        /// <value>The attack time.</value>
		public float Attack
		{
			get { return attack; }
			set
			{
				attack = value;
				SetSettingsDirty(true);
			}
		}

		/// <summary>
        /// Gets or sets the hold time (in seconds).
        /// </summary>
        /// <value>The hold time.</value>
        public float Hold
        {
            get { return hold; }
            set
            {
                hold = value;
				SetSettingsDirty(true);
            }
        }

        /// <summary>
		/// Gets or sets the decay time (in seconds).
        /// </summary>
        /// <value>The decay time.</value>
		public float Decay
		{
			get { return decay; }
			set
			{
				decay = value;
				SetSettingsDirty(true);
			}
		}

        /// <summary>
		/// <para>Gets or sets the sustain amount.</para>
		/// <para>Should be between 0.0 and 1.0, as a percentage of the peak value that will be reached after the decay phase.</para>
        /// </summary>
        /// <value>The sustain.</value>
		public float Sustain
		{
			get { return sustain; }
			set
			{
				sustain = value;
				SetSettingsDirty(true);
			}
		}

        /// <summary>
		/// Gets or sets the release time (in seconds). 
        /// </summary>
        /// <value>The release time.</value>
		public float Release
		{
			get { return release; }
			set
			{
				release = value;
				SetSettingsDirty(true);
			}
		}

        public AnimationCurve AttackCurve
        {
	        get { return attackCurve; }
	        set
	        {
		        attackCurve = value;
		        SetSettingsDirty(true);
	        }
        }
        
        public AnimationCurve DecayCurve
        {
	        get { return decayCurve; }
	        set
	        {
		        decayCurve = value;
		        SetSettingsDirty(true);
	        }
        }
        
        public AnimationCurve ReleaseCurve
        {
	        get { return releaseCurve; }
	        set
	        {
		        releaseCurve = value;
		        SetSettingsDirty(true);
	        }
        }
        
        /// <summary>
		/// <para>Updates the settings using the full property methods.</para>
		/// <para>Can call from the hosting monobehaviors to catch inspector or editor changes of associated properties.</para>
        /// </summary>
		public void ValidateSettings()
		{
			//Can call from hosting monobehaviors to catch inspector changes of associated properties.
			Peak = peak;
			Attack = attack;
			Hold = hold;
			Decay = decay;
			Sustain = sustain;
			Release = release;
		}

		public bool SettingsDirty()
		{
			return settingsDirtied;
		}

		public void SetSettingsDirty(bool state)
        {
			settingsDirtied = state;
        }      
	}   
}