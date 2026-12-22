// CLATR - CL Audio Tools for Unity
// Copyright (c) 2018-2026 Christopher Lane
// Licensed under the MIT License. See LICENSE at the repository root.

using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEditor;


/// <summary>Custom Inspector for <see cref="CLATR.RangedFloatVariable"/>.</summary>
[CustomEditor(typeof(CLATR.RangedFloatVariable))]
public class RangedFloatVariableEditor : Editor
{
    SerializedProperty clampedValueProp;
    SerializedProperty minProp;
    SerializedProperty maxProp;

    void OnEnable()
    {
        clampedValueProp = serializedObject.FindProperty("clampedValue");
        minProp = serializedObject.FindProperty("min");
        maxProp = serializedObject.FindProperty("max");
    }

    /// <inheritdoc/>
    public override void OnInspectorGUI()
    {
        serializedObject.Update();
        EditorGUILayout.Space();

		EditorGUILayout.Slider(clampedValueProp, minProp.floatValue, maxProp.floatValue,
			new GUIContent("Current Value", "The current clamped float value between min and max"));

		EditorGUI.indentLevel++;

		EditorGUILayout.PropertyField(minProp);
		EditorGUILayout.PropertyField(maxProp);

		EditorGUI.indentLevel--;      
        serializedObject.ApplyModifiedProperties();
    }   
}


