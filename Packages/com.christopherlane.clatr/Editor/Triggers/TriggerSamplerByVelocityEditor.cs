// CLATR - CL Audio Tools for Unity
// Copyright (c) 2018-2026 Christopher Lane
// Licensed under the MIT License. See LICENSE at the repository root.

using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEditor;
using CLATR;

/// <summary>Custom Inspector for <see cref="TriggerSamplerByVelocity"/>.</summary>
[CustomEditor(typeof(TriggerSamplerByVelocity))]
[CanEditMultipleObjects]
public class TriggerSamplerByVelocityEditor : Editor 
{
	SerializedProperty implementationNotesProp;
	SerializedProperty samplerProp;
    SerializedProperty trackerProp;
    SerializedProperty oneshotProp;
    SerializedProperty trackingModeProp;
    SerializedProperty startThresholdProp;
    SerializedProperty minPlaytimeProp;
    SerializedProperty resetThresholdProp;
    SerializedProperty volumeModeProp;
    SerializedProperty fixedVolumeProp;
    SerializedProperty inputFilterProp;
       
	void OnEnable()
	{
		implementationNotesProp = serializedObject.FindProperty("implementationNotes");
		samplerProp = serializedObject.FindProperty("sampler");
		trackerProp = serializedObject.FindProperty("tracker");
		oneshotProp = serializedObject.FindProperty("oneshot");
		trackingModeProp = serializedObject.FindProperty("trackingMode");
		startThresholdProp = serializedObject.FindProperty("startThreshold");
		minPlaytimeProp = serializedObject.FindProperty("minPlaytime");
		resetThresholdProp = serializedObject.FindProperty("resetThreshold");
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
		EditorGUILayout.PropertyField(oneshotProp, new GUIContent("Play as Oneshot"));
        if (oneshotProp.boolValue == false)
        {
            EditorGUILayout.PropertyField(minPlaytimeProp, new GUIContent("Minimum Playtime (s)")); 
        }   
		EditorGUILayout.PropertyField(trackingModeProp, new GUIContent("Tracking Mode"));
		EditorGUILayout.PropertyField(startThresholdProp, new GUIContent("Start Threshold"));
		EditorGUILayout.PropertyField(resetThresholdProp, new GUIContent("Reset Threshold"));
   
		EditorGUI.indentLevel--;

		EditorGUILayout.Space();
        EditorGUILayout.LabelField("Volume Processing:");
        EditorGUI.indentLevel++;
		EditorGUILayout.PropertyField(volumeModeProp, new GUIContent("Volume Mode",
                                                                    "Whether triggered events occur with a fixed volume, or scaled based on the intensity of direction change."));
		EditorGUI.indentLevel++;
		switch (volumeModeProp.enumValueIndex)
        {
			case (int)TriggerSamplerByVelocity.VolumeMode.Fixed:
				EditorGUILayout.PropertyField(fixedVolumeProp, new GUIContent("Fixed Volume"));
                break;
			case (int)TriggerSamplerByVelocity.VolumeMode.VelocityScaled:
				EditorGUILayout.PropertyField(inputFilterProp, new GUIContent("Input Filter",
                                                                      "The range of velocity values that are monitored for remapping to output."), true);
				EditorGUILayout.Space();

                break;
            default:
                break;
        }
        
        EditorGUI.indentLevel--;
        EditorGUI.indentLevel--;
        EditorGUILayout.Space();
        serializedObject.ApplyModifiedProperties();
    }
}
