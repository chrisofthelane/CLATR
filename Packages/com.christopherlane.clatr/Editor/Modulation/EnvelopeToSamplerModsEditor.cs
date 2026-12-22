// CLATR - CL Audio Tools for Unity
// Copyright (c) 2018-2026 Christopher Lane
// Licensed under the MIT License. See LICENSE at the repository root.

using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEditor;
using CLATR;

/// <summary>Custom Inspector for <see cref="EnvelopeToSamplerMods"/>.</summary>
[CustomEditor(typeof(EnvelopeToSamplerMods))]
[CanEditMultipleObjects]
public class EnvelopeToSamplerModsEditor : Editor 
{
	SerializedProperty implementationNotesProp;
    SerializedProperty envelopeDataSourceProp;
	SerializedProperty envelopeDataAssetProp;
    SerializedProperty envelopeDataComponentProp;
    SerializedProperty interpolationStyleProp;
    SerializedProperty triggerFromSamplerProp;
    SerializedProperty controlSamplerStopProp;
	SerializedProperty remapOutputValueProp;
    SerializedProperty outputStartProp;
    SerializedProperty outputEndProp;
    SerializedProperty updateRateProp;
	SerializedProperty samplerProp;
	SerializedProperty targetProp;
	SerializedProperty releaseExtendsSamplerStopProp;

	void OnEnable()
	{
		implementationNotesProp = serializedObject.FindProperty("implementationNotes");
		envelopeDataSourceProp = serializedObject.FindProperty("envelopeDataSource");
        envelopeDataAssetProp = serializedObject.FindProperty("envelopeDataAsset");
        envelopeDataComponentProp = serializedObject.FindProperty("envelopeDataComponent");
        interpolationStyleProp = serializedObject.FindProperty("interpolationStyle");
        triggerFromSamplerProp = serializedObject.FindProperty("triggerFromSampler");
        controlSamplerStopProp = serializedObject.FindProperty("controlSamplerStop");
        remapOutputValueProp = serializedObject.FindProperty("remapOutputValue");
        outputStartProp = serializedObject.FindProperty("outputStart");
        outputEndProp = serializedObject.FindProperty("outputEnd");
        updateRateProp = serializedObject.FindProperty("updateRate");
        samplerProp = serializedObject.FindProperty("sampler");
        targetProp = serializedObject.FindProperty("target");
		releaseExtendsSamplerStopProp = serializedObject.FindProperty("releaseExtendsSamplerStop");
    }

	/// <inheritdoc/>
	public override void OnInspectorGUI()
    {
		EnvelopeToSamplerMods myEnvelopeToSamplerMods = (EnvelopeToSamplerMods)target;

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
        EditorGUILayout.PropertyField(samplerProp, new GUIContent("Sampler",
		                                                                "A reference to the Sampler, where modulations will be applied.\n\n" +
                                                                 "If left blank, the script will try to find a Sampler, first in the calling object, then in the parent."));
		EditorGUILayout.PropertyField(targetProp, new GUIContent("Modulation Target",
		                                                         "The Sampler parameter the modulation source will modulate."));
		EditorGUI.indentLevel--;
        EditorGUILayout.Space();

		EditorGUILayout.LabelField("Envelope Processing:", EditorStyles.boldLabel);
        EditorGUI.indentLevel++;
        EditorGUILayout.PropertyField(interpolationStyleProp, new GUIContent("Interpolation Style", "Whether envelope segments are linear or exponential curves."));

        EditorGUILayout.PropertyField(triggerFromSamplerProp, new GUIContent("Trigger From Sampler",
		                                                              "Enable to have the envelope start and stop alongside CLATRSampler Play/Stop events"));
        EditorGUILayout.PropertyField(controlSamplerStopProp, new GUIContent("Control Sampler Stop",
                                                                      "Enable to have the envelope stop the sampler whenever the envelope turns off."));
		EditorGUILayout.PropertyField(releaseExtendsSamplerStopProp, new GUIContent("Release Extends Sampler Stop",
                                                              "The release time of this envelope is added to to the sampler's total stop time."));
        EditorGUILayout.PropertyField(remapOutputValueProp, new GUIContent("Remap Output Value", "Enable to remap the output from 0 -> max envelope value to arbitrary floats.\n\n" +
           "This is especially useful to invert the envelope, use negative values, or offset the range while working with normalized envelope values."));

        EditorGUI.indentLevel++;
        if (remapOutputValueProp.boolValue == true) 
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
