// CLATR - CL Audio Tools for Unity
// Copyright (c) 2018-2026 Christopher Lane
// Licensed under the MIT License. See LICENSE at the repository root.

using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEditor;
using CLATR;

/// <summary>Custom Inspector for <see cref="TriggerEnvelopeSamplerModsByFloat"/>.</summary>
[CustomEditor(typeof(TriggerEnvelopeSamplerModsByFloat))]
[CanEditMultipleObjects]
public class TriggerEnvelopeSamplerModsByFloatEditor : Editor 
{
	SerializedProperty implementationNotesProp;
	SerializedProperty envelopeToSamplerModsProp;
	SerializedProperty oneshotProp;
	SerializedProperty floatTriggerProp;
    SerializedProperty startThresholdProp;
    SerializedProperty minPlaytimeProp;
    SerializedProperty resetThresholdProp;
    SerializedProperty inputFilterProp;

	void OnEnable()
	{
		implementationNotesProp = serializedObject.FindProperty("implementationNotes");
		envelopeToSamplerModsProp = serializedObject.FindProperty("envelopeToSamplerMods");
		floatTriggerProp = serializedObject.FindProperty("floatTrigger");
		oneshotProp = serializedObject.FindProperty("oneshot");
		startThresholdProp = serializedObject.FindProperty("startThreshold");
		minPlaytimeProp = serializedObject.FindProperty("minPlaytime");
		resetThresholdProp = serializedObject.FindProperty("resetThreshold");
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
		EditorGUILayout.PropertyField(floatTriggerProp, new GUIContent("Float Trigger",
		                                                               "A reference to the float source to use as the trigger source."));
        EditorGUILayout.PropertyField(envelopeToSamplerModsProp, new GUIContent("Envelope Sampler Modulator",
                                                                        "A reference to the Envelope Sampler Modulator, where modulations will be applied.\n\n"));
		EditorGUILayout.PropertyField(inputFilterProp, new GUIContent("Input Filter"), true);

		EditorGUI.indentLevel--;
        EditorGUILayout.Space();

		EditorGUILayout.LabelField("Trigger Settings:");      
        EditorGUI.indentLevel++;
		EditorGUILayout.PropertyField(oneshotProp, new GUIContent("Trigger as Oneshot"));
        if (oneshotProp.boolValue == false)
        {
            EditorGUILayout.PropertyField(minPlaytimeProp, new GUIContent("Minimum Playtime (s)"));
        }   

		EditorGUILayout.PropertyField(startThresholdProp, new GUIContent("Start Threshold"));
		EditorGUILayout.PropertyField(resetThresholdProp, new GUIContent("Reset Threshold"));
   
		EditorGUI.indentLevel--;

		EditorGUILayout.Space();
        serializedObject.ApplyModifiedProperties();
    }
}
