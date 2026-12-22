// CLATR - CL Audio Tools for Unity
// Copyright (c) 2018-2026 Christopher Lane
// Licensed under the MIT License. See LICENSE at the repository root.

using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEditor;
using CLATR;

/// <summary>Custom Inspector for <see cref="SimpleSampler"/>.</summary>
[CustomEditor(typeof(SimpleSampler))]
[CanEditMultipleObjects]
public class SimpleSamplerEditor : Editor 
{
	SerializedProperty implementationNotesProp;
	SerializedProperty volumeEnvelopeProp;
	SerializedProperty legatoModeProp;
	SerializedProperty retriggerEnvelopeOnLegatoProp;
	SerializedProperty retriggerEventModulatorsOnLegatoProp;
	SerializedProperty randomVolumeProp;
	SerializedProperty randomPitchProp;
	SerializedProperty reverseChanceProp;
	SerializedProperty syncClipPositionToScheduledTimeProp;
	SerializedProperty minStartPositionProp;
	SerializedProperty maxStartPositionProp;
	SerializedProperty minStartDelayProp;
	SerializedProperty maxStartDelayProp;
	SerializedProperty clipSourceProp;
	SerializedProperty audioClipProp;
	SerializedProperty singleSampleZoneProp;
	SerializedProperty zoneMapProp;
	SerializedProperty zoneControlSourceProp;
	SerializedProperty zoneRangeIntReferenceProp;
	SerializedProperty volumeZoneRangeProp;
	SerializedProperty pitchZoneRangeProp;
	SerializedProperty envelopeStopsSamplerProp;
    
	void OnEnable()
	{
		implementationNotesProp = serializedObject.FindProperty("implementationNotes");
		volumeEnvelopeProp = serializedObject.FindProperty("volumeEnvelope");
		legatoModeProp = serializedObject.FindProperty("legatoMode");
		retriggerEnvelopeOnLegatoProp = serializedObject.FindProperty("retriggerEnvelopeOnLegato");
		retriggerEventModulatorsOnLegatoProp = serializedObject.FindProperty("retriggerEventModulatorsOnLegato");
		randomVolumeProp = serializedObject.FindProperty("randomVolume");
		randomPitchProp = serializedObject.FindProperty("randomPitch");
		reverseChanceProp = serializedObject.FindProperty("reverseChance");
		syncClipPositionToScheduledTimeProp = serializedObject.FindProperty("syncClipPositionToScheduledTime");
		minStartPositionProp = serializedObject.FindProperty("minStartPosition");
		maxStartPositionProp = serializedObject.FindProperty("maxStartPosition");
		minStartDelayProp = serializedObject.FindProperty("minStartDelay");
		maxStartDelayProp = serializedObject.FindProperty("maxStartDelay");
		clipSourceProp = serializedObject.FindProperty("clipSource");
		audioClipProp = serializedObject.FindProperty("audioClip");
		singleSampleZoneProp = serializedObject.FindProperty("singleSamplerZone");
		zoneMapProp = serializedObject.FindProperty("zoneMap");
		zoneControlSourceProp = serializedObject.FindProperty("zoneControlSource");
		zoneRangeIntReferenceProp = serializedObject.FindProperty("zoneRangeIntReference");
		volumeZoneRangeProp = serializedObject.FindProperty("volumeZoneRange");
		pitchZoneRangeProp = serializedObject.FindProperty("pitchZoneRange");
		envelopeStopsSamplerProp = serializedObject.FindProperty("envelopeStopsSampler");
	}

