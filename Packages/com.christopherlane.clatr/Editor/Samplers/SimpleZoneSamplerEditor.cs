// CLATR - CL Audio Tools for Unity
// Copyright (c) 2018-2026 Christopher Lane
// Licensed under the MIT License. See LICENSE at the repository root.

using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEditor;
using CLATR;

[CustomEditor(typeof(SimpleZoneSampler))]
[CanEditMultipleObjects]
public class SimpleZoneSamplerEditor : Editor 
{
	SerializedProperty implementationNotesProp;
	SerializedProperty zoneMapProp;
	SerializedProperty rangeControllerProp;
	SerializedProperty rangeReferenceProp;
	SerializedProperty volumeRangeProp;
    SerializedProperty pitchRangeProp;
	SerializedProperty volumeEnvelopeProp;
	SerializedProperty randomVolumeProp;
	SerializedProperty randomPitchProp;
	SerializedProperty reverseChanceProp;
	SerializedProperty minStartPositionProp;
	SerializedProperty maxStartPositionProp;
	SerializedProperty minStartDelayProp;
    SerializedProperty maxStartDelayProp;
    
	void OnEnable()
	{
		implementationNotesProp = serializedObject.FindProperty("implementationNotes");
		zoneMapProp = serializedObject.FindProperty("zoneMap");
		rangeControllerProp = serializedObject.FindProperty("rangeController");
		rangeReferenceProp = serializedObject.FindProperty("rangeReference");
		volumeRangeProp = serializedObject.FindProperty("volumeRange");
        pitchRangeProp = serializedObject.FindProperty("pitchRange");

		volumeEnvelopeProp = serializedObject.FindProperty("volumeEnvelope");
		randomVolumeProp = serializedObject.FindProperty("randomVolume");
		randomPitchProp = serializedObject.FindProperty("randomPitch");
		reverseChanceProp = serializedObject.FindProperty("reverseChance");
		minStartPositionProp = serializedObject.FindProperty("minStartPosition");
		maxStartPositionProp = serializedObject.FindProperty("maxStartPosition"); 
		minStartDelayProp = serializedObject.FindProperty("minStartDelay");
        maxStartDelayProp = serializedObject.FindProperty("maxStartDelay");
	}

	public override void OnInspectorGUI()
    {      
		SimpleZoneSampler mySampler = (SimpleZoneSampler)target;

		serializedObject.Update();
		EditorGUILayout.Space();

		if (serializedObject.isEditingMultipleObjects)
		{
			CLATREditorTools.WarningText("Caution: Changing Multiple Objects");
		}
     
		EditorGUILayout.PropertyField(implementationNotesProp, new GUIContent("Implementation Notes:", "Optional area to leave comments about how this component is being used.\n\nThis can be especially helpful in modular systems where component usage is flexible."));
        EditorGUILayout.Space();

		EditorGUILayout.PropertyField(zoneMapProp, new GUIContent("Zone Map", "The zone map to use for this sampler."));


		EditorGUILayout.PropertyField(rangeControllerProp);
		if (rangeControllerProp.enumValueIndex == (int)SimpleZoneSampler.ControlSource.IntReference)
        {
            EditorGUILayout.PropertyField(rangeReferenceProp);
        }       

		if (rangeControllerProp.enumValueIndex == (int)SimpleZoneSampler.ControlSource.FromVolume)
        {
            EditorGUILayout.PropertyField(volumeRangeProp);
        }

		if (rangeControllerProp.enumValueIndex == (int)SimpleZoneSampler.ControlSource.FromPitch)
        {
            EditorGUILayout.PropertyField(pitchRangeProp);
        }


		EditorGUILayout.LabelField(new GUIContent("Per-Play Randomizations:", "These are re-rolled on every Play call"));
        EditorGUI.indentLevel++;

		CLATREditorTools.PercentageSlider(new GUIContent("Volume (%)",
                                            "Random amount of volume scaling that will be applied on each Play."),
		                                  randomVolumeProp);
		
		CLATREditorTools.PercentageSlider(new GUIContent("Pitch (%)",
		                                                "Random amount of pitch scaling that will be applied on each Play."),
		                                                randomPitchProp);
		CLATREditorTools.PercentageSlider(new GUIContent("Reverse (%)",
		                                                "The percentage chance that playback will be run backwards."),
		                                                reverseChanceProp);

		CLATREditorTools.MinMaxPercentageSlider(new GUIContent("Start Position",
		                                                       "The range of times in the audio file that playback can randomly start from. \n\n"
		                                                       + "0% is the start of the file, 100% is the end of the file."),
		                                        minStartPositionProp, maxStartPositionProp);
		EditorGUILayout.LabelField(new GUIContent("Start Delay (sec):", "Amount of time to delay playing the sound. \n\n" +
                              "This is useful for staggering multiple sounds that trigger at once, or providing timing variation."));
        EditorGUI.indentLevel++;

        EditorGUILayout.PropertyField(minStartDelayProp, new GUIContent("Min:", "The shortest possible time to wait before playing the sound."));
        EditorGUILayout.PropertyField(maxStartDelayProp, new GUIContent("Max:", "The longest possible time to wait before playing the sound."));
        EditorGUI.indentLevel--;
                                                      
		EditorGUI.indentLevel--;
        EditorGUILayout.LabelField("Volume Envelope (optional):");
        EditorGUI.indentLevel++;
        EditorGUILayout.PropertyField(volumeEnvelopeProp, new GUIContent("Audio Envelope", "(Optional) Assign a volume envelope that will trigger at the same time as the sampler."));
        EditorGUILayout.Space();      

		serializedObject.ApplyModifiedProperties();
    }
}
