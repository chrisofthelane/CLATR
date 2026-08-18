// CLATR - CL Audio Tools for Unity
// Copyright (c) 2018-2026 Christopher Lane
// Licensed under the MIT License. See LICENSE at the repository root.

using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEditor;
using CLATR;

[CustomEditor(typeof(MultiLevelSampler))]
[CanEditMultipleObjects]
public class MultiLevelSamplerEditor : Editor
{
	SerializedProperty implementationNotesProp;
	SerializedProperty soundBanksProp;
	SerializedProperty intensitySourceProp;
	SerializedProperty intensityProp;
    SerializedProperty overrideVolumeProp;
	SerializedProperty useOverrideVolumeProp;
	SerializedProperty overrideSoundBankSettingsProp;
	SerializedProperty masterVolumeProp;
	SerializedProperty masterPitchProp;
    SerializedProperty randomVolumeProp;
    SerializedProperty randomPitchProp;
    SerializedProperty reverseChanceProp;
    SerializedProperty minStartPositionProp;
    SerializedProperty maxStartPositionProp;  
	SerializedProperty minStartDelayProp;
    SerializedProperty maxStartDelayProp;

	void OnEnable()
	{
		implementationNotesProp = serializedObject.FindProperty("implementationNotes");
		soundBanksProp = serializedObject.FindProperty("soundBanks");
		intensitySourceProp = serializedObject.FindProperty("intensitySource");
		intensityProp = serializedObject.FindProperty("intensity");
		overrideVolumeProp = serializedObject.FindProperty("overrideVolume");
		useOverrideVolumeProp = serializedObject.FindProperty("useOverrideVolume");
		overrideSoundBankSettingsProp = serializedObject.FindProperty("overrideSoundBankSettings");      
		masterVolumeProp = serializedObject.FindProperty("masterVolume");
		masterPitchProp = serializedObject.FindProperty("masterPitch");
		randomVolumeProp = serializedObject.FindProperty("randomVolume");
		randomPitchProp = serializedObject.FindProperty("randomPitch");
		reverseChanceProp = serializedObject.FindProperty("reverseChance");
		minStartPositionProp = serializedObject.FindProperty("minStartPosition");
		maxStartPositionProp = serializedObject.FindProperty("maxStartPosition");    
		minStartDelayProp = serializedObject.FindProperty("minStartDelay");
        maxStartDelayProp = serializedObject.FindProperty("maxStartDelay");
	}
       
	public override void OnInspectorGUI()
	{
		
		MultiLevelSampler mySampler = (MultiLevelSampler)target;
        
		serializedObject.Update();      
		EditorGUILayout.Space();

		if (serializedObject.isEditingMultipleObjects)
        {
            CLATREditorTools.WarningText("Caution: Changing Multiple Objects");
        }

		EditorGUILayout.PropertyField(implementationNotesProp, new GUIContent("Implementation Notes:", "Optional area to leave comments about how this component is being used.\n\nThis can be especially helpful in modular systems where component usage is flexible."));
        EditorGUILayout.Space();

		EditorGUILayout.LabelField("Playback Settings:");
		EditorGUI.indentLevel++;
        
		CLATREditorTools.ShowArray(soundBanksProp, "Number of SoundBanks", "SoundBank");

		EditorGUILayout.PropertyField(intensitySourceProp, new GUIContent("Intensity Source",
		                                                                  "Choose whether to manually control intensity directly, or use the incoming Play() volume request to determine intensity."));
                                                                       
        
		if (EditorGUILayout.BeginFadeGroup(intensitySourceProp.enumValueIndex == (int)MultiLevelSampler.IntensitySource.Manual ? 1.0f : 0.0f))
		{
			EditorGUI.indentLevel++;
		   	EditorGUILayout.PropertyField(intensityProp, new GUIContent("Intensity",
																		 "The intensity requested. Used to select which SoundBanks to play."));
			EditorGUI.indentLevel--;         
		}
		EditorGUILayout.EndFadeGroup();
		            
		EditorGUILayout.PropertyField(useOverrideVolumeProp, new GUIContent("Override Volume",
                                                                     "Setting for whether to override any incoming volume requests with this single value."));

		//Read the property, not the field: the field lags by one edit until the properties are applied.
		if (EditorGUILayout.BeginFadeGroup(useOverrideVolumeProp.boolValue ? 1.0f : 0.0f))
		{
			EditorGUI.indentLevel++;
			EditorGUILayout.PropertyField(overrideVolumeProp, new GUIContent("Volume",
																		 "The volume used when overriding."));
			EditorGUI.indentLevel--;
		}
		EditorGUILayout.EndFadeGroup();


		EditorGUI.indentLevel--;
		EditorGUILayout.Space();

		EditorGUILayout.PropertyField(overrideSoundBankSettingsProp, new GUIContent("Override SoundBank Settings", "Option to have all soundbank settings set by this one script."));

		if (EditorGUILayout.BeginFadeGroup(overrideSoundBankSettingsProp.boolValue ? 1.0f : 0.0f))
		{
			EditorGUI.indentLevel++;
			EditorGUILayout.LabelField("Masters");
			EditorGUI.indentLevel++;

			EditorGUILayout.PropertyField(masterVolumeProp, new GUIContent("Volume",
																		  "An override for the main volume of the played sound."));
			EditorGUILayout.PropertyField(masterPitchProp, new GUIContent("Pitch",
																		 "An override for the main pitch of the played sound."));

			EditorGUI.indentLevel--;
			EditorGUILayout.LabelField("Randomizations");
			EditorGUI.indentLevel++;

			EditorGUILayout.PropertyField(randomVolumeProp, new GUIContent("Volume (%)",
																		   "Random amount of volume scaling that will be applied on each Play."));
			EditorGUILayout.PropertyField(randomPitchProp, new GUIContent("Pitch (%)",
																		  "Random amount of pitch scaling that will be applied on each Play."));
			EditorGUILayout.PropertyField(reverseChanceProp, new GUIContent("Reverse (%)",
																			"The percentage chance that playback will be run backwards."));
			CLATREditorTools.MinMaxPercentageSlider(new GUIContent("Start Position",
															   "A time range in the audio file that playback can randomly start from. \n\n"
															   + "0% is the start of the file, 100% is the end of the file.\n\n"
																  + "0->0 will always play from the beginning. 0->100 will start anywhere in the file"),
												minStartPositionProp, maxStartPositionProp);
			EditorGUILayout.LabelField(new GUIContent("Start Delay (sec):", "Amount of time to delay playing the sound. \n\n" +
                              "This is useful for staggering multiple sounds that trigger at once, or providing timing variation."));
            EditorGUI.indentLevel++;

            EditorGUILayout.PropertyField(minStartDelayProp, new GUIContent("Min:", "The shortest possible time to wait before playing the sound."));
            EditorGUILayout.PropertyField(maxStartDelayProp, new GUIContent("Max:", "The longest possible time to wait before playing the sound."));
            EditorGUI.indentLevel--;

			EditorGUI.indentLevel--;
		}
		EditorGUILayout.EndFadeGroup();
		EditorGUILayout.Space();
		serializedObject.ApplyModifiedProperties();
	}
}
