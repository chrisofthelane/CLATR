// CLATR - CL Audio Tools for Unity
// Copyright (c) 2018-2026 Christopher Lane
// Licensed under the MIT License. See LICENSE at the repository root.

using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEditor;
using CLATR;


/// <summary>Custom Inspector for <see cref="FloatToSmoothFader"/>.</summary>
[CustomEditor(typeof(FloatToSmoothFader))]
[CanEditMultipleObjects]
public class FloatToSmoothFaderEditor : Editor
{
	SerializedProperty implementationNotesProp;   
	SerializedProperty floatInputProp;
	SerializedProperty faderProp;
    SerializedProperty outputMinProp;
    SerializedProperty outputMaxProp;
	SerializedProperty inputFilterProp;

    void OnEnable()
    {
		implementationNotesProp = serializedObject.FindProperty("implementationNotes");
        floatInputProp = serializedObject.FindProperty("floatInput");
        faderProp = serializedObject.FindProperty("fader");
        outputMinProp = serializedObject.FindProperty("outputMin");
        outputMaxProp = serializedObject.FindProperty("outputMax");
		inputFilterProp = serializedObject.FindProperty("inputFilter");      
    }

    /// <inheritdoc/>
    public override void OnInspectorGUI()
	{
		FloatToSmoothFader myVelocityToSmoothScaler = (FloatToSmoothFader)target;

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
        EditorGUILayout.PropertyField(faderProp, new GUIContent("Scaler"));
        EditorGUI.indentLevel--;
        EditorGUILayout.Space();

		EditorGUILayout.LabelField("Float Processing:");
        EditorGUI.indentLevel++;

		EditorGUILayout.PropertyField(inputFilterProp, new GUIContent("Input Filter",
		                                                              "The range of float values that are monitored for remapping to output."),true);
		EditorGUI.indentLevel--;

		EditorGUILayout.LabelField(new GUIContent("Output Target Mapping:", "Values between float min and max are scaled between Output Start and End"));
        EditorGUI.indentLevel++;
        
		float outputMin = 0.0f;
        float outputMax = 4.0f;            
		EditorGUILayout.Slider(outputMinProp, outputMin, outputMax, new GUIContent("Start",
                                                                                  "The output value when a minimum float value is received."));
        EditorGUILayout.Slider(outputMaxProp, outputMin, outputMax, new GUIContent("End",
                                                                                  "The output value when a maximum float value is reached."));
        EditorGUI.indentLevel--;
        EditorGUILayout.Space();
        serializedObject.ApplyModifiedProperties();       
    }

    bool ValueOutOfRange(SerializedProperty property, float min, float max)
    {
        return (property.floatValue < min || property.floatValue > max);
    }
}
