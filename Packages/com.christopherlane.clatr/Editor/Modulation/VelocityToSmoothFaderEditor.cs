// CLATR - CL Audio Tools for Unity
// Copyright (c) 2018-2026 Christopher Lane
// Licensed under the MIT License. See LICENSE at the repository root.

using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEditor;
using CLATR;

/// <summary>Custom Inspector for <see cref="VelocityToSmoothFader"/>.</summary>
[CustomEditor(typeof(VelocityToSmoothFader))]
[CanEditMultipleObjects]
public class VelocityToSmoothFaderEditor : Editor
{
	SerializedProperty implementationNotesProp;
	SerializedProperty trackerProp;
    SerializedProperty scalerProp;
	SerializedProperty inputFilterProp;

    void OnEnable()
    {
		implementationNotesProp = serializedObject.FindProperty("implementationNotes");
        trackerProp = serializedObject.FindProperty("tracker");
        scalerProp = serializedObject.FindProperty("fader");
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
        EditorGUILayout.PropertyField(trackerProp, new GUIContent("Velocity Tracker",
		                                                          "A reference to the velocity tracker to use as the modulation source.\n\n"
                                                                  + "If left blank, the script will try to find a Tracker, first in the calling object, then in the parent."));
        EditorGUILayout.PropertyField(scalerProp, new GUIContent("Fader"));
        EditorGUI.indentLevel--;
        EditorGUILayout.Space();

		EditorGUILayout.LabelField("Velocity Processing:");
        EditorGUI.indentLevel++;

		EditorGUILayout.PropertyField(inputFilterProp, new GUIContent("Input Filter",
		                                                              "The range of velocity values that are monitored for remapping to output."),true);
		EditorGUI.indentLevel--;

  
        EditorGUILayout.Space();
        serializedObject.ApplyModifiedProperties();       
    }
   
}
