// CLATR - CL Audio Tools for Unity
// Copyright (c) 2018-2026 Christopher Lane
// Licensed under the MIT License. See LICENSE at the repository root.

using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEditor;
using CLATR;

[CustomEditor(typeof(PolySampler))]
[CanEditMultipleObjects]
public class PolySamplerEditor : Editor
{
	SerializedProperty implementationNotesProp;
	SerializedProperty samplesProp;
	SerializedProperty sampleCycleModeProp;
	SerializedProperty numberOfVoicesProp;
	SerializedProperty voicePrefabProp;
	SerializedProperty overridePrefabSettingsProp;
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
		samplesProp = serializedObject.FindProperty("samples");
		sampleCycleModeProp = serializedObject.FindProperty("sampleCycleMode");
		numberOfVoicesProp = serializedObject.FindProperty("numberOfVoices");
		voicePrefabProp = serializedObject.FindProperty("voicePrefab");
		overridePrefabSettingsProp = serializedObject.FindProperty("overridePrefabSettings");      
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
		
		PolySampler mySampler = (PolySampler)target;
        
		serializedObject.Update();      
		EditorGUILayout.Space();

		if (serializedObject.isEditingMultipleObjects)
        {
            CLATREditorTools.WarningText("Caution: Changing Multiple Objects");
        }

		EditorGUILayout.PropertyField(implementationNotesProp, new GUIContent("Implementation Notes:", "Optional area to leave comments about how this component is being used.\n\nThis can be especially helpful in modular systems where component usage is flexible."));
        EditorGUILayout.Space();

		EditorGUILayout.LabelField("Sample Settings:");
		EditorGUI.indentLevel++;
        
		CLATREditorTools.ShowArray(samplesProp, "Number of Samples", "Sample");

		EditorGUILayout.PropertyField(sampleCycleModeProp, new GUIContent("Sample Cycle Mode",
		                                                                 "The strategy used to move through the Samples array.\n\n"+
		                                                                  "Cycle: Linear cycle. Good for set sequences.\n"+
		                                                                  "Shuffle: Randomly uses all samples before repeating any.\n"+
		                                                                  "Random: Pure random. Can have repeats."));
        
		EditorGUI.indentLevel--;
		EditorGUILayout.Space();

		EditorGUILayout.LabelField("Voice Settings:");
		EditorGUI.indentLevel++;

		EditorGUILayout.PropertyField(numberOfVoicesProp, new GUIContent("Number of Voices",
		                                                                "The number of voice prefabs to instantiate.\n\n"+
		                                                                "Higher voices can mean more natural overlapping sounds, but also cost more performance."));
		EditorGUILayout.PropertyField(voicePrefabProp, new GUIContent("Voice Prefab",
		                                                             "A prefab that contains at least a Sampler and an AudioSource. This is what the sounds will actually be played on."));

		EditorGUI.indentLevel--;
		EditorGUILayout.Space();

		EditorGUI.BeginChangeCheck();
		EditorGUILayout.PropertyField(overridePrefabSettingsProp, new GUIContent("Override Prefab Settings", 
		                                                                         "Enable this to replace existing settings on the Voice Prefab.\n\n" +
		                                                                         "Useful when using a generic prefab with specialized samples"));

		if (EditorGUILayout.BeginFadeGroup(overridePrefabSettingsProp.boolValue ? 1.0f : 0.0f))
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
			                                                      +"0->0 will always play from the beginning. 0->100 will start anywhere in the file"),
                                                minStartPositionProp, maxStartPositionProp);
			EditorGUILayout.LabelField(new GUIContent("Start Delay (sec):", "Amount of time to delay playing the sound. \n\n" +
                              "This is useful for staggering multiple sounds that trigger at once, or providing timing variation."));
            EditorGUI.indentLevel++;

            EditorGUILayout.PropertyField(minStartDelayProp, new GUIContent("Min:", "The shortest possible time to wait before playing the sound."));
            EditorGUILayout.PropertyField(maxStartDelayProp, new GUIContent("Max:", "The longest possible time to wait before playing the sound."));
            EditorGUI.indentLevel--;
		}
		EditorGUILayout.EndFadeGroup();

		if(EditorGUI.EndChangeCheck())
		{
			//Apply first: PushSettingsToSubSamplers reads fields, which lag until applied.
			serializedObject.ApplyModifiedProperties();

			if (overridePrefabSettingsProp.boolValue)
			{
				mySampler.PushSettingsToSubSamplers();
			}
		}

		EditorGUILayout.Space();
		serializedObject.ApplyModifiedProperties();
	}
}
