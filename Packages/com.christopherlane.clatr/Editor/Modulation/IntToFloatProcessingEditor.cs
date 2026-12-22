// CLATR - CL Audio Tools for Unity
// Copyright (c) 2018-2026 Christopher Lane
// Licensed under the MIT License. See LICENSE at the repository root.

using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEditor;
using CLATR;

/// <summary>Custom Inspector for <see cref="IntToFloatProcessing"/>.</summary>
[CustomEditor(typeof(IntToFloatProcessing))]
[CanEditMultipleObjects]
public class IntToFloatProcessingEditor : Editor 
{
	SerializedProperty implementationNotesProp;
	SerializedProperty inIntProp;
	SerializedProperty outFloatProp;
	SerializedProperty valueScalerProp;

    void OnEnable()
    {
		implementationNotesProp = serializedObject.FindProperty("implementationNotes");
        inIntProp = serializedObject.FindProperty("inInt");
        outFloatProp = serializedObject.FindProperty("outFloat");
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
        EditorGUILayout.PropertyField(inIntProp, new GUIContent("Int Input",
		                                                                "A reference to the incoming int source."));
		EditorGUILayout.PropertyField(outFloatProp, new GUIContent("Float Output",
																   "A reference to the output float destination."));
        EditorGUI.indentLevel--;
        EditorGUILayout.Space();

		CLATREditorTools.Header("Int Processing:");
        EditorGUI.indentLevel++;

        EditorGUILayout.PropertyField(valueScalerProp, new GUIContent("Value Scaler",
		                                                             "Processes the int to a given float range."), true);
        
        EditorGUI.indentLevel--;
  
        EditorGUI.indentLevel--;
        EditorGUILayout.Space();
        serializedObject.ApplyModifiedProperties();
		EditorGUI.indentLevel = startingIndent;
    }

}
