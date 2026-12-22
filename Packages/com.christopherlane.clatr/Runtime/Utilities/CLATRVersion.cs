// CLATR - CL Audio Tools for Unity
// Copyright (c) 2018-2026 Christopher Lane
// Licensed under the MIT License. See LICENSE at the repository root.

using UnityEngine;

namespace CLATR
{
	/// <summary>
	/// Reports the CLATR release version. Attach to a GameObject to read the version
	/// in the inspector, or use <see cref="Version"/> from script.
	/// </summary>
	/// <remarks>
	/// package.json is the single source of truth for the version. These constants
	/// mirror it so the version is readable at runtime, where the Package Manager API
	/// is unavailable, and Tools/release.py updates both together. The inspector reads
	/// package.json directly and warns if the two ever disagree.
	/// </remarks>
	public class CLATRVersion : MonoBehaviour
	{
		/// <summary>Release version. Mirrors the "version" field of package.json.</summary>
		public const string Version = "2.0.0";

		/// <summary>Date this release was cut.</summary>
		public const string ReleaseDate = "Dec 22, 2026";
	}
}
