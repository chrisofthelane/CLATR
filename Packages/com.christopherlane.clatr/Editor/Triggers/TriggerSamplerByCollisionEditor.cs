// CLATR - CL Audio Tools for Unity
// Copyright (c) 2018-2026 Christopher Lane
// Licensed under the MIT License. See LICENSE at the repository root.

using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEditor;
using CLATR;

/// <summary>Custom Inspector for <see cref="TriggerSamplerByCollision"/>.</summary>
[CustomEditor(typeof(TriggerSamplerByCollision))]
[CanEditMultipleObjects]
public class TriggerSamplerByCollisionEditor : Editor
{
	SerializedProperty implementationNotesProp;
	SerializedProperty samplerProp;
	SerializedProperty filterProp;
	SerializedProperty tagFilterProp;
    SerializedProperty playModeProp;
	SerializedProperty collisionVelocityMonitorProp;
    SerializedProperty velocityThresholdProp;
    SerializedProperty cooldownTimeProp;
    SerializedProperty volumeModeProp;
	SerializedProperty pitchModeProp;
	SerializedProperty filterModeProp;
    SerializedProperty fixedVolumeProp;
	SerializedProperty fixedPitchProp;
	SerializedProperty fixedFilterProp;
	SerializedProperty volumeScalerProp;
	SerializedProperty pitchScalerProp;
	SerializedProperty filterScalerProp;
       
	bool showVolumeProcessing;   
	bool showPitchProcessing;   
	bool showFilterProcessing;

