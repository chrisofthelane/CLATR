// CLATR - CL Audio Tools for Unity
// Copyright (c) 2018-2026 Christopher Lane
// Licensed under the MIT License. See LICENSE at the repository root.

using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEditor;

/// <summary>Custom Inspector for <see cref="CLATR.SharedVolumeControl"/>.</summary>
[CustomEditor(typeof(CLATR.SharedVolumeControl))]
[CanEditMultipleObjects]
public class SharedVolumeControlEditor : Editor
{
    SerializedProperty implementationNotesProp;
    SerializedProperty volumeSourcesProp;
    SerializedProperty localDecibelVolumeProp;
	SerializedProperty samplerProp;
	SerializedProperty volumeControlMethodProp;   
       
    void OnEnable()
    {
        implementationNotesProp = serializedObject.FindProperty("implementationNotes");
		volumeSourcesProp = serializedObject.FindProperty("volumeSources");
		localDecibelVolumeProp = serializedObject.FindProperty("localDecibelVolume");
		samplerProp = serializedObject.FindProperty("sampler");
		volumeControlMethodProp = serializedObject.FindProperty("volumeControlMethod");
    }

    /// <inheritdoc/>
    public override void OnInspectorGUI()
    {
        serializedObject.Update();
        EditorGUILayout.Space();

        if (serializedObject.isEditingMultipleObjects)
        {
			CLATR.CLATREditorTools.WarningText("Caution: Changing Multiple Objects");
        }

        EditorGUILayout.PropertyField(implementationNotesProp, new GUIContent("Implementation Notes:", "Optional area to leave comments about how this component is being used.\n\nThis can be especially helpful in modular systems where component usage is flexible."));
        EditorGUILayout.Space();

		EditorGUILayout.PropertyField(localDecibelVolumeProp, new GUIContent("Local Volume (dB)", "A Volume offset specific to this instance. Is combined with the outside shared volume sources."));

		EditorGUILayout.PropertyField(volumeControlMethodProp, new GUIContent("Volume Control Method", "Sampler: Registers as a volume modulation for a CLATR Sampler.\n\n" +
                                                                      "Audio Effect: Process audio samples directly in this component using OnAudioFilterRead"));
        if (volumeControlMethodProp.enumValueIndex == (int)CLATR.SharedVolumeControl.VolumeControlMethod.Sampler)
        {
            EditorGUI.indentLevel++;
            EditorGUILayout.PropertyField(samplerProp, new GUIContent("Sampler", "The sampler to register the volume modulation with."));
            EditorGUI.indentLevel--;
        }

		CLATR.CLATREditorTools.ShowArrayWithRemovableItems(volumeSourcesProp, "Source", alwaysShow: true, showItemLabels: false);
        
        EditorGUILayout.Space();
        serializedObject.ApplyModifiedProperties();
    }

}
