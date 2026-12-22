// CLATR - CL Audio Tools for Unity
// Copyright (c) 2018-2026 Christopher Lane
// Licensed under the MIT License. See LICENSE at the repository root.

using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEditor;
using CLATR;

/// <summary>Custom Inspector for <see cref="MusicalPitchModulator"/>.</summary>
[CustomEditor(typeof(MusicalPitchModulator))]
[CanEditMultipleObjects]
public class MusicalPitchModulatorEditor : Editor
{
	SerializedProperty implementationNotesProp;
	SerializedProperty triggeringSamplersProp;
	SerializedProperty pitchDestinationsProp;
	SerializedProperty samplerModulationTypeProp;
	SerializedProperty intervalSetSourceProp;
	SerializedProperty localIntervalSetProp;
	SerializedProperty sharedIntervalSetProp;
    SerializedProperty cycleModeProp;
    SerializedProperty transposeProp;

    void OnEnable()
    {
		implementationNotesProp = serializedObject.FindProperty("implementationNotes");
        triggeringSamplersProp = serializedObject.FindProperty("triggeringSamplers");
		pitchDestinationsProp = serializedObject.FindProperty("pitchDestinations");
		samplerModulationTypeProp = serializedObject.FindProperty("samplerModulationType");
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

		EditorGUILayout.LabelField("I/O:", EditorStyles.boldLabel);
        EditorGUI.indentLevel++;

		CLATREditorTools.ShowArray(pitchDestinationsProp, "Destinations to Modulate", "Destination"); 
		EditorGUILayout.PropertyField(samplerModulationTypeProp, new GUIContent("Modulation Type", "Whether the modulation is continously changing pitch, or if it will change only at the next event start."));

		EditorGUILayout.LabelField("Optional:", EditorStyles.boldLabel);

		EditorGUI.indentLevel++;
		CLATREditorTools.ShowArray(triggeringSamplersProp, "Triggering Samplers", "Sampler");

		EditorGUI.indentLevel--;
		EditorGUI.indentLevel--;
        EditorGUILayout.Space();

		EditorGUILayout.LabelField("Musical Interval Settings:", EditorStyles.boldLabel);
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
