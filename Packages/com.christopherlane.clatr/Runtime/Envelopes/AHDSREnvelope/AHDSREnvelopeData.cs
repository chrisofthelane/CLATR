// CLATR - CL Audio Tools for Unity
// Copyright (c) 2018-2026 Christopher Lane
// Licensed under the MIT License. See LICENSE at the repository root.

using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace CLATR
{
	/// <summary>
	/// The serialized settings of an AHDSR envelope: start mode, peak, attack, hold, decay, sustain and release, plus custom curve shapes. Shown in the Inspector by envelope assets and components.
	/// </summary>
	[System.Serializable]
	public class AHDSREnvelopeData
	{            
		/// <summary>How an envelope behaves when started while it is already running.</summary>
		public enum EnvelopeStartMode
		{
			/// <summary>Attack from the current level (carry on if already sustaining).</summary>
			Catch,
			/// <summary>Attack again only if off or releasing; otherwise carry on.</summary>
			Legato,
			/// <summary>Drop to silence and start a fresh attack.</summary>
			Retrigger
		};

		/// <summary>
		/// <para>How the envelope behaves when started while it is already running.</para>
		/// <para>Catch: attack from the current level (carry on if already sustaining).</para>
		/// <para>Legato: attack again only if off or releasing; otherwise carry on.</para>
		/// <para>Retrigger: drop to silence and start a fresh attack.</para>
		/// </summary>
		public EnvelopeStartMode startMode;

		/// <summary>Backing field for the peak level.</summary>
		[SerializeField]
		protected float peak = 1.0f;
		/// <summary>Backing field for the attack time, in seconds.</summary>
		[SerializeField]
		protected float attack;
		
		/// <summary>Backing field for the hold time, in seconds.</summary>
		[SerializeField]
		protected float hold;
		/// <summary>Backing field for the decay time, in seconds.</summary>
		[SerializeField]
		protected float decay;
		/// <summary>Backing field for the sustain level, 0 to 1.</summary>
		[SerializeField, Range(0f, 1f)]
		protected float sustain = 1.0f;
		/// <summary>Backing field for the release time, in seconds.</summary>
		[SerializeField]
		protected float release;
		
		/// <summary>Backing field for the attack curve.</summary>
		[SerializeField]
		protected AnimationCurve attackCurve = new AnimationCurve(new Keyframe[]{new Keyframe(0,0),new Keyframe(1,1,3,1)});
		/// <summary>Backing field for the decay curve.</summary>
		[SerializeField]
		protected AnimationCurve decayCurve = new AnimationCurve(new Keyframe[]{new Keyframe(0,1, 1, -3),new Keyframe(1,0)});
		/// <summary>Backing field for the release curve.</summary>
		[SerializeField]
		protected AnimationCurve releaseCurve = new AnimationCurve(new Keyframe[]{new Keyframe(0,1, 1, -3),new Keyframe(1,0)});
		
		/// <summary>
		/// Backing field for <see cref="SettingsDirty"/>. Set when a setting changes; cleared with <see cref="SetSettingsDirty"/>.
		/// </summary>
		protected bool settingsDirtied;

		//ignore warning that these values are never assigned, as they are used only in the editor
		#pragma warning disable 0414
		/// <summary>Inspector only: the top of the peak slider.</summary>
		[SerializeField]
		protected float peakMaxDisplay = 1.0f;
		/// <summary>Inspector only: the top of the attack slider, in seconds.</summary>
		[SerializeField]
		protected float attackMaxDisplay = 10.0f;
		/// <summary>Inspector only: the top of the hold slider, in seconds.</summary>
		[SerializeField]
		protected float holdMaxDisplay = 10.0f;
		/// <summary>Inspector only: the top of the decay slider, in seconds.</summary>
		[SerializeField]
		protected float decayMaxDisplay = 10.0f;
		/// <summary>Inspector only: the top of the release slider, in seconds.</summary>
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

        /// <summary>
        /// The attack shape, used with the CustomCurves interpolation style. Should run from (0, 0) to (1, 1).
        /// </summary>
        public AnimationCurve AttackCurve
        {
	        get { return attackCurve; }
	        set
	        {
		        attackCurve = value;
		        SetSettingsDirty(true);
	        }
        }
        
        /// <summary>
        /// The decay shape, used with the CustomCurves interpolation style. Should run from (0, 1) to (1, 0).
        /// </summary>
        public AnimationCurve DecayCurve
        {
	        get { return decayCurve; }
	        set
	        {
		        decayCurve = value;
		        SetSettingsDirty(true);
	        }
        }
        
        /// <summary>
        /// The release shape, used with the CustomCurves interpolation style. Should run from (0, 1) to (1, 0).
        /// </summary>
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
		/// Re-applies every serialized value through its property setter, which marks the settings dirty. Useful after values were changed directly, for example by Inspector edits or undo.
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

		/// <summary>Whether a setting changed since the dirty flag was last cleared.</summary>
		/// <returns>True if a setting changed.</returns>
		public bool SettingsDirty()
		{
			return settingsDirtied;
		}

		/// <summary>Sets or clears the dirty flag. The property setters set it automatically.</summary>
		/// <param name="state">True to mark the settings as changed.</param>
		public void SetSettingsDirty(bool state)
        {
			settingsDirtied = state;
        }      
	}   
}