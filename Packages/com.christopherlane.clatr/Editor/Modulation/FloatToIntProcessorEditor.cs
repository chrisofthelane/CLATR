// CLATR - CL Audio Tools for Unity
// Copyright (c) 2018-2026 Christopher Lane
// Licensed under the MIT License. See LICENSE at the repository root.

using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEditor;
using CLATR;

/// <summary>Custom Inspector for <see cref="FloatToIntProcessor"/>.</summary>
[CustomEditor(typeof(FloatToIntProcessor))]
[CanEditMultipleObjects]
public class FloatToIntProcessorEditor : Editor 
{
	SerializedProperty implementationNotesProp;
	SerializedProperty inFloatProp;
	SerializedProperty outIntProp;   
	SerializedProperty valueScalerProp;

    void OnEnable()
    {
		implementationNotesProp = serializedObject.FindProperty("implementationNotes");
		inFloatProp = serializedObject.FindProperty("inFloat");
        outIntProp = serializedObject.FindProperty("outInt");
        valueScalerProp = serializedObject.FindProperty("valueScaler");
    }

	/// <inheritdoc/>
	public override void OnInspectorGUI()
    {
		int startingIndent = EditorGUI.indentLevel;
        serializedObject.Update();
        EditorGUILayout.Space();

        if (serializedObject.isEditingMultipleObjects)
        {
            CLATREditorTools.WarningText("Caution: Changing Multiple Objects");
        }

		EditorGUILayout.PropertyField(implementationNotesProp, new GUIContent("Implementation Notes:", "Optional area to leave comments about how this component is being used.\n\nThis can be especially helpful in modular systems where component usage is flexible."));
        EditorGUILayout.Space();

		CLATREditorTools.Header("I/O:");
        EditorGUI.indentLevel++;

		EditorGUILayout.PropertyField(inFloatProp, new GUIContent("Float Input",
																   "A reference to the incoming float source."));
		EditorGUILayout.PropertyField(outIntProp, new GUIContent("Int Output",
                                                                "A reference to the output int destination."));
		EditorGUI.indentLevel--;
        EditorGUILayout.Space();

		CLATREditorTools.Header("Float Processing:");
        EditorGUI.indentLevel++;

        EditorGUILayout.PropertyField(valueScalerProp, new GUIContent("Value Scaler",
		                                                             "Processes the float to a given int range."), true);
        
        EditorGUI.indentLevel--;
  
        EditorGUI.indentLevel--;
        EditorGUILayout.Space();
        serializedObject.ApplyModifiedProperties();
		EditorGUI.indentLevel = startingIndent;
    }

}
