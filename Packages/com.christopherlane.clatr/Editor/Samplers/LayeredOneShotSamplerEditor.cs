// CLATR - CL Audio Tools for Unity
// Copyright (c) 2018-2026 Christopher Lane
// Licensed under the MIT License. See LICENSE at the repository root.

using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEditor;
using CLATR;

/// <summary>Custom Inspector for <see cref="LayeredOneShotSampler"/>.</summary>
[CustomEditor(typeof(LayeredOneShotSampler))]
[CanEditMultipleObjects]
public class LayeredOneShotSamplerEditor : Editor
{
	SerializedProperty implementationNotesProp;
	SerializedProperty randomVolumeProp;
	SerializedProperty randomPitchProp;
	SerializedProperty minStartDelayProp;
	SerializedProperty maxStartDelayProp;
	SerializedProperty layersProp;
	SerializedProperty setIntensityFromVolumeProp;
	SerializedProperty volumeToIntensityMapProp;
	SerializedProperty remapVolumeProp;
	SerializedProperty remapVolumeMinProp;
	SerializedProperty remapVolumeMaxProp;
    
	void OnEnable()
	{
		implementationNotesProp = serializedObject.FindProperty("implementationNotes");
		randomVolumeProp = serializedObject.FindProperty("randomVolume");
		randomPitchProp = serializedObject.FindProperty("randomPitch");
		minStartDelayProp = serializedObject.FindProperty("minStartDelay");
		maxStartDelayProp = serializedObject.FindProperty("maxStartDelay");
		layersProp = serializedObject.FindProperty("layersAsset");
		volumeToIntensityMapProp = serializedObject.FindProperty("volumeToIntensityMap");
		setIntensityFromVolumeProp = serializedObject.FindProperty("setIntensityFromVolume");
		remapVolumeProp = serializedObject.FindProperty("remapVolume");
		remapVolumeMinProp = serializedObject.FindProperty("remapVolumeMin");
		remapVolumeMaxProp = serializedObject.FindProperty("remapVolumeMax");
	}

	/// <inheritdoc/>
	public override void OnInspectorGUI()
    {      
		LayeredOneShotSampler mySampler = (LayeredOneShotSampler)target;

		serializedObject.Update();
		EditorGUILayout.Space();
		int startingIndent = EditorGUI.indentLevel;

		if (serializedObject.isEditingMultipleObjects)
		{
			CLATREditorTools.WarningText("Caution: Changing Multiple Objects");
		}
     
		EditorGUILayout.PropertyField(implementationNotesProp, new GUIContent("Implementation Notes:", "Optional area to leave comments about how this component is being used.\n\nThis can be especially helpful in modular systems where component usage is flexible."));
        EditorGUILayout.Space();

        EditorGUILayout.LabelField(new GUIContent("Playback Layers"), EditorStyles.boldLabel);
        EditorGUILayout.PropertyField(layersProp,
	        new GUIContent("Layers Asset", "The asset to use for choosing and triggering layers to play."));
        EditorGUILayout.Space();
        
		EditorGUILayout.LabelField(new GUIContent("Play Settings:", "Main settings for clip selection and play mode style."), EditorStyles.boldLabel);

		EditorGUI.indentLevel++;
		
		EditorGUILayout.PropertyField(setIntensityFromVolumeProp,
			new GUIContent("Intensity via Volume",
				"When enabled, the intensity value of the sampler is set based on the volume of the play requests."));

		if (setIntensityFromVolumeProp.boolValue == true)
		{
			EditorGUI.indentLevel++;
			EditorGUILayout.CurveField(volumeToIntensityMapProp, Color.green, new Rect(0, 0, 1f, 100f),
				new GUIContent("Volume Intensity Map", "The relationship between incoming volume (x) and intensity (y) during a playcall"));
			
			EditorGUILayout.PropertyField(remapVolumeProp,
				new GUIContent("Re-map Volume",
					"When enabled, the volume played is remapped to this min/max range. This is useful if you want to let incoming volume dictate intensity, but might still want lower intensity sounds to play with a louder volume."));
			if (remapVolumeProp.boolValue == true)
			{
				EditorGUI.indentLevel++;
				CLATREditorTools.MinMaxRangedSlider(new GUIContent(
						"Output Volume Range",
						"The min and max volumes that incoming 0-1 volumes will be scaled to."),
					remapVolumeMinProp, remapVolumeMaxProp, 0f, 1f);
				EditorGUI.indentLevel--;
			}
			EditorGUI.indentLevel--;
		}
        
		EditorGUI.indentLevel--;
		EditorGUILayout.Space();

		EditorGUILayout.LabelField(new GUIContent("Per-Play Randomizations:", "These are re-rolled on every Play call"), EditorStyles.boldLabel);
        EditorGUI.indentLevel++;

		CLATREditorTools.PercentageSlider(new GUIContent("Volume (%)",
                                            "Random amount of volume scaling that will be applied on each Play."),
		                                  randomVolumeProp);
		
		CLATREditorTools.PercentageSlider(new GUIContent("Pitch (%)",
		                                                "Random amount of pitch scaling that will be applied on each Play."),
		                                                randomPitchProp);

		EditorGUILayout.LabelField(new GUIContent("Start Delay (sec):", "Amount of time to delay playing the sound. \n\n" +
		                                                                "This is useful for staggering multiple sounds that trigger at once, or providing timing variation."));
		EditorGUI.indentLevel++;

		EditorGUILayout.PropertyField(minStartDelayProp, new GUIContent("Min:", "The shortest possible time to wait before playing the sound."));
		EditorGUILayout.PropertyField(maxStartDelayProp, new GUIContent("Max:", "The longest possible time to wait before playing the sound."));
  
		EditorGUI.indentLevel--;
		EditorGUI.indentLevel--;
		
		EditorGUILayout.Space();
		serializedObject.ApplyModifiedProperties();

		EditorGUI.indentLevel = startingIndent;
    }
}
