// CLATR - CL Audio Tools for Unity
// Copyright (c) 2018-2026 Christopher Lane
// Licensed under the MIT License. See LICENSE at the repository root.

using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEditor;


/// <summary>Draws <see cref="CLATR.FloatReference"/> fields in the Inspector.</summary>
[CustomPropertyDrawer(typeof(CLATR.FloatReference))]
public class FloatReferenceDrawer : PropertyDrawer
{
	int lineNumber;
	float yOffset;

    /// <inheritdoc/>
    public override void OnGUI(Rect position, SerializedProperty property, GUIContent label)
    {
		lineNumber = 0;
		yOffset = 0.0f;

        EditorGUI.BeginProperty(position, label, property);

		// Draw label
        EditorGUI.PrefixLabel(position, GUIUtility.GetControlID(FocusType.Passive), label);
		AddLineToYPosition(position);
        
		EditorGUI.indentLevel++;

		SerializedProperty floatSourceSelectionProp = property.FindPropertyRelative("floatReferenceSelection");
		var selectorRect = new Rect(position.x, yOffset, position.width, EditorGUIUtility.singleLineHeight);
		AddLineToYPosition(position);
        
		EditorGUI.PropertyField(selectorRect, floatSourceSelectionProp);

		var selectionRect = new Rect(position.x, yOffset, position.width, EditorGUIUtility.singleLineHeight);
		switch(floatSourceSelectionProp.enumValueIndex)
		{
			case (int)CLATR.FloatReferenceSelection.FloatProcessor:
				EditorGUI.PropertyField(selectionRect, property.FindPropertyRelative("floatProcessor"));
				break;
			case (int)CLATR.FloatReferenceSelection.FloatVariableAsset:
				EditorGUI.PropertyField(selectionRect, property.FindPropertyRelative("floatVariable"));
                break;
			case (int)CLATR.FloatReferenceSelection.LocalFloat:
				EditorGUI.PropertyField(selectionRect, property.FindPropertyRelative("localFloat"));
                break;
		}
        
		// Set indent back to what it was
		EditorGUI.indentLevel--;

        EditorGUI.EndProperty(); 
    }

	/// <inheritdoc/>
	public override float GetPropertyHeight(SerializedProperty property, GUIContent label)
	{

		return ((EditorGUIUtility.singleLineHeight + EditorGUIUtility.standardVerticalSpacing) * 3);
	}

    void AddLineToYPosition(Rect position)
	{
		lineNumber++;
		yOffset = position.y + ((EditorGUIUtility.singleLineHeight + EditorGUIUtility.standardVerticalSpacing) * lineNumber);
	}

}
