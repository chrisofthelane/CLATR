// CLATR - CL Audio Tools for Unity
// Copyright (c) 2018-2026 Christopher Lane
// Licensed under the MIT License. See LICENSE at the repository root.

using UnityEditor;
using UnityEngine;
using CLATR;

/// <summary>Custom Inspector for <see cref="CLATRVersion"/>.</summary>
[CustomEditor(typeof(CLATRVersion))]
public class CLATRVersionEditor : Editor
{
	/// <inheritdoc/>
	public override void OnInspectorGUI()
	{
		EditorGUILayout.LabelField("Version", CLATRVersion.Version);
		EditorGUILayout.LabelField("Release Date", CLATRVersion.ReleaseDate);

		string manifestVersion = GetManifestVersion();

		if (string.IsNullOrEmpty(manifestVersion))
		{
			EditorGUILayout.HelpBox(
				"CLATR is not running as a package, so package.json could not be read " +
				"and the version above cannot be verified.",
				MessageType.None);
			return;
		}

		if (manifestVersion != CLATRVersion.Version)
		{
			EditorGUILayout.HelpBox(
				string.Format(
					"Version mismatch. package.json reports {0}, but CLATRVersion.Version " +
					"is {1}. package.json is authoritative — run Tools/release.py to bring " +
					"them back in sync.",
					manifestVersion, CLATRVersion.Version),
				MessageType.Warning);
		}
	}

	// Returns the version recorded in package.json, or null when the type is not
	// part of an installed package.
	private static string GetManifestVersion()
	{
		UnityEditor.PackageManager.PackageInfo info =
			UnityEditor.PackageManager.PackageInfo.FindForAssembly(typeof(CLATRVersion).Assembly);

		return info == null ? null : info.version;
	}
}
