// CLATR - CL Audio Tools for Unity
// Copyright (c) 2018-2026 Christopher Lane
// Licensed under the MIT License. See LICENSE at the repository root.

using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEditor;
using CLATR;

/// <summary>Custom Inspector for <see cref="FloatToVoicePoolMods"/>.</summary>
[CustomEditor(typeof(FloatToVoicePoolMods))]
[CanEditMultipleObjects]
public class FloatToVoicePoolModsEditor : Editor 
{
	SerializedProperty implementationNotesProp;   
	SerializedProperty floatInputProp;
	SerializedProperty voicePoolProp;
	SerializedProperty targetProp;      
	SerializedProperty inputFilterProp;

	void OnEnable()
	{
		implementationNotesProp = serializedObject.FindProperty("implementationNotes");
		floatInputProp = serializedObject.FindProperty("floatInput");
		voicePoolProp = serializedObject.FindProperty("voicePool");
        targetProp = serializedObject.FindProperty("target");
		inputFilterProp = serializedObject.FindProperty("inputFilter");
	}

	/// <inheritdoc/>
	public override void OnInspectorGUI()
    {

		FloatToVoicePoolMods myFloatToVoicePoolMods = (FloatToVoicePoolMods)target;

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
		EditorGUILayout.PropertyField(floatInputProp, new GUIContent("Float Input",
		                                                                "A reference to the float source to use as the modulation source.\n\n"));
		EditorGUILayout.PropertyField(voicePoolProp, new GUIContent("Sampler",
		                                                                "A reference to the Voice Pool, where modulations will be applied.\n\n" +
                                                                 "If left blank, the script will try to find a Voice Pool, first in the calling object, then in the parent."));
		EditorGUILayout.PropertyField(targetProp, new GUIContent("Modulation Target",
		                                                         "The Voice Pool parameter the modulation source will modulate."));
		EditorGUI.indentLevel--;
        EditorGUILayout.Space();

		EditorGUILayout.LabelField("Float Processing:");
        EditorGUI.indentLevel++;
		EditorGUILayout.PropertyField(inputFilterProp, new GUIContent("Input Filter",
		                                                              "The range of float values that are monitored for remapping to output."), true);
		EditorGUI.indentLevel--;

		EditorGUILayout.Space();
        serializedObject.ApplyModifiedProperties();
        
    }
   
}
