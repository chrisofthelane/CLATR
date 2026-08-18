// CLATR - CL Audio Tools for Unity
// Copyright (c) 2018-2026 Christopher Lane
// Licensed under the MIT License. See LICENSE at the repository root.

using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace CLATR
{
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

		public delegate void CollisionEnter(Collision collision);
		public event CollisionEnter OnAllowedCollisionEnter;

		public delegate void CollisionExit(Collision collision);
		public event CollisionExit OnAllowedCollisionExit;

		public delegate void CollisionStay(Collision collision);
		public event CollisionStay OnAllowedCollisionStay;

		public bool allowCollisionEnter = true;
		public bool allowCollisionExit = true;
		public bool allowCollisionStay;

		public List<string> allowedTags;

		public void AddTagToAllowedList(string tag)
		{
			if (!allowedTags.Contains(tag))
			{
				allowedTags.Add(tag);
			}
		}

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
