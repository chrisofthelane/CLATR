// CLATR - CL Audio Tools for Unity
// Copyright (c) 2018-2026 Christopher Lane
// Licensed under the MIT License. See LICENSE at the repository root.

using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEditor;
using CLATR;

/// <summary>Draws <see cref="ValueFilter"/> fields in the Inspector.</summary>
[CustomPropertyDrawer(typeof(ValueFilter))]
public class ValueFilterDrawer : PropertyDrawer 
{   
	
	/// <inheritdoc/>
	public override void OnGUI(Rect position, SerializedProperty property, GUIContent label)
	{
		EditorGUI.BeginProperty(position, label, property);
		int startingIndent = EditorGUI.indentLevel;

        // Draw label
		position = EditorGUI.PrefixLabel(position, GUIUtility.GetControlID(FocusType.Passive), label);
		EditorGUI.indentLevel++;

		// Add mode and range slider
		EditorGUILayout.PropertyField(property.FindPropertyRelative("filterStyle"), new GUIContent("Style", 
		                                                                                           "Clamp: Limit input values to a fixed range. Out of range values will be set to the allowed min/max.\n\n"+
		                                                                                           "Cull: Limit input values to a fixed range. Out of range values will be discarded.\n\n"+
		                                                                                           "Open: Allows all values. If a curve value is set, values will still be curved based on the min/max settings.\n\n"+
		                                                                                           "Closed: Blocks all values.\n\n"+
		                                                                                           "Bypass: Allows all values, with no filtering or curve scaling applied."));
		//if (property.FindPropertyRelative("filterStyle").enumValueIndex != (int)ValueFilter.FilterStyle.Bypass)
		switch (property.FindPropertyRelative("filterStyle").enumValueIndex)
		{
			case (int)ValueFilter.FilterStyle.Bypass:
				break;
			case (int)ValueFilter.FilterStyle.Closed:
				break;
			default:
				DrawIgnoreRepeatSettings(property);
				DrawCurveSettings(property);
				DrawFilterInputRanges(property);
				break;
		}
        
		EditorGUI.indentLevel = startingIndent;
        EditorGUI.EndProperty(); 
    }

	void DrawCurveSettings(SerializedProperty property)
	{
		EditorGUILayout.PropertyField(property.FindPropertyRelative("curve"), new GUIContent("Output Curve"));	
	}

	void DrawIgnoreRepeatSettings(SerializedProperty property)
	{
		EditorGUILayout.PropertyField(property.FindPropertyRelative("filterRepeatedValues"), new GUIContent("Ignore Repeats"));
	}

	void DrawFilterInputRanges(SerializedProperty property)
	{
		SerializedProperty displayMinProp = property.FindPropertyRelative("displayMin");
        SerializedProperty displayMaxProp = property.FindPropertyRelative("displayMax");
        SerializedProperty showCustomRangesProp = property.FindPropertyRelative("showCustomRanges");

		CLATREditorTools.MinMaxRangedSlider(new GUIContent("Filter Range"),
                                                property.FindPropertyRelative("inputMin"),
                                                property.FindPropertyRelative("inputMax"),
                                                displayMinProp.floatValue,
                                                displayMaxProp.floatValue);

		EditorGUI.indentLevel++;
        showCustomRangesProp.boolValue = EditorGUILayout.Foldout(showCustomRangesProp.boolValue, new GUIContent("Edit Visible Range"));
        
        if (showCustomRangesProp.boolValue)
        {
            EditorGUI.indentLevel++;
            EditorGUILayout.PropertyField(displayMinProp, new GUIContent("Min:"));
            EditorGUILayout.PropertyField(displayMaxProp, new GUIContent("Max:"));
            EditorGUI.indentLevel--;
        }
		EditorGUI.indentLevel--;
	}
}
