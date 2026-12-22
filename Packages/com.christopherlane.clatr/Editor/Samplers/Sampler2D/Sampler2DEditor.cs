// CLATR - CL Audio Tools for Unity
// Copyright (c) 2018-2026 Christopher Lane
// Licensed under the MIT License. See LICENSE at the repository root.

using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEditor;
using CLATR;

/// <summary>Custom Inspector for <see cref="Sampler2D"/>.</summary>
[CustomEditor(typeof(Sampler2D))]
[CanEditMultipleObjects]
public class Sampler2DEditor : Editor
{
	SerializedProperty implementationNotesProp;
    SerializedProperty zoneMapsProp;
	SerializedProperty voicePoolProp;
	SerializedProperty playLocationProp;
    SerializedProperty overridePrefabSettingsProp;
	SerializedProperty ignoreXProp;
	SerializedProperty ignoreYProp;
	SerializedProperty xControllerProp;
	SerializedProperty yControllerProp;
	SerializedProperty xManualValueProp;
	SerializedProperty yManualValueProp;
	SerializedProperty volumeRangeProp;
	SerializedProperty pitchRangeProp;
	SerializedProperty manualVolumeProp;
	SerializedProperty manualPitchProp;
	SerializedProperty volumeSourceProp;
	SerializedProperty pitchSourceProp;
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
		zoneMapsProp = serializedObject.FindProperty("zoneMaps");
        voicePoolProp = serializedObject.FindProperty("voicePool");
		playLocationProp = serializedObject.FindProperty("playLocation");
        overridePrefabSettingsProp = serializedObject.FindProperty("overridePrefabSettings");
		ignoreXProp = serializedObject.FindProperty("ignoreX");
		ignoreYProp = serializedObject.FindProperty("ignoreY");
		xControllerProp = serializedObject.FindProperty("xController");
		yControllerProp = serializedObject.FindProperty("yController");
		xManualValueProp = serializedObject.FindProperty("xManualValue");
		yManualValueProp = serializedObject.FindProperty("yManualValue");
		volumeRangeProp = serializedObject.FindProperty("volumeRange");
		pitchRangeProp = serializedObject.FindProperty("pitchRange");
		manualVolumeProp = serializedObject.FindProperty("manualVolume");
		manualPitchProp = serializedObject.FindProperty("manualPitch");
		volumeSourceProp = serializedObject.FindProperty("volumeSource");
		pitchSourceProp = serializedObject.FindProperty("pitchSource");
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
		Sampler2D mySampler = (Sampler2D)target;

        serializedObject.Update();
        EditorGUILayout.Space();

        if (serializedObject.isEditingMultipleObjects)
        {
            CLATREditorTools.WarningText("Caution: Changing Multiple Objects");
        }
        
		EditorGUILayout.PropertyField(implementationNotesProp, new GUIContent("Implementation Notes:", "Optional area to leave comments about how this component is being used.\n\nThis can be especially helpful in modular systems where component usage is flexible."));
        EditorGUILayout.Space();

		CLATREditorTools.ShowArray(zoneMapsProp, "Zone Maps", "Map");
        
        EditorGUILayout.PropertyField(voicePoolProp, new GUIContent("Voice Pool", "Reference to a voice pool to play these sounds with."));
		EditorGUILayout.PropertyField(playLocationProp, new GUIContent("Play Location", "Where to play the voice in 3D space"));

		EditorGUILayout.Space();
		EditorGUILayout.LabelField("X/Y Control settings:");
		EditorGUI.indentLevel++;
        
		EditorGUILayout.PropertyField(ignoreXProp);
		EditorGUILayout.PropertyField(ignoreYProp);

		if (ignoreXProp.boolValue == false)
		{
			EditorGUILayout.PropertyField(xControllerProp);
			if (xControllerProp.enumValueIndex == (int)Sampler2D.ControlSource.Manual)
            {
                EditorGUILayout.PropertyField(xManualValueProp);
            }      	
		}

		if (ignoreYProp.boolValue == false)
        {
            EditorGUILayout.PropertyField(yControllerProp); 
			if (yControllerProp.enumValueIndex == (int)Sampler2D.ControlSource.Manual)
			{
				EditorGUILayout.PropertyField(yManualValueProp);	
			}         
        }

		if (xControllerProp.enumValueIndex == (int)Sampler2D.ControlSource.FromVolume ||
            yControllerProp.enumValueIndex == (int)Sampler2D.ControlSource.FromVolume)
        {
            EditorGUILayout.PropertyField(volumeRangeProp);
        }

		if (xControllerProp.enumValueIndex == (int)Sampler2D.ControlSource.FromPitch ||
		    yControllerProp.enumValueIndex == (int)Sampler2D.ControlSource.FromPitch)
		{
			EditorGUILayout.PropertyField(pitchRangeProp);	
		}
              
		EditorGUI.indentLevel--;
		EditorGUILayout.Space();
		EditorGUILayout.LabelField("Volume/Pitch Control:");
		EditorGUI.indentLevel++;

		EditorGUILayout.PropertyField(volumeSourceProp);

		if (volumeSourceProp.enumValueIndex == (int)Sampler2D.ControlSource.Manual)
		{
			EditorGUILayout.PropertyField(manualVolumeProp);	
		}

		EditorGUILayout.PropertyField(pitchSourceProp);

		if (pitchSourceProp.enumValueIndex == (int)Sampler2D.ControlSource.Manual)
        {
			EditorGUILayout.PropertyField(manualPitchProp);
        }
  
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
