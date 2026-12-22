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

/// <summary>Custom Inspector for <see cref="VelocityTracker"/>.</summary>
[CustomEditor(typeof(VelocityTracker))]
[CanEditMultipleObjects]
public class VelocityTrackerEditor : Editor
{
	SerializedProperty implementationNotesProp;
	SerializedProperty velocitySourceProp;
	SerializedProperty trackedRigidbodyProp;
	SerializedProperty numFramesToSmoothProp;
	SerializedProperty startTrackingThresholdProp;
	SerializedProperty stopTrackingThresholdProp;
	SerializedProperty highestMagnitudeProp;
	SerializedProperty currentMagnitudeProp;
	SerializedProperty statsVisibleProp;

	void OnEnable()
	{
		implementationNotesProp = serializedObject.FindProperty("implementationNotes");      
		velocitySourceProp = serializedObject.FindProperty("velocitySource");
		trackedRigidbodyProp = serializedObject.FindProperty("trackedRigidbody");
		numFramesToSmoothProp = serializedObject.FindProperty("numFramesToSmooth");
		startTrackingThresholdProp = serializedObject.FindProperty("startTrackingThreshold");
		stopTrackingThresholdProp = serializedObject.FindProperty("stopTrackingThreshold");
		highestMagnitudeProp = serializedObject.FindProperty("highestMagnitude");
		currentMagnitudeProp = serializedObject.FindProperty("currentMagnitude");
		statsVisibleProp = serializedObject.FindProperty("statsVisible");
	}

	/// <inheritdoc/>
	public override void OnInspectorGUI()
    {
		VelocityTracker myTracker = (VelocityTracker)target;      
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

		EditorGUILayout.PropertyField(velocitySourceProp, new GUIContent("Velocity Source", "Choice between tracking a Rigidbody or a manually-updated Vector3 for velocity."));
		if (velocitySourceProp.enumValueIndex == (int)VelocityTracker.VelocitySource.Rigidbody)
		{
			EditorGUI.indentLevel++;
			EditorGUILayout.PropertyField(trackedRigidbodyProp, new GUIContent("Rigidbody to Track",
                                                                          "The rigidbody to get Velocity data from.\n\n"
                                                                           + "If left blank, the script will try to find a rigidbody, first in the calling object, then in the parent."));	
			EditorGUI.indentLevel--;
		}

		EditorGUILayout.PropertyField(numFramesToSmoothProp, new GUIContent("Smoothing Frames",
		                                                                    "The number of past input frames to store for averaging.Higher numbers will mean a slower / smoother output."));
        
		EditorGUILayout.LabelField("Velocity Thresholds (magnitude):");
        EditorGUI.indentLevel++;

		EditorGUILayout.PropertyField(startTrackingThresholdProp, new GUIContent("Start Tracking Above:",
		                                                                         "The magnitude at which an object is considered moving, and tracking data should start being collected.\n\n"
                                                                                 +"Useful for limiting tracking only to high values, or just reducing low-level jitter"));

		EditorGUILayout.PropertyField(stopTrackingThresholdProp, new GUIContent("Stop Tracking Below:",
		                                                                        "If an actively tracked object falls below this threshold, tracking will end.\n\n"
		                                                                        + "In general, this setting should always be lower than the start threshold."));
		      
		EditorGUILayout.Space();
		EditorGUI.indentLevel--;
		EditorGUI.indentLevel--;
		statsVisibleProp.boolValue = EditorGUILayout.Foldout(statsVisibleProp.boolValue, "Stats:", true);
		if (statsVisibleProp.boolValue && myTracker.isActiveAndEnabled)
		{
			EditorGUI.indentLevel++;         
			CLATREditorTools.ProgressBar(highestMagnitudeProp.floatValue, "Highest Magnitude: " + highestMagnitudeProp.floatValue.ToString("F3"), 30.0f);
			CLATREditorTools.ProgressBar(currentMagnitudeProp.floatValue, "Current Magnitude: " + currentMagnitudeProp.floatValue.ToString("F3") ,30.0f);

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
