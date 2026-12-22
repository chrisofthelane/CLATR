// CLATR - CL Audio Tools for Unity
// Copyright (c) 2018-2026 Christopher Lane
// Licensed under the MIT License. See LICENSE at the repository root.

using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEditor;


/// <summary>Custom Inspector for <see cref="CLATR.VolumeControlVariable"/>.</summary>
[CustomEditor(typeof(CLATR.VolumeControlVariable))]
public class VolumeControlVariableEditor : Editor
{
    SerializedProperty decibelVolumeProp;
	SerializedProperty notesProp;

    void OnEnable()
    {
		decibelVolumeProp = serializedObject.FindProperty("decibelVolume");
		notesProp = serializedObject.FindProperty("notes");
    }

    /// <inheritdoc/>
    public override void OnInspectorGUI()
    {
        serializedObject.Update();
        EditorGUILayout.Space();

		CLATR.VolumeControlVariable myFloat = (CLATR.VolumeControlVariable)target;

		EditorGUI.BeginChangeCheck();

		EditorGUILayout.PropertyField(decibelVolumeProp, new GUIContent("Volume (dB)", "The volume for this volume group."));      

		if (EditorGUI.EndChangeCheck())
		{
			myFloat.Decibels = decibelVolumeProp.floatValue;
		}

		EditorGUILayout.PropertyField(notesProp);

        serializedObject.ApplyModifiedProperties();
    }
}


