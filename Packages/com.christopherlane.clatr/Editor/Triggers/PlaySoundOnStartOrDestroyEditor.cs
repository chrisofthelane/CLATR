// CLATR - CL Audio Tools for Unity
// Copyright (c) 2018-2026 Christopher Lane
// Licensed under the MIT License. See LICENSE at the repository root.

using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEditor;
using CLATR;

/// <summary>Custom Inspector for <see cref="PlaySoundOnStartOrDestroy"/>.</summary>
[CustomEditor(typeof(PlaySoundOnStartOrDestroy))]
[CanEditMultipleObjects]
public class PlaySoundOnStartOrDestroyEditor : Editor 
{
	SerializedProperty implementationNotesProp;
	SerializedProperty playBehaviorProp;
	SerializedProperty playLocationProp;
	SerializedProperty play2DProp;
	SerializedProperty playDelayProp;
	SerializedProperty audioClipProp;
	SerializedProperty volumeProp;
	SerializedProperty pitchProp;
	SerializedProperty stopBehaviorProp;
	SerializedProperty playTimeInSecondsProp;
	SerializedProperty voicePrefabProp;
	SerializedProperty otherTransformProp;
	SerializedProperty worldPositionToPlaySoundProp;
	SerializedProperty destroyVoiceAfterPlayingProp;
    
    void OnEnable()
    {
		implementationNotesProp = serializedObject.FindProperty("implementationNotes");
		playBehaviorProp = serializedObject.FindProperty("playBehavior");
		playLocationProp = serializedObject.FindProperty("playLocation");
		play2DProp = serializedObject.FindProperty("play2D");
		playDelayProp = serializedObject.FindProperty("playDelay");
		audioClipProp = serializedObject.FindProperty("audioClip");
		volumeProp = serializedObject.FindProperty("volume");
		pitchProp = serializedObject.FindProperty("pitch");
		stopBehaviorProp = serializedObject.FindProperty("stopBehavior");
		playTimeInSecondsProp = serializedObject.FindProperty("playTimeInSeconds");
		voicePrefabProp = serializedObject.FindProperty("voicePrefab");
		otherTransformProp = serializedObject.FindProperty("otherTransform");
		worldPositionToPlaySoundProp = serializedObject.FindProperty("worldPositionToPlaySound");
		destroyVoiceAfterPlayingProp = serializedObject.FindProperty("destroyVoiceAfterPlaying");
     }

	/// <inheritdoc/>
	public override void OnInspectorGUI()
    {
        serializedObject.Update();
        EditorGUILayout.Space();
		int startingIndent = EditorGUI.indentLevel;

        if (serializedObject.isEditingMultipleObjects)
        {
            CLATREditorTools.WarningText("Caution: Changing Multiple Objects");
        }

		EditorGUILayout.PropertyField(implementationNotesProp, new GUIContent("Implementation Notes:", "Optional area to leave comments about how this component is being used.\n\nThis can be especially helpful in modular systems where component usage is flexible."));
        EditorGUILayout.Space();

		EditorGUILayout.PropertyField(playBehaviorProp, new GUIContent("Play Behavior", "Whether to play the sound when the object starts or is destroyed."));
		EditorGUILayout.PropertyField(audioClipProp, new GUIContent("AudioClip", "The audio clip to play."));
		EditorGUI.indentLevel++;
		EditorGUILayout.PropertyField(volumeProp, new GUIContent("Volume", "Volume scaling to the sound (in addition to any already present in the voice prefab)"));
		EditorGUILayout.PropertyField(pitchProp, new GUIContent("Pitch", "Pitch scaling to the sound (in addition to any already present in the voice prefab)"));
		EditorGUILayout.PropertyField(playDelayProp, new GUIContent("Play Delay (s)", "Optional number of seconds to delay starting playback."));
		EditorGUI.indentLevel--;

		EditorGUILayout.PropertyField(stopBehaviorProp, new GUIContent("Stop Behavior", "How to stop playing the sound.\n\n" +
		                                                               "Sound Done Playing: Stops when the player reports it is done playing.\n" +
		                                                               "Play Time in Seconds: Plays for a fixed time. Useful to end looping or generative sounds with an otherwise unfixed length."));

		EditorGUI.indentLevel++;
		if (stopBehaviorProp.enumValueIndex == (int)PlaySoundOnStartOrDestroy.StopBehavior.playTimeInSeconds)
        {
			EditorGUILayout.PropertyField(playTimeInSecondsProp, new GUIContent("Play Time (sec)", "How many seconds to play the sound."));
        }
		EditorGUI.indentLevel--;

		EditorGUILayout.PropertyField(voicePrefabProp, new GUIContent("Voice Prefab (opt)", "The voice prefab to instantiate. \n\n" + "This allows you to setup AudioSources or samplers with specific settings ahead of time.\n\n" + "" +
		                                                              "If no prefab is provided, an empty GameObject and default AudioSource will be instantiated"));

		EditorGUILayout.PropertyField(play2DProp, new GUIContent("Play 2D", "If you want to play the sound without any world-based positioning." +
																 "\n\n Will override voice prefab settings, unless using a CLATR Sampler on the voice."));

		EditorGUILayout.PropertyField(playLocationProp, new GUIContent("Play Location",
																	   "Where in the world to instantiate the voice that plays the sound."));
        EditorGUILayout.Space();

		EditorGUI.indentLevel++;
              
		if (playLocationProp.enumValueIndex == (int)PlaySoundOnStartOrDestroy.PlayLocation.otherObjectAttached ||
		    playLocationProp.enumValueIndex == (int)PlaySoundOnStartOrDestroy.PlayLocation.otherObjectPositionWhenPlayed)
        {
			EditorGUILayout.PropertyField(otherTransformProp, new GUIContent("Other Transform", "The Transform to attach the voice to, or whose position to play from."));
        }
		if (playLocationProp.enumValueIndex == (int)PlaySoundOnStartOrDestroy.PlayLocation.worldPosition)
		{
			EditorGUILayout.PropertyField(worldPositionToPlaySoundProp, new GUIContent("World Position", "World position where to play the sound"));
		}

		EditorGUI.indentLevel--;

		EditorGUILayout.PropertyField(destroyVoiceAfterPlayingProp, new GUIContent("Destroy after Playing", "Generally, this should be set to true. Will destroy the voice after it has played."));

        EditorGUI.indentLevel--;
  
        EditorGUILayout.Space();
		EditorGUI.indentLevel = startingIndent;
        serializedObject.ApplyModifiedProperties();      
    }
}
