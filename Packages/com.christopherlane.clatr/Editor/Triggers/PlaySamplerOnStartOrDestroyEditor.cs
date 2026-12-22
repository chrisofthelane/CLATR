// CLATR - CL Audio Tools for Unity
// Copyright (c) 2018-2026 Christopher Lane
// Licensed under the MIT License. See LICENSE at the repository root.

using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEditor;
using CLATR;

/// <summary>Custom Inspector for <see cref="PlaySamplerOnStartOrDestroy"/>.</summary>
[CustomEditor(typeof(PlaySamplerOnStartOrDestroy))]
[CanEditMultipleObjects]
public class PlaySamplerOnStartOrDestroyEditor : Editor 
{
	SerializedProperty implementationNotesProp;
	SerializedProperty samplerProp;
	SerializedProperty playBehaviorProp;
	SerializedProperty volumeProp;
    SerializedProperty pitchProp;
	SerializedProperty playDelayProp;
	SerializedProperty stopBehaviorProp;
	SerializedProperty playTimeInSecondsProp;

    void OnEnable()
    {
		implementationNotesProp = serializedObject.FindProperty("implementationNotes");
		samplerProp = serializedObject.FindProperty("sampler");    
		playBehaviorProp = serializedObject.FindProperty("playBehavior");
		volumeProp = serializedObject.FindProperty("volume");
        pitchProp = serializedObject.FindProperty("pitch");
		playDelayProp = serializedObject.FindProperty("playDelay");
		stopBehaviorProp = serializedObject.FindProperty("stopBehavior");
		playTimeInSecondsProp = serializedObject.FindProperty("playTimeInSeconds");
		  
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

		EditorGUILayout.PropertyField(samplerProp, new GUIContent("Sampler", "The sampler to trigger."));

		EditorGUILayout.PropertyField(playBehaviorProp, new GUIContent("Play Behavior", "Whether to play the sampler when the object starts or is destroyed."));

		EditorGUI.indentLevel++;
        EditorGUILayout.PropertyField(volumeProp, new GUIContent("Volume", "Volume scaling to the sound (in addition to any already present in the voice prefab)"));
        EditorGUILayout.PropertyField(pitchProp, new GUIContent("Pitch", "Pitch scaling to the sound (in addition to any already present in the voice prefab)"));
		EditorGUILayout.PropertyField(playDelayProp, new GUIContent("Play Delay (s)", "Optional number of seconds to delay starting playback."));
		EditorGUI.indentLevel--;

		EditorGUILayout.PropertyField(stopBehaviorProp, new GUIContent("Stop Behavior", "How to stop playing the sampler.\n\n" +
		                                                               "Sound Done Playing: Only sends a play message, so stops when the player is done playing.\n" +
		                                                               "Play Time in Seconds: Plays for a fixed time. Useful to end looping or generative sounds with an otherwise unfixed length."));

		EditorGUI.indentLevel++;
		if (stopBehaviorProp.enumValueIndex == (int)PlaySamplerOnStartOrDestroy.StopBehavior.playTimeInSeconds)
        {
			EditorGUILayout.PropertyField(playTimeInSecondsProp, new GUIContent("Play Time (sec)", "How many seconds to play the sound."));
        }
		EditorGUI.indentLevel--;
  
        EditorGUILayout.Space();
		EditorGUI.indentLevel = startingIndent;
        serializedObject.ApplyModifiedProperties();      
    }
}
