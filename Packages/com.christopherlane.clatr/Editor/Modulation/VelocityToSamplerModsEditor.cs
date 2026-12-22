// CLATR - CL Audio Tools for Unity
// Copyright (c) 2018-2026 Christopher Lane
// Licensed under the MIT License. See LICENSE at the repository root.

using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEditor;
using CLATR;

/// <summary>Custom Inspector for <see cref="VelocityToSamplerMods"/>.</summary>
[CustomEditor(typeof(VelocityToSamplerMods))]
[CanEditMultipleObjects]
public class VelocityToSamplerModsEditor : Editor 
{
	SerializedProperty implementationNotesProp;
	SerializedProperty trackerProp;
	SerializedProperty samplerProp;
	SerializedProperty targetProp;   
	SerializedProperty outputMinProp;
	SerializedProperty outputMaxProp;
	SerializedProperty inputFilterProp;

	void OnEnable()
	{
		implementationNotesProp = serializedObject.FindProperty("implementationNotes");
		trackerProp = serializedObject.FindProperty("tracker");
		samplerProp = serializedObject.FindProperty("sampler");
        targetProp = serializedObject.FindProperty("target");
		outputMinProp = serializedObject.FindProperty("outputMin");
		outputMaxProp = serializedObject.FindProperty("outputMax");
		inputFilterProp = serializedObject.FindProperty("inputFilter");  
	}

	/// <inheritdoc/>
	public override void OnInspectorGUI()
    {

		VelocityToSamplerMods myVelocityToSamplerMods = (VelocityToSamplerMods)target;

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
		EditorGUILayout.PropertyField(samplerProp, new GUIContent("Sampler",
		                                                                "A reference to the Sampler, where modulations will be applied.\n\n" +
		                                                          "If left blank, the script will try to find a Sampler, first in the calling object, then in the parent."));
		EditorGUILayout.PropertyField(targetProp, new GUIContent("Modulation Target",
		                                                         "The Sampler parameter the modulation source will modulate."));
		EditorGUI.indentLevel--;
        EditorGUILayout.Space();

		EditorGUILayout.LabelField("Velocity Processing:");
        EditorGUI.indentLevel++;
		EditorGUILayout.PropertyField(inputFilterProp, new GUIContent("Input Filter",
		                                                              "The range of velocity values that are monitored for remapping to output."), true);
		EditorGUI.indentLevel--;

		EditorGUILayout.LabelField(new GUIContent("Output Target Mapping:", "Values between velocity min and max are scaled between Output Start and End"));
		EditorGUI.indentLevel++;
		float outputMin;
		float outputMax;
		switch(targetProp.enumValueIndex)
		{
			case (int)VelocityToSamplerMods.ModulationTarget.Pitch:
				outputMin = -3.0f;
				outputMax = 3.0f;
				break;
			case (int)VelocityToSamplerMods.ModulationTarget.Volume:
				outputMin = 0.0f;
				outputMax = 2.0f;
				break;
			default:
				outputMin = 0.0f;
				outputMax = 2.0f;
				break;
		}

		EditorGUILayout.Slider(outputMinProp, outputMin, outputMax, new GUIContent("Start",
                                                                                  "The output value when a minimum velocity event is received."));
        EditorGUILayout.Slider(outputMaxProp, outputMin, outputMax, new GUIContent("End",
                                                                                  "The output value when a maximum velocity event is reached."));
		if (ValueOutOfRange(outputMinProp, outputMin, outputMax) || ValueOutOfRange(outputMaxProp, outputMin, outputMax))
		{
			CLATREditorTools.WarningText("Output mapping out of range for this Target!");
		}
		EditorGUI.indentLevel--;
		EditorGUILayout.Space();
        serializedObject.ApplyModifiedProperties();
        
    }

	bool ValueOutOfRange(SerializedProperty property, float min, float max)
	{
		return (property.floatValue < min || property.floatValue > max);
	}
}