    void OnEnable()
    {
		implementationNotesProp = serializedObject.FindProperty("implementationNotes");
        samplerProp = serializedObject.FindProperty("sampler");
		filterProp = serializedObject.FindProperty("filter");
		tagFilterProp = serializedObject.FindProperty("tagFilter");
		playModeProp = serializedObject.FindProperty("playMode");
		collisionVelocityMonitorProp = serializedObject.FindProperty("collisionVelocityMonitor");
        velocityThresholdProp = serializedObject.FindProperty("velocityThreshold");
		cooldownTimeProp = serializedObject.FindProperty("cooldownTime");
        volumeModeProp = serializedObject.FindProperty("volumeMode");
		pitchModeProp = serializedObject.FindProperty("pitchMode");
		filterModeProp = serializedObject.FindProperty("filterMode");
        fixedVolumeProp = serializedObject.FindProperty("fixedVolume");
		fixedPitchProp = serializedObject.FindProperty("fixedPitch");
		fixedFilterProp = serializedObject.FindProperty("fixedFilter");
		volumeScalerProp = serializedObject.FindProperty("volumeScaler");
		pitchScalerProp = serializedObject.FindProperty("pitchScaler");
		filterScalerProp = serializedObject.FindProperty("filterScaler");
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
		EditorGUILayout.PropertyField(filterProp, new GUIContent("LowPass Filter",
		                                                         "(Optional) A reference to a filter, where cutoff frequency modulations will be applied.\n\n" +
                                                                  "If left blank, the script will not try to find a Filter, and filtering control will be ignored."));
		EditorGUILayout.PropertyField(tagFilterProp, new GUIContent("Filter Collisions by Tag",
                                                                 "(Optional) A reference to a tag-based collision filter, where tags can be specified to be allowed.\n\n" +
                                                                  "If left blank, all collisions on this object's rigidbody will be evaluated."));


		EditorGUI.indentLevel--;
        EditorGUILayout.Space();

        EditorGUILayout.LabelField("Trigger Settings:");
        EditorGUI.indentLevel++;
        EditorGUILayout.PropertyField(playModeProp, new GUIContent("Play Mode"));
		EditorGUILayout.PropertyField(cooldownTimeProp, new GUIContent("Retrigger Cooldown time (s)"));
		EditorGUILayout.PropertyField(velocityThresholdProp, new GUIContent("Velocity Threshold", "Minimum velocity magnitude required to trigger on collision."));
		CLATREditorTools.ProgressBar(collisionVelocityMonitorProp.floatValue, "Last Collision Velocity: " + collisionVelocityMonitorProp.floatValue.ToString("F3"), 20.0f);

        EditorGUI.indentLevel--;

        EditorGUILayout.Space();

		showVolumeProcessing = EditorGUILayout.Foldout(showVolumeProcessing, "Volume Processing:");
		if(showVolumeProcessing)
		{
            EditorGUI.indentLevel++;
            EditorGUILayout.PropertyField(volumeModeProp, new GUIContent("Volume Mode",
                                                                        "Whether triggered events occur with a fixed volume, or scaled based on the intensity of collision."));
            EditorGUI.indentLevel++;
            switch (volumeModeProp.enumValueIndex)
            {
                case (int)TriggerSamplerByCollision.ScalingMode.Fixed:
                    EditorGUILayout.PropertyField(fixedVolumeProp, new GUIContent("Fixed Volume"));
                    break;
                case (int)TriggerSamplerByCollision.ScalingMode.Scaled:
                    EditorGUILayout.PropertyField(volumeScalerProp, new GUIContent("Scaled Input Filter",
                                                                          "The range of velocity values that are monitored for remapping to output."), true);
                    EditorGUILayout.Space();
                    break;
                default:
                    break;
            }
            EditorGUI.indentLevel--;


            EditorGUI.indentLevel--;

            EditorGUILayout.Space();	
		}

		showPitchProcessing = EditorGUILayout.Foldout(showPitchProcessing, "Pitch Offset Processing:");
		if (showPitchProcessing)
		{
			EditorGUI.indentLevel++;
            EditorGUILayout.PropertyField(pitchModeProp, new GUIContent("Pitch Mode",
                                                                        "Whether triggered events occur with a fixed pitch, or scaled based on the intensity of collision."));
            EditorGUI.indentLevel++;
            switch (pitchModeProp.enumValueIndex)
            {
                case (int)TriggerSamplerByCollision.ScalingMode.Fixed:
                    EditorGUILayout.PropertyField(fixedPitchProp, new GUIContent("Fixed Pitch"));
                    break;
                case (int)TriggerSamplerByCollision.ScalingMode.Scaled:
                    EditorGUILayout.PropertyField(pitchScalerProp, new GUIContent("Scaled Input Filter",
                                                                          "The range of velocity values that are monitored for remapping to output."), true);
                    EditorGUILayout.Space();
                    break;
                default:
                    break;
            }
            EditorGUI.indentLevel--;
            EditorGUI.indentLevel--;
            EditorGUILayout.Space();
		}

		showFilterProcessing = EditorGUILayout.Foldout(showFilterProcessing, "Filter Cutoff Processing:");
		if (showFilterProcessing)
		{
			EditorGUI.indentLevel++;
            EditorGUILayout.PropertyField(filterModeProp, new GUIContent("Filter Cutoff Mode",
                                                                        "Whether triggered events occur with a fixed cutoff frequency, or scaled based on the intensity of collision."));
            EditorGUI.indentLevel++;
            switch (filterModeProp.enumValueIndex)
            {
                case (int)TriggerSamplerByCollision.ScalingMode.Fixed:
                    EditorGUILayout.PropertyField(fixedFilterProp, new GUIContent("Fixed Cutoff"));
                    break;
                case (int)TriggerSamplerByCollision.ScalingMode.Scaled:
                    EditorGUILayout.PropertyField(filterScalerProp, new GUIContent("Scaled Input Filter",
                                                                          "The range of velocity values that are monitored for remapping to output."), true);
                    EditorGUILayout.Space();
                    break;
                default:
                    break;
            }
            EditorGUI.indentLevel--;

            EditorGUI.indentLevel--;


            EditorGUI.indentLevel--;
            EditorGUILayout.Space();         
		}
            
        serializedObject.ApplyModifiedProperties();
    }
}
