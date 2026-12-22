// CLATR - CL Audio Tools for Unity
// Copyright (c) 2018-2026 Christopher Lane
// Licensed under the MIT License. See LICENSE at the repository root.

using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEditor;
using CLATR;

/// <summary>Custom Inspector for <see cref="FloatToHPFilterMod"/>.</summary>
[CustomEditor(typeof(FloatToHPFilterMod))]
[CanEditMultipleObjects]
public class FloatToHPFilterModEditor : Editor 
{
	SerializedProperty implementationNotesProp;
	SerializedProperty floatInputProp;
    SerializedProperty filterProp;
    SerializedProperty outputMinProp;
    SerializedProperty outputMaxProp;
    SerializedProperty inputFilterProp;

    void OnEnable()
    {
		implementationNotesProp = serializedObject.FindProperty("implementationNotes");
        floatInputProp = serializedObject.FindProperty("floatInput");
        filterProp = serializedObject.FindProperty("filter");
        outputMinProp = serializedObject.FindProperty("outputMin");
        outputMaxProp = serializedObject.FindProperty("outputMax");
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
        EditorGUILayout.PropertyField(floatInputProp, new GUIContent("Float Input",
		                                                                "A reference to the float source to use as the modulation source."));
        EditorGUILayout.PropertyField(filterProp, new GUIContent("HP Filter",
		                                                        "The HighPass Audio Filter whose cutoff frequency will be controlled via incoming float."));
        EditorGUI.indentLevel--;
        EditorGUILayout.Space();

        EditorGUILayout.LabelField("Float Processing:");
        EditorGUI.indentLevel++;

        EditorGUILayout.PropertyField(inputFilterProp, new GUIContent("Input Filter",
		                                                             "The range of float values that are used for remapping to output."), true);
        
        EditorGUI.indentLevel--;

		EditorGUILayout.LabelField(new GUIContent("Output Target Mapping:","Values between the float input filter's min and max are scaled between Output Start and End"));

        EditorGUI.indentLevel++;

        float outputMin = 0.0f;
        float outputMax = 22000.0f;
        EditorGUILayout.Slider(outputMinProp, outputMin, outputMax, new GUIContent("Start",
		                                                                          "The output value when a minimum float value is received."));
        EditorGUILayout.Slider(outputMaxProp, outputMin, outputMax, new GUIContent("End",
		                                                                          "The output value when a maximum float value is reached."));
        EditorGUI.indentLevel--;
        EditorGUILayout.Space();
        serializedObject.ApplyModifiedProperties();
    }

}
