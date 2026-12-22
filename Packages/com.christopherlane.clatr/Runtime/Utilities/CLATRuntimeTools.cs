// CLATR - CL Audio Tools for Unity
// Copyright (c) 2018-2026 Christopher Lane
// Licensed under the MIT License. See LICENSE at the repository root.

using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace CLATR
{

	/// <summary>Where to look for a component, relative to a starting object.</summary>
	public enum CLATRSearchDirection
	{
		/// <summary>On the object itself.</summary>
		Home,
		/// <summary>On the object or its children (GetComponentInChildren).</summary>
		Children,
		/// <summary>On the object or its parents (GetComponentInParent).</summary>
		Parent,
	}

	/// <summary>Helpers for finding components nearby in the hierarchy.</summary>
	public static class CLATRRuntimeTools
	{
		//Helper functions to clearly communicate search parameters for finding classes.

        /// <summary>
        /// Use as a shortcut argument for searching across an object hierarchy.
        /// </summary>
        /// <returns>A CLATRSearchDirection array of the specified search locations.</returns>
		public static CLATRSearchDirection[] SearchHomeChildrenParent()
		{
			return new CLATRSearchDirection[] { CLATRSearchDirection.Home, CLATRSearchDirection.Children, CLATRSearchDirection.Parent };
		}

		/// <summary>
        /// Use as a shortcut argument for searching across an object hierarchy.
        /// </summary>
        /// <returns>A CLATRSearchDirection array of the specified search locations.</returns>
		public static CLATRSearchDirection[] SearchHomeThenChildren()
		{
			return new CLATRSearchDirection[] { CLATRSearchDirection.Home, CLATRSearchDirection.Children };
		}

		/// <summary>
        /// Use as a shortcut argument for searching across an object hierarchy.
        /// </summary>
        /// <returns>A CLATRSearchDirection array of the specified search locations.</returns>
		public static CLATRSearchDirection[] SearchHomeOnly()
		{
			return new CLATRSearchDirection[] { CLATRSearchDirection.Home };
		}

		/// <summary>
        /// Use as a shortcut argument for searching across an object hierarchy.
        /// </summary>
        /// <returns>A CLATRSearchDirection array of the specified search locations.</returns>
		public static CLATRSearchDirection[] SearchChildrenOnly()
		{
			return new CLATRSearchDirection[] { CLATRSearchDirection.Children };
		}

		/// <summary>
        /// Use as a shortcut argument for searching across an object hierarchy.
        /// </summary>
        /// <returns>A CLATRSearchDirection array of the specified search locations.</returns>
		public static CLATRSearchDirection[] SearchParentOnly()
		{
			return new CLATRSearchDirection[] { CLATRSearchDirection.Parent };
		}

		/// <summary>
		/// <para>Null check that also catches Unity's "fake null" objects.</para>
		/// <para>For a generic T that is not constrained to UnityEngine.Object, == compares references only. In the Editor,
		/// GetComponent can return a placeholder object for a missing component that is not reference-null, which would
		/// end a search early and hand back an unusable object.</para>
		/// </summary>
		private static bool IsNull<T>(T instance) where T : class
		{
			if (instance == null) return true;
			UnityEngine.Object unityObject = instance as UnityEngine.Object;
			return !ReferenceEquals(unityObject, null) && unityObject == null;
		}

		/// <summary>
		/// Finds a component near the calling component. If a valid instance is passed in, it is returned without searching. Logs a warning if nothing is found.
		/// </summary>
		/// <param name="callingComponent">The component doing the search. The search starts on its GameObject.</param>
		/// <param name="requestedInstance">An instance already assigned, for example from the Inspector. Returned as-is if it is not null.</param>
		/// <param name="searchDirections">The places to search, in order. Defaults to Home, then Children, then Parent.</param>
		/// <typeparam name="T">The component or interface type to find.</typeparam>
		/// <returns>The instance found, or null.</returns>
		public static T FindNearbyInstanceOfClass<T>(Component callingComponent, T requestedInstance = null, CLATRSearchDirection[] searchDirections = null) where T : class
		{
			T bestInstance = requestedInstance;

			if (IsNull(bestInstance))
			{
				//Use default search directions (home, children, parent) if none provided
				if (searchDirections == null)
				{
					searchDirections = CLATRRuntimeTools.SearchHomeChildrenParent();
				}

				foreach (CLATRSearchDirection direction in searchDirections)
				{
					switch (direction)
					{
						case CLATRSearchDirection.Home:
							bestInstance = callingComponent.GetComponent<T>();
							break;
						case CLATRSearchDirection.Children:
							bestInstance = callingComponent.GetComponentInChildren<T>();
							break;
						case CLATRSearchDirection.Parent:
							bestInstance = callingComponent.GetComponentInParent<T>();
							break;
						default:
							break;
					}

					if (!IsNull(bestInstance)) { break; }
				}
			}
			if (IsNull(bestInstance)) Debug.LogWarning("No instance of type " + typeof(T).ToString() + " found to assign! From: " + callingComponent.name);
            
			if (IsNull(bestInstance)) return null;
			return bestInstance;
		}

		/// <summary>
		/// Finds a component near a given GameObject, or near the calling component if no GameObject is given. Logs a warning if nothing is found.
		/// </summary>
		/// <param name="callingComponent">The component doing the search. Used as the start when objectHoldingClass is null, and named in the warning.</param>
		/// <param name="objectHoldingClass">The GameObject to start the search on. Can be null.</param>
		/// <param name="searchDirections">The places to search, in order. Defaults to Home, then Children, then Parent.</param>
		/// <typeparam name="T">The component or interface type to find.</typeparam>
		/// <returns>The instance found, or null.</returns>
		public static T FindNearbyInstanceOfClass<T>(Component callingComponent, GameObject objectHoldingClass, CLATRSearchDirection[] searchDirections = null) where T : class
		{

			T bestInstance = null;

			//Use default search directions (same, down, up) if none provided
			if (searchDirections == null)
			{
				searchDirections = new CLATRSearchDirection[3] { CLATRSearchDirection.Home, CLATRSearchDirection.Children, CLATRSearchDirection.Parent };
			}

			Component searchLocation = objectHoldingClass != null ? objectHoldingClass.transform : callingComponent;

			foreach (CLATRSearchDirection direction in searchDirections)
			{
				switch (direction)
				{
					case CLATRSearchDirection.Home:
						bestInstance = searchLocation.GetComponent<T>();
						break;
					case CLATRSearchDirection.Children:
						bestInstance = searchLocation.GetComponentInChildren<T>();
						break;
					case CLATRSearchDirection.Parent:
						bestInstance = searchLocation.GetComponentInParent<T>();
						break;
					default:
						break;
				}

				if (!IsNull(bestInstance)) { break; }
			}

			if (IsNull(bestInstance)) Debug.LogWarning("No instance of type " + typeof(T).ToString() + " found to assign! From: " + callingComponent.name);

			if (IsNull(bestInstance)) return null;
			return bestInstance;
		}

		/// <summary>Finds a component near a GameObject. Logs a warning if nothing is found.</summary>
		/// <param name="objectHoldingClass">The GameObject to start the search on. If null, returns null without a warning.</param>
		/// <param name="searchDirections">The places to search, in order. Defaults to Home, then Children, then Parent.</param>
		/// <typeparam name="T">The component or interface type to find.</typeparam>
		/// <returns>The instance found, or null.</returns>
		public static T FindNearbyInstanceOfClassOnObject<T>(GameObject objectHoldingClass, CLATRSearchDirection[] searchDirections = null) where T : class
		{
			//Abort if there is no object passed in
			if (objectHoldingClass == null)
			{
				return null;
			}

			T bestInstance = null;

			//Use default search directions (same, down, up) if none provided
			if (searchDirections == null)
			{
				searchDirections = new CLATRSearchDirection[3] { CLATRSearchDirection.Home, CLATRSearchDirection.Children, CLATRSearchDirection.Parent };
			}

			foreach (CLATRSearchDirection direction in searchDirections)
			{
				switch (direction)
				{
					case CLATRSearchDirection.Home:
						bestInstance = objectHoldingClass.GetComponent<T>();
						break;
					case CLATRSearchDirection.Children:
						bestInstance = objectHoldingClass.GetComponentInChildren<T>();
						break;
					case CLATRSearchDirection.Parent:
						bestInstance = objectHoldingClass.GetComponentInParent<T>();
						break;
					default:
						break;
				}

				if (!IsNull(bestInstance)) { break; }
			}

			if (IsNull(bestInstance)) Debug.LogWarning("No instance of type " + typeof(T).ToString() + " found to assign! From: " + objectHoldingClass.name);

			if (IsNull(bestInstance)) return null;
			return bestInstance;
		}
	}
}
