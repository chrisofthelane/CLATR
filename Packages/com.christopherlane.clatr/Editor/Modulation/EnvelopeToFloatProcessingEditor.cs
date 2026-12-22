// CLATR - CL Audio Tools for Unity
// Copyright (c) 2018-2026 Christopher Lane
// Licensed under the MIT License. See LICENSE at the repository root.

using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEditor;
using CLATR;

/// <summary>Custom Inspector for <see cref="EnvelopeToFloatProcessing"/>.</summary>
[CustomEditor(typeof(EnvelopeToFloatProcessing))]
[CanEditMultipleObjects]
public class EnvelopeToFloatProcessingEditor : Editor 
{
	SerializedProperty implementationNotesProp;
    SerializedProperty envelopeDataSourceProp;
	SerializedProperty envelopeDataAssetProp;
    SerializedProperty envelopeDataComponentProp;
    SerializedProperty interpolationStyleProp;
    SerializedProperty remapOutputRangeProp;
    SerializedProperty outputStartProp;
    SerializedProperty outputEndProp;
    SerializedProperty updateRateProp;
	SerializedProperty outFloatProp;

	void OnEnable()
	{
		implementationNotesProp = serializedObject.FindProperty("implementationNotes");
		envelopeDataSourceProp = serializedObject.FindProperty("envelopeDataSource");
        envelopeDataAssetProp = serializedObject.FindProperty("envelopeDataAsset");
        envelopeDataComponentProp = serializedObject.FindProperty("envelopeDataComponent");
        interpolationStyleProp = serializedObject.FindProperty("interpolationStyle");
        remapOutputRangeProp = serializedObject.FindProperty("remapOutputRange");
        outputStartProp = serializedObject.FindProperty("outputStart");
        outputEndProp = serializedObject.FindProperty("outputEnd");
        updateRateProp = serializedObject.FindProperty("updateRate");
        outFloatProp = serializedObject.FindProperty("outFloat");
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

        EditorGUILayout.PropertyField(envelopeDataSourceProp, new GUIContent("Envelope Data Source",
                                                                        "Whether to use an asset or component reference for the envelope times."));
        EditorGUI.indentLevel++;
        switch (envelopeDataSourceProp.enumValueIndex) 
        {
            case (int)AHDSRAudioEnvelope.EnvelopeDataSource.Asset:
                EditorGUILayout.PropertyField(envelopeDataAssetProp, new GUIContent("Env Asset",
                                                                "The asset to get values from."));
                break;
            case (int)AHDSRAudioEnvelope.EnvelopeDataSource.Component:
                EditorGUILayout.PropertyField(envelopeDataComponentProp, new GUIContent("Env Component",
                                                                "The component to get values from."));
                break;
        }
        EditorGUI.indentLevel--;
		EditorGUILayout.PropertyField(outFloatProp, new GUIContent("Float Output",
                                                                   "A reference to the output float destination."));
        
		EditorGUI.indentLevel--;
        EditorGUILayout.Space();

		EditorGUILayout.LabelField("Envelope Processing:", EditorStyles.boldLabel);
        EditorGUI.indentLevel++;
        EditorGUILayout.PropertyField(interpolationStyleProp, new GUIContent("Interpolation Style", "Whether envelope segments are linear or exponential curves."));
        
        EditorGUILayout.PropertyField(remapOutputRangeProp, new GUIContent("Remap Output", "Enable to remap the output from 0 -> max envelope value to arbitrary floats.\n\n" +
           "This is especially useful to invert the envelope, use negative values, or offset the range while working with normalized envelope values."));

        EditorGUI.indentLevel++;
        if (remapOutputRangeProp.boolValue == true) 
        {
            EditorGUILayout.PropertyField(outputStartProp, new GUIContent("Output Start", "The lowest (or starting/ending) point of the envelope after output."));
            EditorGUILayout.PropertyField(outputEndProp, new GUIContent("Output End", "The new highest/peak value of the envelope."));
        }
        EditorGUI.indentLevel--;
        EditorGUI.indentLevel--;

        EditorGUILayout.Space();
        serializedObject.ApplyModifiedProperties();
    }
   
}
