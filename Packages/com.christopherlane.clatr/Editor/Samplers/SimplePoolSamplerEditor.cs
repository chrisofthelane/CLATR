// CLATR - CL Audio Tools for Unity
// Copyright (c) 2018-2026 Christopher Lane
// Licensed under the MIT License. See LICENSE at the repository root.

using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEditor;
using CLATR;

/// <summary>Custom Inspector for <see cref="SimplePoolSampler"/>.</summary>
[CustomEditor(typeof(SimplePoolSampler))]
[CanEditMultipleObjects]
public class SimplePoolSamplerEditor : Editor
{
	SerializedProperty implementationNotesProp;
	SerializedProperty clipSourceProp;
	SerializedProperty audioClipProp;
	SerializedProperty singleSampleZoneProp;
	SerializedProperty zoneMapProp;
	SerializedProperty zoneControlSourceProp;
	SerializedProperty zoneRangeIntReferenceProp;
	SerializedProperty volumeZoneRangeProp;
	SerializedProperty pitchZoneRangeProp;
	SerializedProperty voicePoolProp;
	SerializedProperty playLocationProp;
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
		
		clipSourceProp = serializedObject.FindProperty("clipSource");
		audioClipProp = serializedObject.FindProperty("audioClip");
		singleSampleZoneProp = serializedObject.FindProperty("samplerZone");
		zoneMapProp = serializedObject.FindProperty("zoneMap");
		zoneControlSourceProp = serializedObject.FindProperty("zoneControlSource");
		zoneRangeIntReferenceProp = serializedObject.FindProperty("zoneRangeIntReference");
		volumeZoneRangeProp = serializedObject.FindProperty("volumeZoneRange");
		pitchZoneRangeProp = serializedObject.FindProperty("pitchZoneRange");
		
		voicePoolProp = serializedObject.FindProperty("voicePool");
		playLocationProp = serializedObject.FindProperty("playLocation");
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

    /// <inheritdoc/>
    public override void OnInspectorGUI()
    {
		int startingIndent = EditorGUI.indentLevel;
		SimplePoolSampler mySampler = (SimplePoolSampler)target;

        serializedObject.Update();
        EditorGUILayout.Space();

        if (serializedObject.isEditingMultipleObjects)
        {
            CLATREditorTools.WarningText("Caution: Changing Multiple Objects");
        }

		EditorGUILayout.PropertyField(implementationNotesProp, new GUIContent("Implementation Notes:", "Optional area to leave comments about how this component is being used.\n\nThis can be especially helpful in modular systems where component usage is flexible."));
        EditorGUILayout.Space();
        
		EditorGUILayout.PropertyField(clipSourceProp, new GUIContent("Clip Source", "Where to select the playable audio clip from:\n\n" +
																	 "AudioClip: Choose a clip on this component to play\n\n" +
																	 "Sampler Zone: Use a single SamplerZone asset to play multiple clips\n\n" +
																	 "Zone Map: Use a combination of zones, that are selected partly by a control range input."));

		switch (clipSourceProp.enumValueIndex)
		{
			case (int) SimplePoolSampler.ClipSource.AudioClip:
				EditorGUI.indentLevel++;
				EditorGUILayout.PropertyField(audioClipProp, new GUIContent("Audio Clip", "The audio clip to play."));
				EditorGUI.indentLevel--;
				break;
			case (int) SimplePoolSampler.ClipSource.SamplerZone:
				EditorGUI.indentLevel++;
				EditorGUILayout.PropertyField(singleSampleZoneProp,
					new GUIContent("Sampler Zone", "The SamplerZone to choose samples from."));
				EditorGUI.indentLevel--;
				break;
			case (int) SimplePoolSampler.ClipSource.ZoneMap:
				EditorGUI.indentLevel++;
				EditorGUILayout.PropertyField(zoneMapProp,
					new GUIContent("Sampler Zone Map", "The Sampler Zone map to navigate and choose samples from."));
				EditorGUILayout.LabelField(new GUIContent("ZoneMap Settings:"), EditorStyles.boldLabel);

				EditorGUI.indentLevel++;
				EditorGUILayout.PropertyField(zoneControlSourceProp,
					new GUIContent("ZoneMap Controller",
						"What input to use to choose which zone in the zonemap is active."));
				switch (zoneControlSourceProp.enumValueIndex)
				{
					case (int) SimplePoolSampler.ZoneControlSource.IntReference:
						EditorGUILayout.PropertyField(zoneRangeIntReferenceProp,
							new GUIContent("Int Reference", "The Int Reference to control the zone map with."));
						break;
					case (int) SimplePoolSampler.ZoneControlSource.Intensity:
						break;
					case (int) SimplePoolSampler.ZoneControlSource.FromVolume:
						EditorGUILayout.PropertyField(volumeZoneRangeProp,
							new GUIContent("Volume Range:",
								"Scaling incoming volume requests to the zone map controller. Output should generally be between 0-100"));
						break;
					case (int) SimplePoolSampler.ZoneControlSource.FromPitch:
						EditorGUILayout.PropertyField(pitchZoneRangeProp,
							new GUIContent("Pitch Range:",
								"Scaling incoming pitch requests to the zone map controller. Output should generally be between 0-100"));
						break;
				}

				EditorGUI.indentLevel--;
				EditorGUI.indentLevel--;
				break;
		}

		EditorGUILayout.PropertyField(voicePoolProp, new GUIContent("Voice Pool", "Reference to a voice pool to play these sounds with."));
		EditorGUILayout.PropertyField(playLocationProp, new GUIContent("Play Location", "Where to play the voice in 3D space"));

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
                                                                  + "0->0 will always play from the beginning. 0->100 will start anywhere in the file"),
                                                minStartPositionProp, maxStartPositionProp);
			EditorGUILayout.LabelField(new GUIContent("Start Delay (sec):", "Amount of time to delay playing the sound. \n\n" +
                              "This is useful for staggering multiple sounds that trigger at once, or providing timing variation."));
            EditorGUI.indentLevel++;

            EditorGUILayout.PropertyField(minStartDelayProp, new GUIContent("Min:", "The shortest possible time to wait before playing the sound."));
            EditorGUILayout.PropertyField(maxStartDelayProp, new GUIContent("Max:", "The longest possible time to wait before playing the sound."));
            EditorGUI.indentLevel--;
        }
        EditorGUILayout.EndFadeGroup();

        if (EditorGUI.EndChangeCheck())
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

		EditorGUI.indentLevel = startingIndent;
    }
}
