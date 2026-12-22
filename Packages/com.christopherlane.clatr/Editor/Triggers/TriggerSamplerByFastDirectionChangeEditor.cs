// CLATR - CL Audio Tools for Unity
// Copyright (c) 2018-2026 Christopher Lane
// Licensed under the MIT License. See LICENSE at the repository root.

using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEditor;
using CLATR;

/// <summary>Custom Inspector for <see cref="TriggerSamplerByFastDirectionChange"/>.</summary>
[CustomEditor(typeof(TriggerSamplerByFastDirectionChange))]
[CanEditMultipleObjects]
public class TriggerSamplerByFastDirectionChangeEditor : Editor {

	SerializedProperty implementationNotesProp;
	SerializedProperty samplerProp;
    SerializedProperty trackerProp;
    SerializedProperty triggerThresholdProp;
    SerializedProperty cooldownTimeProp;
	SerializedProperty volumeModeProp;
    SerializedProperty fixedVolumeProp;
    SerializedProperty inputFilterProp;

    void OnEnable()
    {
		implementationNotesProp = serializedObject.FindProperty("implementationNotes");
		samplerProp = serializedObject.FindProperty("sampler");
        trackerProp = serializedObject.FindProperty("tracker");
        triggerThresholdProp = serializedObject.FindProperty("triggerThreshold");
		cooldownTimeProp = serializedObject.FindProperty("cooldownTime");
		volumeModeProp = serializedObject.FindProperty("volumeMode");
        fixedVolumeProp = serializedObject.FindProperty("fixedVolume");
        inputFilterProp = serializedObject.FindProperty("inputFilter");
    }

	/// <inheritdoc/>
	public override void OnInspectorGUI()
    {      
        serializedObject.Update();
        EditorGUILayout.Space();

        if (serializedObject.isEditingMultipleObjects)
        {
            CLATREditorTools.WarningText("Caution: Changing Multiple Objects");
        }

		EditorGUILayout.PropertyField(implementationNotesProp, new GUIContent("Implementation Notes:", "Optional area to leave comments about how this component is being used.\n\nThis can be especially helpful in modular systems where component usage is flexible."));
        EditorGUILayout.Space();

        EditorGUILayout.LabelField("I/O:");
        EditorGUI.indentLevel++;
		EditorGUILayout.PropertyField(trackerProp, new GUIContent("Velocity Tracker",
                                                                  "A reference to the velocity tracker to use as the modulation source.\n\n"
                                                                  + "If left blank, the script will try to find a Tracker, first in the calling object, then in the parent."));
        EditorGUILayout.PropertyField(samplerProp, new GUIContent("Sampler",
                                                                        "A reference to the Sampler, where modulations will be applied.\n\n" +
		                                                          "If left blank, the script will try to find a Sampler, first in the calling object, then in the parent."));
        EditorGUI.indentLevel--;
        EditorGUILayout.Space();

        EditorGUILayout.LabelField("Trigger Settings:");
        EditorGUI.indentLevel++;
        EditorGUILayout.PropertyField(triggerThresholdProp, new GUIContent("Trigger Threshold",
		                                                                  "The value of velocity change needed to trigger a new sample playing."));
		EditorGUILayout.PropertyField(cooldownTimeProp, new GUIContent("Cooldown Time (s)",
		                                                              "The amount of time after a triggering before another trigger can be executed."));
        
		EditorGUI.indentLevel--;

        EditorGUILayout.Space();
		EditorGUILayout.LabelField("Velocity Processing:");
		EditorGUI.indentLevel++;
		EditorGUILayout.PropertyField(volumeModeProp, new GUIContent("Volume Mode",
		                                                            "Whether triggered events occur with a fixed volume, or scaled based on the intensity of direction change."));
        EditorGUI.indentLevel++;
		switch (volumeModeProp.enumValueIndex)
        {
			case (int)TriggerSamplerByFastDirectionChange.VolumeMode.Fixed:
                EditorGUILayout.PropertyField(fixedVolumeProp, new GUIContent("Fixed Volume"));
                break;
			case (int)TriggerSamplerByFastDirectionChange.VolumeMode.VelocityScaled:
				EditorGUILayout.PropertyField(inputFilterProp, new GUIContent("Input Filter",
                                                                      "The range of velocity values that are monitored for remapping to output."), true);
                break;
            default:
                break;
        }
        EditorGUI.indentLevel--;
        EditorGUILayout.Space();
        serializedObject.ApplyModifiedProperties();       
    }
}
