// CLATR - CL Audio Tools for Unity
// Copyright (c) 2018-2026 Christopher Lane
// Licensed under the MIT License. See LICENSE at the repository root.

using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEditor;

/// <summary>Draws <see cref="CLATR.MusicPlaylistEntry"/> fields in the Inspector.</summary>
[CustomPropertyDrawer(typeof(CLATR.MusicPlaylistEntry))]
public class MusicPlaylistEntryDrawer : PropertyDrawer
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

        SerializedProperty entryNameProp = property.FindPropertyRelative("entryName");
        var selectorRect = new Rect(position.x, yOffset, position.width, EditorGUIUtility.singleLineHeight);
        AddLineToYPosition(position);
		EditorGUI.PropertyField(selectorRect, entryNameProp);
        
		SerializedProperty clipProp = property.FindPropertyRelative("clip");
        selectorRect = new Rect(position.x, yOffset, position.width, EditorGUIUtility.singleLineHeight);
        AddLineToYPosition(position);
        EditorGUI.PropertyField(selectorRect, clipProp);

		SerializedProperty loopingProp = property.FindPropertyRelative("looping");
        selectorRect = new Rect(position.x, yOffset, position.width, EditorGUIUtility.singleLineHeight);
        AddLineToYPosition(position);
        EditorGUI.PropertyField(selectorRect, loopingProp);

		SerializedProperty volumeProp = property.FindPropertyRelative("volume");
        selectorRect = new Rect(position.x, yOffset, position.width, EditorGUIUtility.singleLineHeight);
        AddLineToYPosition(position);
		float volumeInDB = EditorGUI.Slider(selectorRect, new GUIContent("Volume (dB)", "Volume offset for this entry."), CLATR.CLMath.LinearToDecibel(volumeProp.floatValue), -60f, 0f);
		volumeProp.floatValue = CLATR.CLMath.DecibelToLinear(volumeInDB);

		SerializedProperty scenarioTagProp = property.FindPropertyRelative("scenarioTag");
        selectorRect = new Rect(position.x, yOffset, position.width, EditorGUIUtility.singleLineHeight);
        AddLineToYPosition(position);
		EditorGUI.PropertyField(selectorRect, scenarioTagProp);
        
        // Set indent back to what it was
        EditorGUI.indentLevel--;

        EditorGUI.EndProperty();
    }

    /// <inheritdoc/>
    public override float GetPropertyHeight(SerializedProperty property, GUIContent label)
    {      
        return ((EditorGUIUtility.singleLineHeight + EditorGUIUtility.standardVerticalSpacing) * 6);
    }

    void AddLineToYPosition(Rect position)
    {
        lineNumber++;
        yOffset = position.y + ((EditorGUIUtility.singleLineHeight + EditorGUIUtility.standardVerticalSpacing) * lineNumber);
    }
}
