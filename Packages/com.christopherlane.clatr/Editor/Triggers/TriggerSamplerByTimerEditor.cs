// CLATR - CL Audio Tools for Unity
// Copyright (c) 2018-2026 Christopher Lane
// Licensed under the MIT License. See LICENSE at the repository root.

using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEditor;
using CLATR;

/// <summary>Custom Inspector for <see cref="TriggerSamplerByTimer"/>.</summary>
[CustomEditor(typeof(TriggerSamplerByTimer))]
[CanEditMultipleObjects]
public class TriggerSamplerByTimerEditor : Editor
{
	SerializedProperty implementationNotesProp;
	SerializedProperty samplerProp;
	SerializedProperty timerModeProp;
	SerializedProperty activeProp;
	SerializedProperty randomTimeMinProp;
	SerializedProperty randomTimeMaxProp;
	SerializedProperty repositionProp;
	SerializedProperty radiusMinProp;
	SerializedProperty radiusMaxProp;
	SerializedProperty angleMinProp;
	SerializedProperty angleMaxProp;   

	void OnEnable()
	{
		implementationNotesProp = serializedObject.FindProperty("implementationNotes");
		samplerProp = serializedObject.FindProperty("sampler");
		timerModeProp = serializedObject.FindProperty("timerMode");
		activeProp = serializedObject.FindProperty("active");
		randomTimeMinProp = serializedObject.FindProperty("randomTimeMin");
		randomTimeMaxProp = serializedObject.FindProperty("randomTimeMax");
		repositionProp = serializedObject.FindProperty("reposition");
		radiusMinProp = serializedObject.FindProperty("radiusMin");
		radiusMaxProp = serializedObject.FindProperty("radiusMax");
		angleMinProp = serializedObject.FindProperty("angleMin");
		angleMaxProp = serializedObject.FindProperty("angleMax");      
	}

	/// <inheritdoc/>
	public override void OnInspectorGUI()
	{
		TriggerSamplerByTimer myTrigger = (TriggerSamplerByTimer)target;

		serializedObject.Update();
        EditorGUILayout.Space();

        if (serializedObject.isEditingMultipleObjects)
        {
            CLATREditorTools.WarningText("Caution: Changing Multiple Objects");
        }

		EditorGUILayout.PropertyField(implementationNotesProp, new GUIContent("Implementation Notes:", "Optional area to leave comments about how this component is being used.\n\nThis can be especially helpful in modular systems where component usage is flexible."));
        EditorGUILayout.Space();

		EditorGUILayout.LabelField("I/O");
        
		EditorGUI.indentLevel++;
		EditorGUILayout.PropertyField(samplerProp, new GUIContent("Sampler",
                                                                        "A reference to the Sampler, where modulations will be applied.\n\n" +
		                                                          "If left blank, the script will try to find a Sampler, first in the calling object, then in the parent."));
		EditorGUI.indentLevel--;               

		EditorGUILayout.Space();

		EditorGUILayout.LabelField("Timer Settings:");
        EditorGUI.indentLevel++;
		EditorGUILayout.PropertyField(activeProp, new GUIContent("Timer Active",
		                                                         "On/Off for whether the timer is running. If off, no new events will be triggered."));
		EditorGUILayout.PropertyField(timerModeProp, new GUIContent("Timer Mode"));
		CLATREditorTools.MinMaxRangedSlider(new GUIContent ("Random Time Interval (s)",
		                                                    "Min and Max amounts of time between events."),
		                                                    randomTimeMinProp, randomTimeMaxProp, 0.0f, 60.0f, "F2", " s");      
		EditorGUI.indentLevel--;

		EditorGUILayout.LabelField("Reposition Settings:");
        EditorGUI.indentLevel++;
		EditorGUILayout.PropertyField(repositionProp, new GUIContent("Reposition", 
		                                                            "An option to move the object on each new trigger."));
		if (EditorGUILayout.BeginFadeGroup(repositionProp.boolValue ? 1.0f : 0.0f))
		{
			EditorGUI.indentLevel++;
			CLATREditorTools.MinMaxRangedSlider(new GUIContent("Radius Range (m)",
			                                                   "The possible placement distance away from the objects initial position"),
			                                    radiusMinProp, radiusMaxProp, 0.0f, 100.0f, "F2", " m");
			CLATREditorTools.MinMaxRangedSlider(new GUIContent("Angle Range (deg)",
			                                                   "The possible vertical angle an object can be repositioned to."), 
			                                    angleMinProp, angleMaxProp, -90.0f, 90.0f, "F2", " deg");
			EditorGUI.indentLevel--;         
		}
		EditorGUILayout.EndFadeGroup();

		EditorGUI.indentLevel--;

		EditorGUILayout.Space();
              
		serializedObject.ApplyModifiedProperties();
	}
}
