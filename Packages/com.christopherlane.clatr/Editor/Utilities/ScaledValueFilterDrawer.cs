// CLATR - CL Audio Tools for Unity
// Copyright (c) 2018-2026 Christopher Lane
// Licensed under the MIT License. See LICENSE at the repository root.

using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEditor;
using CLATR;

/// <summary>Draws <see cref="ScaledValueFilter"/> fields in the Inspector.</summary>
[CustomPropertyDrawer(typeof(ScaledValueFilter))]
public class ScaledValueFilterDrawer : PropertyDrawer
{
    /// <inheritdoc/>
    public override void OnGUI(Rect position, SerializedProperty property, GUIContent label)
    {
        EditorGUI.BeginProperty(position, label, property);

        SerializedProperty displayInputMinProp = property.FindPropertyRelative("displayInputMin");
        SerializedProperty displayInputMaxProp = property.FindPropertyRelative("displayInputMax");
		SerializedProperty displayOutputMinProp = property.FindPropertyRelative("displayOutputMin");
        SerializedProperty displayOutputMaxProp = property.FindPropertyRelative("displayOutputMax");
        SerializedProperty showCustomRangesProp = property.FindPropertyRelative("showCustomRanges");

        // Draw label
        position = EditorGUI.PrefixLabel(position, GUIUtility.GetControlID(FocusType.Passive), label);
        EditorGUI.indentLevel++;

        // Add mode and range slider
		EditorGUILayout.PropertyField(property.FindPropertyRelative("filterStyle"), new GUIContent("Style",       
                                                                                                   "Clamp: Limit input values to a fixed range. Out of range values will be set to the allowed min/max.\n\n" +
                                                                                                   "Cull: Limit input values to a fixed range. Out of range values will be discarded.\n\n" +
                                                                                                   "Open: Allows all values. If a curve value is set, values will still be curved based on the min/max settings.\n\n" +
                                                                                                   "Closed: Blocks all values.\n\n" +
                                                                                                   "Bypass: Allows all values, with no filtering or curve scaling applied."));

		switch (property.FindPropertyRelative("filterStyle").enumValueIndex)
		{
			case (int)ValueFilter.FilterStyle.Bypass:
				break;
			case (int)ValueFilter.FilterStyle.Closed:
				break;
			default:
				EditorGUILayout.PropertyField(property.FindPropertyRelative("curve"), new GUIContent("Output Curve"));
				EditorGUILayout.PropertyField(property.FindPropertyRelative("filterRepeatedValues"), new GUIContent("Ignore Repeats"));

				CLATREditorTools.MinMaxRangedSlider(new GUIContent("Input Filter Range"),
													property.FindPropertyRelative("inputMin"),
													property.FindPropertyRelative("inputMax"),
													displayInputMinProp.floatValue,
													displayInputMaxProp.floatValue);

				CLATREditorTools.MinMaxRangedSlider(new GUIContent("Scaled Output Range"),
													property.FindPropertyRelative("outputMin"),
													property.FindPropertyRelative("outputMax"),
													displayOutputMinProp.floatValue,
													displayOutputMaxProp.floatValue);

				showCustomRangesProp.boolValue = EditorGUILayout.Foldout(showCustomRangesProp.boolValue, new GUIContent("Edit Visible Ranges"));
				if (showCustomRangesProp.boolValue)
				{
					EditorGUI.indentLevel++;
					EditorGUILayout.PropertyField(displayInputMinProp, new GUIContent("Input Min:"));
					EditorGUILayout.PropertyField(displayInputMaxProp, new GUIContent("Input Max:"));
					EditorGUILayout.PropertyField(displayOutputMinProp, new GUIContent("Output Min:"));
					EditorGUILayout.PropertyField(displayOutputMaxProp, new GUIContent("Output Max:"));
					EditorGUI.indentLevel--;
				}
				break;
		}
        EditorGUI.indentLevel--;

        EditorGUI.EndProperty();
    }
}
