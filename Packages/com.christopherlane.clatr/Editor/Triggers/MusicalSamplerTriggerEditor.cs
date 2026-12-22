// CLATR - CL Audio Tools for Unity
// Copyright (c) 2018-2026 Christopher Lane
// Licensed under the MIT License. See LICENSE at the repository root.

using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEditor;
using CLATR;

/// <summary>Custom Inspector for <see cref="MusicalSamplerTrigger"/>.</summary>
[CustomEditor(typeof(MusicalSamplerTrigger))]
[CanEditMultipleObjects]
public class MusicalSamplerTriggerEditor : Editor 
{
	SerializedProperty implementationNotesProp;
	SerializedProperty samplerProp;
	SerializedProperty intervalSetSourceProp;
    SerializedProperty localIntervalSetProp;
    SerializedProperty sharedIntervalSetProp;
	SerializedProperty cycleModeProp;
    SerializedProperty transposeProp;
    
    void OnEnable()
    {
		implementationNotesProp = serializedObject.FindProperty("implementationNotes");
		samplerProp = serializedObject.FindProperty("sampler");
		intervalSetSourceProp = serializedObject.FindProperty("intervalSetSource");
        localIntervalSetProp = serializedObject.FindProperty("localIntervalSet");
        sharedIntervalSetProp = serializedObject.FindProperty("sharedIntervalSet");
		cycleModeProp = serializedObject.FindProperty("cycleMode");
		transposeProp = serializedObject.FindProperty("localTransposeOffset");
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
        
        EditorGUILayout.PropertyField(samplerProp, new GUIContent("Sampler",
                                                                        "A reference to the Sampler, where modulations will be applied.\n\n" +
		                                                          "If left blank, the script will try to find a Sampler, first in the calling object, then in the parent."));
        EditorGUI.indentLevel--;
        EditorGUILayout.Space();

        EditorGUILayout.LabelField("Musical Interval Settings:");
        EditorGUI.indentLevel++;

		EditorGUILayout.PropertyField(intervalSetSourceProp, new GUIContent("Interval Set Source", "Whether to use a local or shared Interval Set Source"));

		EditorGUI.indentLevel++;
        if (intervalSetSourceProp.enumValueIndex == (int)MusicalPitchModulator.IntervalSetSource.local)
        {
            EditorGUILayout.PropertyField(localIntervalSetProp, new GUIContent("Local Interval Set", "The local interval set to use for pitch modulation."));
            EditorGUILayout.PropertyField(cycleModeProp, new GUIContent("Cycle Mode",
                                                            "The strategy used to move through the Intervals.\n\n" +
                                                                  "Cycle: Linear cycle. Good for set sequences.\n" +
                                                                  "Shuffle: Randomly uses all intervals before repeating any.\n" +
                                                                  "Random: Pure random. Can have repeats."));
        }

        if (intervalSetSourceProp.enumValueIndex == (int)MusicalPitchModulator.IntervalSetSource.shared)
        {
            EditorGUILayout.PropertyField(sharedIntervalSetProp, new GUIContent("Shared Interval Set", "The shared interval set to use for pitch modulation."));
        }      

		EditorGUI.indentLevel--;
		EditorGUILayout.Space();
		EditorGUILayout.PropertyField(transposeProp, new GUIContent("Transpose",
																	"Transposition offset for all intervals"));
                                                                        
        EditorGUI.indentLevel--;
  
        EditorGUILayout.Space();
        serializedObject.ApplyModifiedProperties();
    }
}
