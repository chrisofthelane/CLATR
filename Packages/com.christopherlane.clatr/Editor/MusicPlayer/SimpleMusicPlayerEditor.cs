// CLATR - CL Audio Tools for Unity
// Copyright (c) 2018-2026 Christopher Lane
// Licensed under the MIT License. See LICENSE at the repository root.

using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEditor;
using CLATR;

/// <summary>Custom Inspector for <see cref="SimpleMusicPlayer"/>.</summary>
[CustomEditor(typeof(SimpleMusicPlayer))]
public class SimpleMusicPlayerEditor : Editor
{
	SerializedProperty implementationNotesProp;
	SerializedProperty intensityProp;
	SerializedProperty intensityDestinationProp;
	SerializedProperty intensityIntVariableProp;
	SerializedProperty intensityFloatVariableProp;
	SerializedProperty loopProp;
	SerializedProperty masterVolumeProp;
	SerializedProperty audioClipProp;
    SerializedProperty playOnAwakeProp;
    SerializedProperty syncClipPositionToScheduledTimeProp;

    void OnEnable()
    {
		implementationNotesProp = serializedObject.FindProperty("implementationNotes");
		intensityProp = serializedObject.FindProperty("intensity");
        intensityDestinationProp = serializedObject.FindProperty("intensityDestination");
		intensityFloatVariableProp = serializedObject.FindProperty("intensityOutFloatVariable");
		intensityIntVariableProp = serializedObject.FindProperty("intensityOutIntVariable");
		loopProp = serializedObject.FindProperty("loop");      
		masterVolumeProp = serializedObject.FindProperty("masterVolume");      
		audioClipProp = serializedObject.FindProperty("audioClip");
        playOnAwakeProp = serializedObject.FindProperty("playOnAwake");
        syncClipPositionToScheduledTimeProp = serializedObject.FindProperty("syncClipPositionToScheduledTime");
    }

    /// <inheritdoc/>
    public override void OnInspectorGUI()
    {
		int startingIndent = EditorGUI.indentLevel;

        serializedObject.Update();
        EditorGUILayout.Space();

		SimpleMusicPlayer myPlayer = (SimpleMusicPlayer)target;
        
        if (serializedObject.isEditingMultipleObjects)
        {
            CLATREditorTools.WarningText("Caution: Changing Multiple Objects");
        }

		EditorGUILayout.PropertyField(implementationNotesProp, new GUIContent("Implementation Notes:", "Optional area to leave comments about how this component is being used.\n\nThis can be especially helpful in modular systems where component usage is flexible."));
        EditorGUILayout.Space();

        EditorGUI.indentLevel++;

		EditorGUILayout.PropertyField(audioClipProp, new GUIContent("AudioClip", "The audio clip to play."));

        EditorGUILayout.PropertyField(playOnAwakeProp, new GUIContent("Play On Awake"));

		EditorGUILayout.PropertyField(loopProp, new GUIContent("Loop", "Whether to loop the music clip"));

        EditorGUILayout.PropertyField(syncClipPositionToScheduledTimeProp, new GUIContent("Sync clip start", "Whether to play clips in the middle if they were scheduled in the past."));

        EditorGUILayout.PropertyField(masterVolumeProp, new GUIContent("Master Volume"));
        
		EditorGUILayout.PropertyField(intensityDestinationProp, new GUIContent("Intensity Destination"));
		EditorGUI.indentLevel++;
		switch (intensityDestinationProp.enumValueIndex)
		{
			case (int)SimpleMusicPlayer.IntensityDestination.IntVariable:
				EditorGUILayout.PropertyField(intensityIntVariableProp, new GUIContent("Int Variable", "The pluggable int variable to send incoming intensity messages to."));
				break;
			case (int)SimpleMusicPlayer.IntensityDestination.FloatVariable:
				EditorGUILayout.PropertyField(intensityFloatVariableProp, new GUIContent("Float Variable", "The pluggable float variable to send incoming intensity messages to."));
				break;
			default:
				break;
		}
		EditorGUI.indentLevel--;
        
        if (intensityDestinationProp.enumValueIndex != (int)SimpleMusicPlayer.IntensityDestination.None)
        {
            EditorGUILayout.PropertyField(intensityProp, new GUIContent("Intensity Source", "The current intensity value of this player."));
        }

		EditorGUI.indentLevel--;

        EditorGUILayout.Space();
        //Transport buttons drive the runtime player, which is only set up in Play Mode.
        if (!Application.isPlaying)
        {
        	EditorGUILayout.HelpBox("Enter Play Mode to use the transport controls.", MessageType.None);
        }
        EditorGUI.BeginDisabledGroup(!Application.isPlaying);
        EditorGUILayout.BeginHorizontal();

        if (GUILayout.Button("Play"))
        {
            myPlayer.Play();
        }
        if (GUILayout.Button("Stop"))
        {
            myPlayer.Stop();
        }

        EditorGUILayout.EndHorizontal();
        EditorGUI.EndDisabledGroup();
         
        EditorGUI.indentLevel--;
        
        serializedObject.ApplyModifiedProperties();

		EditorGUI.indentLevel = startingIndent;
    }
}
