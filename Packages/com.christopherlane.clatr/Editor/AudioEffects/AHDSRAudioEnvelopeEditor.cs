// CLATR - CL Audio Tools for Unity
// Copyright (c) 2018-2026 Christopher Lane
// Licensed under the MIT License. See LICENSE at the repository root.

using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEditor;
using CLATR;

/// <summary>Custom Inspector for <see cref="AHDSRAudioEnvelope"/>.</summary>
[CustomEditor(typeof(AHDSRAudioEnvelope))]
[CanEditMultipleObjects]
public class AHDSRAudioEnvelopeEditor : Editor
{
	SerializedProperty implementationNotesProp;
	SerializedProperty interpolationStyleProp;
	SerializedProperty envelopeDataSourceProp;
	SerializedProperty envelopeDataAssetProp;
	SerializedProperty envelopeDataComponentProp;
       
    void OnEnable()
	{
		implementationNotesProp = serializedObject.FindProperty("implementationNotes");
		interpolationStyleProp = serializedObject.FindProperty("interpolationStyle");
		envelopeDataSourceProp = serializedObject.FindProperty("envelopeDataSource");
		envelopeDataAssetProp = serializedObject.FindProperty("envelopeDataAsset");
		envelopeDataComponentProp = serializedObject.FindProperty("envelopeDataComponent");
    }

    /// <inheritdoc/>
    public override void OnInspectorGUI()
    {
	    AHDSRAudioEnvelope thisEnvelope = (AHDSRAudioEnvelope) target;
	    
        serializedObject.Update();
        EditorGUILayout.Space();

        if (serializedObject.isEditingMultipleObjects)
        {
            CLATREditorTools.WarningText("Caution: Changing Multiple Objects");
        }

		EditorGUILayout.PropertyField(implementationNotesProp, new GUIContent("Implementation Notes:", "Optional area to leave comments about how this component is being used.\n\nThis can be especially helpful in modular systems where component usage is flexible."));
        EditorGUILayout.Space();

		EditorGUILayout.PropertyField(interpolationStyleProp, new GUIContent("Interpolation Style","Whether envelope segments are linear or exponential curves."));

		//Watch for changes to the assignment so we can re-init if the source is changed.
		EditorGUI.BeginChangeCheck();
		EditorGUILayout.PropertyField(envelopeDataSourceProp, new GUIContent("Envelope Data Source",
		                                                                "Whether to use an asset or component reference for the envelope times."));
                                                                                   
		EditorGUI.indentLevel++;
		switch(envelopeDataSourceProp.enumValueIndex)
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

		if (EditorGUI.EndChangeCheck())
		{
			thisEnvelope.Init();
		}
		
		EditorGUILayout.Space();
        serializedObject.ApplyModifiedProperties();
    }   
}
