// CLATR - CL Audio Tools for Unity
// Copyright (c) 2018-2026 Christopher Lane
// Licensed under the MIT License. See LICENSE at the repository root.

using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine.SceneManagement;
using CLATR;

/// <summary>Custom Inspector for <see cref="LerpingFloatSmoother"/>.</summary>
[CustomEditor(typeof(LerpingFloatSmoother))]
[CanEditMultipleObjects]
public class LerpingFloatSmootherEditor : Editor
{
	SerializedProperty implementationNotesProp;
    SerializedProperty updateRateProp;
	SerializedProperty lerpModeProp;
	SerializedProperty lerpSpeedAsDampenFactorProp;
	SerializedProperty lerpSpeedInSecondsProp;
    SerializedProperty startingValueProp;
    SerializedProperty homeValueProp;
    SerializedProperty returnToHomeValueProp;
	SerializedProperty returnToHomeSpeedInSecondsProp;
    SerializedProperty inputFilterProp;
    SerializedProperty useUnscaledTimeProp;

    void OnEnable()
    {
		implementationNotesProp = serializedObject.FindProperty("implementationNotes");     
        updateRateProp = serializedObject.FindProperty("updateRate");
		lerpModeProp = serializedObject.FindProperty("lerpMode");
        lerpSpeedAsDampenFactorProp = serializedObject.FindProperty("lerpSpeedAsDampenFactor");
		lerpSpeedInSecondsProp = serializedObject.FindProperty("lerpSpeedInSeconds");
        startingValueProp = serializedObject.FindProperty("startingValue");
        homeValueProp = serializedObject.FindProperty("homeValue");
        returnToHomeValueProp = serializedObject.FindProperty("returnToHomeValue");
		returnToHomeSpeedInSecondsProp = serializedObject.FindProperty("returnToHomeSpeedInSeconds");
        inputFilterProp = serializedObject.FindProperty("inputFilter");
        useUnscaledTimeProp = serializedObject.FindProperty("useUnscaledTime");
    }

    /// <inheritdoc/>
    public override void OnInspectorGUI()
    {
		int startingIndent = EditorGUI.indentLevel;      
        LerpingFloatSmoother myTracker = (LerpingFloatSmoother)target;
        serializedObject.Update();
        EditorGUILayout.Space();

        if (serializedObject.isEditingMultipleObjects)
        {
            CLATREditorTools.WarningText("Caution: Changing Multiple Objects");
        }

		EditorGUILayout.PropertyField(implementationNotesProp, new GUIContent("Implementation Notes:", "Optional area to leave comments about how this component is being used.\n\nThis can be especially helpful in modular systems where component usage is flexible."));
        EditorGUILayout.Space();

		CLATREditorTools.Header("Settings:");
        EditorGUI.indentLevel++;

        EditorGUILayout.PropertyField(updateRateProp, new GUIContent("Update Rate",
                                                                          "How often to register data into the smoother."));

		EditorGUILayout.PropertyField(useUnscaledTimeProp, new GUIContent("Use Unscaled Time",
                                                                     "Keep smoothing while Time.timeScale is 0 (e.g. paused). Useful when the value drives audio."));

		EditorGUILayout.PropertyField(lerpModeProp, new GUIContent("Lerp Mode",
		                                                             "Whether to lerp via fixed time in seconds, or frame-dependent dampening.."));

		EditorGUI.indentLevel++;
		if (lerpModeProp.enumValueIndex == (int)LerpingFloatSmoother.LerpMode.ContinuousDampening)
		{
			EditorGUILayout.PropertyField(lerpSpeedAsDampenFactorProp, new GUIContent("Lerp Speed as Damper",
                                                                    "The lerping value to multiply against Time.deltatime for damping."));	
		}
       
		if (lerpModeProp.enumValueIndex == (int)LerpingFloatSmoother.LerpMode.TimeInSeconds)
        {
			EditorGUILayout.PropertyField(lerpSpeedInSecondsProp, new GUIContent("Lerp Speed (sec)",
                                                                    "The time in seconds to go from current value to the new target value."));
        }      
		EditorGUI.indentLevel--;

        EditorGUILayout.PropertyField(startingValueProp, new GUIContent("Starting Value",
                                                                            "The initial value at the start of Play"));
        EditorGUILayout.PropertyField(returnToHomeValueProp, new GUIContent("Return to Home Value",
                                                                            "Whether to return to a default resting value, or always use the last target received."));

		EditorGUI.indentLevel++;
		if (returnToHomeValueProp.boolValue == true)
        {
			EditorGUILayout.PropertyField(homeValueProp, new GUIContent("Home Value",
                                                                            "The default target value when no new input target is received."));

			if (lerpModeProp.enumValueIndex == (int)LerpingFloatSmoother.LerpMode.TimeInSeconds)
			{
				EditorGUILayout.PropertyField(returnToHomeSpeedInSecondsProp, new GUIContent("Return Home Speed (sec)",
																"The time in seconds to return home after reaching the target."));
			}
        }
		EditorGUI.indentLevel--;

        EditorGUILayout.Space();
        EditorGUI.indentLevel--;
        EditorGUILayout.PropertyField(inputFilterProp, new GUIContent("Input Filter",
                                                                      "The range of float values that are allowed for input."), true);


        serializedObject.ApplyModifiedProperties();
		EditorGUI.indentLevel = startingIndent;
    }
}
