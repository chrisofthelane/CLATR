// CLATR - CL Audio Tools for Unity
// Copyright (c) 2018-2026 Christopher Lane
// Licensed under the MIT License. See LICENSE at the repository root.

using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace CLATR
{

	public enum CLATRSearchDirection
	{
		Home,
		Children,
		Parent,
	}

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
        /// An alternative to GetComponent, this provides options for searching nearby objects for a match as well.
        /// </summary>
        /// <returns>The nearby instance of class.</returns>
        /// <param name="callingComponent">The component that is looking for a class.</param>
        /// <param name="requestedInstance">If a known and valid instance is passed in, it is simply assigned.</param>
		/// <param name="searchDirections">Search directions : The order to search nearby objects for a match.</param>
        /// <typeparam name="T">The 1st type parameter.</typeparam>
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
		/// <para>An alternative to GetComponent, this provides options for searching nearby objects for a match as well.</para>
		/// <para>This version allows passing in a game object to search for the class on.</para>
		/// </summary>
        /// <returns>The nearby instance of the requested class.</returns>
		/// <param name="callingComponent">The component that is looking for a class.</param>
        /// <param name="objectHoldingClass">A Game Object that might have the class instantiated on it.</param>
		/// <param name="searchDirections">Search directions : The order to search nearby objects for a match.</param>
        /// <typeparam name="T">The 1st type parameter.</typeparam>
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

        /// <summary>
		/// <para>An alternative to GetComponent, this provides options for searching a specific object for a requested component.</para>
        /// </summary>
        /// <returns>The nearby instance of class on object.</returns>
		/// <param name="objectHoldingClass">A Game Object that might have the class instantiated on it.</param>
		/// <param name="searchDirections">Search directions : The order to search nearby objects for a match.</param>
        /// <typeparam name="T">The 1st type parameter.</typeparam>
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
