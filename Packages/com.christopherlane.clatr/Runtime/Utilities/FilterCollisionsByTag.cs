// CLATR - CL Audio Tools for Unity
// Copyright (c) 2018-2026 Christopher Lane
// Licensed under the MIT License. See LICENSE at the repository root.

using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace CLATR
{
	/// <summary>
	/// Passes on this object's collisions only when the other object's tag is in <see cref="allowedTags"/>. Triggers such as TriggerSamplerByCollision can listen to it instead of to every collision.
	/// </summary>
	[AddComponentMenu("CLATR/Utility/Filter Collisions By Tag")]
	[RequireComponent(typeof(Rigidbody))]
	public class FilterCollisionsByTag : MonoBehaviour
	{

		/// <summary>
		/// Text area where notes about the specific instance's implementation. 
		/// It's helpful in a modular system like this to leave notes about what a specific component is being used for.
		/// </summary>
		[SerializeField]
		[TextArea]
		private string implementationNotes;

		/// <summary>Handler for <see cref="OnAllowedCollisionEnter"/>.</summary>
		/// <param name="collision">Unity's collision data.</param>
		public delegate void CollisionEnter(Collision collision);
		/// <summary>
		/// Raised from OnCollisionEnter when <see cref="allowCollisionEnter"/> is on and the other object's tag is allowed.
		/// </summary>
		public event CollisionEnter OnAllowedCollisionEnter;

		/// <summary>Handler for <see cref="OnAllowedCollisionExit"/>.</summary>
		/// <param name="collision">Unity's collision data.</param>
		public delegate void CollisionExit(Collision collision);
		/// <summary>
		/// Raised from OnCollisionExit when <see cref="allowCollisionExit"/> is on and the other object's tag is allowed.
		/// </summary>
		public event CollisionExit OnAllowedCollisionExit;

		/// <summary>Handler for <see cref="OnAllowedCollisionStay"/>.</summary>
		/// <param name="collision">Unity's collision data.</param>
		public delegate void CollisionStay(Collision collision);
		/// <summary>
		/// Raised every physics step from OnCollisionStay when <see cref="allowCollisionStay"/> is on and the other object's tag is allowed.
		/// </summary>
		public event CollisionStay OnAllowedCollisionStay;

		/// <summary>Whether collision enters are passed on.</summary>
		public bool allowCollisionEnter = true;
		/// <summary>Whether collision exits are passed on.</summary>
		public bool allowCollisionExit = true;
		/// <summary>Whether ongoing collisions are passed on, every physics step. Off by default.</summary>
		public bool allowCollisionStay;

		/// <summary>Tags whose collisions are passed on. Tags are matched exactly.</summary>
		public List<string> allowedTags;

		/// <summary>Adds a tag to <see cref="allowedTags"/>, if it is not already there.</summary>
		/// <param name="tag">The tag to allow.</param>
		public void AddTagToAllowedList(string tag)
		{
			if (!allowedTags.Contains(tag))
			{
				allowedTags.Add(tag);
			}
		}

		/// <summary>Removes a tag from <see cref="allowedTags"/>.</summary>
		/// <param name="tag">The tag to stop allowing.</param>
		public void RemoveTagFromAllowedList(string tag)
		{
			if (allowedTags.Contains(tag))
			{
				allowedTags.Remove(tag);
			}
		}

		private void OnCollisionEnter(Collision collision)
		{

			if (allowCollisionEnter && allowedTags.Contains(collision.gameObject.tag))
			{

				if (OnAllowedCollisionEnter != null)
				{
					OnAllowedCollisionEnter(collision);
				}
			}
		}

		private void OnCollisionExit(Collision collision)
		{
			if (allowCollisionExit && allowedTags.Contains(collision.gameObject.tag))
			{
				if (OnAllowedCollisionExit != null)
				{
					OnAllowedCollisionExit(collision);
				}
			}
		}

		private void OnCollisionStay(Collision collision)
		{
			if (allowCollisionStay && allowedTags.Contains(collision.gameObject.tag))
			{
				if (OnAllowedCollisionStay != null)
				{
					OnAllowedCollisionStay(collision);
				}
			}
		}
	}
}