	/// <inheritdoc/>
	public override void OnInspectorGUI()
    {      
		SimpleSampler mySampler = (SimpleSampler)target;

		serializedObject.Update();
		EditorGUILayout.Space();
		int startingIndent = EditorGUI.indentLevel;

		if (serializedObject.isEditingMultipleObjects)
		{
			CLATREditorTools.WarningText("Caution: Changing Multiple Objects");
		}
     
		EditorGUILayout.PropertyField(implementationNotesProp, new GUIContent("Implementation Notes:", "Optional area to leave comments about how this component is being used.\n\nThis can be especially helpful in modular systems where component usage is flexible."));
        EditorGUILayout.Space();

		EditorGUILayout.LabelField(new GUIContent("Play Settings:", "Main settings for clip selection and play mode style."), EditorStyles.boldLabel);

		EditorGUI.indentLevel++;
		EditorGUILayout.PropertyField(clipSourceProp, new GUIContent("Clip Source", "Where to select the playable audio clip from:\n\n" +
																	 "AudioSource: Whatever clip is already loaded on the AudioSource\n\n" +
																	 "AudioClip: Choose a clip on this component to play\n\n" +
																	 "Sampler Zone: Use a single SamplerZone asset to play multiple clips\n\n" +
																	 "Zone Map: Use a combination of zones, that are selected partly by a control range input."));

		switch (clipSourceProp.enumValueIndex)
		{
			case (int)SimpleSampler.ClipSource.AudioSource:
				break;
			case (int)SimpleSampler.ClipSource.AudioClip:
				EditorGUI.indentLevel++;
				EditorGUILayout.PropertyField(audioClipProp, new GUIContent("Audio Clip", "The audio clip to play."));
				EditorGUI.indentLevel--;
				break;
			case (int)SimpleSampler.ClipSource.SamplerZone:
				EditorGUI.indentLevel++;
				EditorGUILayout.PropertyField(singleSampleZoneProp, new GUIContent("Sampler Zone", "The SamplerZone to choose samples from."));
				EditorGUI.indentLevel--;
				break;
			case (int)SimpleSampler.ClipSource.ZoneMap:
				EditorGUI.indentLevel++;
				EditorGUILayout.PropertyField(zoneMapProp, new GUIContent("Sampler Zone Map", "The Sampler Zone map to navigate and choose samples from."));
				EditorGUILayout.LabelField(new GUIContent("ZoneMap Settings:"), EditorStyles.boldLabel);

				EditorGUI.indentLevel++;
				EditorGUILayout.PropertyField(zoneControlSourceProp, new GUIContent("ZoneMap Controller", "What input to use to choose which zone in the zonemap is active."));
				switch (zoneControlSourceProp.enumValueIndex)
				{
					case (int)SimpleSampler.ZoneControlSource.IntReference:
						EditorGUILayout.PropertyField(zoneRangeIntReferenceProp, new GUIContent("Int Reference", "The Int Reference to control the zone map with."));
						break;
					case (int)SimpleSampler.ZoneControlSource.Intensity:
						break;
					case (int)SimpleSampler.ZoneControlSource.FromVolume:
						EditorGUILayout.PropertyField(volumeZoneRangeProp, new GUIContent("Volume Range:", "Scaling incoming volume requests to the zone map controller. Output should generally be between 0-100"));
						break;
					case (int)SimpleSampler.ZoneControlSource.FromPitch:
						EditorGUILayout.PropertyField(pitchZoneRangeProp, new GUIContent("Pitch Range:", "Scaling incoming pitch requests to the zone map controller. Output should generally be between 0-100"));
						break;
				}
				EditorGUI.indentLevel--;
				EditorGUI.indentLevel--;
				break;
		}
              
		EditorGUILayout.PropertyField(legatoModeProp, new GUIContent("Legato Mode", "How to handle play requests when the sampler is already playing./n/n" +
																		"Never: Always stop the current sound and play the new request./n/n" +
																		"Never for New Sounds: Stop the current sound when new samples would be played. This creates a Legato mode for same-sound requests only./n/n" +
																		"Always: Do legato for new and same sound requests."));
		if (legatoModeProp.enumValueIndex != (int)SimpleSampler.LegatoMode.Never)
		{
			EditorGUILayout.LabelField("Legato Settings:");
            EditorGUI.indentLevel++;
            EditorGUILayout.PropertyField(retriggerEnvelopeOnLegatoProp, new GUIContent("Retrigger Envelope", "When retriggering in a legato mode, whether to retrigger the volume envelope."));
            EditorGUILayout.PropertyField(retriggerEventModulatorsOnLegatoProp, new GUIContent("Retrigger Event Mods", "When retriggering in a legato mode, whether to re-evaluate event modulators for pitch/volume."));
            EditorGUI.indentLevel--;	
		}

		EditorGUILayout.PropertyField(syncClipPositionToScheduledTimeProp, new GUIContent("Sync clip start", "Start clips with an offset if they were scheduled to play in the past.\n\n" +
                                                                                          "Useful for syncing sounds across multiplayer sessions, or simulated voice virtualization.\n\n" +
                                                                                          "NOTE: Will only be accurate with sounds with unaltered pitch at 1.0"));
		EditorGUI.indentLevel--;
		EditorGUILayout.LabelField(new GUIContent("Per-Play Randomizations:", "These are re-rolled on every Play call"), EditorStyles.boldLabel);
        EditorGUI.indentLevel++;

		CLATREditorTools.PercentageSlider(new GUIContent("Volume (%)",
                                            "Random amount of volume scaling that will be applied on each Play."),
		                                  randomVolumeProp);
		
		CLATREditorTools.PercentageSlider(new GUIContent("Pitch (%)",
		                                                "Random amount of pitch scaling that will be applied on each Play."),
		                                                randomPitchProp);
		CLATREditorTools.PercentageSlider(new GUIContent("Reverse (%)",
		                                                "The percentage chance that playback will be run backwards."),
		                                                reverseChanceProp);      

		if (syncClipPositionToScheduledTimeProp.boolValue == false)
		{
			CLATREditorTools.MinMaxPercentageSlider(new GUIContent("Start Position",
                                                               "The range of times in the audio file that playback can randomly start from. \n\n"
                                                               + "0% is the start of the file, 100% is the end of the file."),
                                                minStartPositionProp, maxStartPositionProp);	
		}

		EditorGUILayout.LabelField(new GUIContent("Start Delay (sec):", "Amount of time to delay playing the sound. \n\n" +
		                                          "This is useful for staggering multiple sounds that trigger at once, or providing timing variation."));
		EditorGUI.indentLevel++;

		EditorGUILayout.PropertyField(minStartDelayProp, new GUIContent("Min:", "The shortest possible time to wait before playing the sound."));
		EditorGUILayout.PropertyField(maxStartDelayProp, new GUIContent("Max:", "The longest possible time to wait before playing the sound."));
  
		EditorGUI.indentLevel--;
		EditorGUI.indentLevel--;
		EditorGUILayout.LabelField("Volume Envelope (optional):",EditorStyles.boldLabel);
        EditorGUI.indentLevel++;
        EditorGUILayout.PropertyField(volumeEnvelopeProp, new GUIContent("Audio Envelope", "(Optional) Assign a volume envelope that will trigger at the same time as the sampler."));
		EditorGUILayout.PropertyField(envelopeStopsSamplerProp, new GUIContent("Env Stops Sampler", "When the envelope stops, the sampler will be automatically stopped.\n\n" +
																			   "Turn this off if your envelope could start and stop but the underlying AudioSource should keep playing."));
		EditorGUILayout.Space();      

		serializedObject.ApplyModifiedProperties();

		EditorGUI.indentLevel = startingIndent;
    }
}
