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

/// <summary>Custom Inspector for <see cref="FloatTracker"/>.</summary>
[CustomEditor(typeof(FloatTracker))]
[CanEditMultipleObjects]
public class FloatTrackerEditor : Editor
{
	SerializedProperty implementationNotesProp;
	SerializedProperty updateRateProp;
	SerializedProperty trackingModeProp;
	SerializedProperty numValuesToSmoothProp;
	SerializedProperty startTrackingThresholdProp;
	SerializedProperty stopTrackingThresholdProp;
	SerializedProperty highestValueProp;
	SerializedProperty currentValueProp;
	SerializedProperty statsVisibleProp;

	void OnEnable()
	{
		implementationNotesProp = serializedObject.FindProperty("implementationNotes");      
		updateRateProp = serializedObject.FindProperty("updateRate");
		trackingModeProp = serializedObject.FindProperty("trackingMode");
		numValuesToSmoothProp = serializedObject.FindProperty("numValuesToSmooth");
		startTrackingThresholdProp = serializedObject.FindProperty("startTrackingThreshold");
		stopTrackingThresholdProp = serializedObject.FindProperty("stopTrackingThreshold");
		highestValueProp = serializedObject.FindProperty("highestValue");
		currentValueProp = serializedObject.FindProperty("currentValue");
		statsVisibleProp = serializedObject.FindProperty("statsVisible");
	}

	/// <inheritdoc/>
	public override void OnInspectorGUI()
    {
		FloatTracker myTracker = (FloatTracker)target;      
		serializedObject.Update();
        EditorGUILayout.Space();

        if (serializedObject.isEditingMultipleObjects)
        {
            CLATREditorTools.WarningText("Caution: Changing Multiple Objects");
        }
       
		EditorGUILayout.PropertyField(implementationNotesProp, new GUIContent("Implementation Notes:", "Optional area to leave comments about how this component is being used.\n\nThis can be especially helpful in modular systems where component usage is flexible."));
		EditorGUILayout.Space();

        EditorGUILayout.LabelField("Tracking Settings:");
        EditorGUI.indentLevel++;

		EditorGUILayout.PropertyField(updateRateProp, new GUIContent("Update Rate",
		                                                                  "How often to register data into the Tracker smoothing."));
		EditorGUILayout.PropertyField(trackingModeProp, new GUIContent("Tracking Mode",
                                                                          "Whether to report the average or most recently input value."));
		EditorGUILayout.PropertyField(numValuesToSmoothProp, new GUIContent("Value Smoothing",
		                                                                    "How many values to average. Higher numbers will mean a slower / smoother output."));
        
		EditorGUILayout.LabelField("Value Thresholds:");
        EditorGUI.indentLevel++;

		EditorGUILayout.PropertyField(startTrackingThresholdProp, new GUIContent("Start Tracking Above:",
		                                                                         "The value at which the tracker is considered active, and tracking data should start being collected.\n\n"
                                                                                 +"Useful for limiting tracking only to high values, or just reducing low-level jitter"));

		EditorGUILayout.PropertyField(stopTrackingThresholdProp, new GUIContent("Stop Tracking Below:",
		                                                                        "If an actively tracked value falls below this threshold, tracking will end.\n\n"
		                                                                        + "In general, this setting should always be the same or lower than the start threshold."));
		      
		EditorGUILayout.Space();
		EditorGUI.indentLevel--;
		EditorGUI.indentLevel--;
		statsVisibleProp.boolValue = EditorGUILayout.Foldout(statsVisibleProp.boolValue, "Stats:", true);
		if (statsVisibleProp.boolValue && myTracker.isActiveAndEnabled)
		{
			EditorGUI.indentLevel++;         
			CLATREditorTools.ProgressBar(highestValueProp.floatValue, "Highest Value: " + highestValueProp.floatValue.ToString("F3"), 30.0f);
			CLATREditorTools.ProgressBar(currentValueProp.floatValue, "Current Value: " + currentValueProp.floatValue.ToString("F3") ,30.0f);

			if (EditorApplication.isPlaying )
			{
				CLATREditorTools.ProgressBar(myTracker.GetAverage(), "Current Average: " + myTracker.GetAverage().ToString("F3"), 30.0f);
				CLATREditorTools.OnOffBox(myTracker.isTracking, "Tracking");
				if (GUILayout.Button("Reset Stats", GUILayout.Width(100)))
                {
                    //Re-sync: Init() clears the serialized stat fields directly.
                    myTracker.Init();
                    serializedObject.Update();
                }
			}
		} 
		serializedObject.ApplyModifiedProperties();
    }
}
