// CLATR - CL Audio Tools for Unity
// Copyright (c) 2018-2026 Christopher Lane
// Licensed under the MIT License. See LICENSE at the repository root.

using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEditor;
using CLATR;

/// <summary>Custom Inspector for <see cref="SmoothVolumeFader"/>.</summary>
[CustomEditor(typeof(SmoothVolumeFader))]
[CanEditMultipleObjects]
public class SmootherVolumeFaderEditor : Editor
{
	SerializedProperty implementationNotesProp;
	SerializedProperty startingValueProp;
    SerializedProperty smoothingTimeProp;
	SerializedProperty controlModeProp;
	SerializedProperty directVolumeProp;
	SerializedProperty floatVariableProp;
       
    void OnEnable()
	{
		implementationNotesProp = serializedObject.FindProperty("implementationNotes");
		startingValueProp = serializedObject.FindProperty("startingValue");
		smoothingTimeProp = serializedObject.FindProperty("smoothingTime");
		controlModeProp = serializedObject.FindProperty("controlMode");
		directVolumeProp = serializedObject.FindProperty("directVolume");
		floatVariableProp = serializedObject.FindProperty("floatVariable");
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

		EditorGUILayout.PropertyField(startingValueProp, new GUIContent("Starting Value",
                                                                        "The default starting value for the fader.\n\n"
		                                                                +"This is most needed when using modulators for controlling the volume, because the scene might not load with modulators immediately sending values.\n\n" +
		                                                                "This will usually be 0.0 or 1.0f"));

		EditorGUILayout.PropertyField(smoothingTimeProp, new GUIContent("Smoothing Time (s)",
		                                                                "Time in seconds to ramp to new target values."));
		EditorGUILayout.PropertyField(controlModeProp, new GUIContent("Control Mode",
                                                                        "Whether the fader is controlled directly or by Modulators"));
		if (controlModeProp.enumValueIndex == (int)SmoothVolumeFader.ControlMode.Direct)
		{
			EditorGUILayout.PropertyField(directVolumeProp, new GUIContent("Direct Volume",
                                                                        "Volume to move to."));	
		}  

		if (controlModeProp.enumValueIndex == (int)SmoothVolumeFader.ControlMode.FloatVariable)
        {
            EditorGUILayout.PropertyField(floatVariableProp, new GUIContent("Float Variable",
                                                                        "IFloatVariable to use as value to move to.")); 
        }  


		EditorGUILayout.Space();
        serializedObject.ApplyModifiedProperties();
    }

}
