// CLATR - CL Audio Tools for Unity
// Copyright (c) 2018-2026 Christopher Lane
// Licensed under the MIT License. See LICENSE at the repository root.

using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEditor;
using CLATR;

/// <summary>Custom Inspector for <see cref="MusicPlaylistPlayer"/>.</summary>
[CustomEditor(typeof(MusicPlaylistPlayer))]
public class MusicPlaylistPlayerEditor : Editor
{
	SerializedProperty implementationNotesProp;
	SerializedProperty playlistProp;
	SerializedProperty playbackDeckPrefabProp;
	SerializedProperty trackSelectionModeProp;
	SerializedProperty intensityDestinationProp;
	SerializedProperty intensityIntVariableProp;
	SerializedProperty intensityFloatVariableProp;
	SerializedProperty currentTagToPlayProp;
	SerializedProperty trackEndBehaviorProp;
	SerializedProperty changeLookaheadTimeProp;
    SerializedProperty volumeProp;
	SerializedProperty currentEntryNameProp;
    SerializedProperty currentlyPlayingLayersProp;
	SerializedProperty playRequestsImmediatelyProp;
    SerializedProperty playOnAwakeProp;
	SerializedProperty playlistEntryNamesProp;
	SerializedProperty logPlaylistRequestsProp;

	int manualPlaylistIndex = 0;
	string[] playlistEntryClipNames;

    void OnEnable()
    {
		implementationNotesProp = serializedObject.FindProperty("implementationNotes");
        playlistProp = serializedObject.FindProperty("playlist");
		playbackDeckPrefabProp = serializedObject.FindProperty("playbackDeckPrefab");
		trackSelectionModeProp = serializedObject.FindProperty("trackSelectionMode");
		intensityDestinationProp = serializedObject.FindProperty("intensityDestination");
		intensityFloatVariableProp = serializedObject.FindProperty("intensityFloatVariable");
		intensityIntVariableProp = serializedObject.FindProperty("intensityIntVariable");
		trackEndBehaviorProp = serializedObject.FindProperty("trackEndBehavior");
		currentTagToPlayProp = serializedObject.FindProperty("requestedTagToPlay");
		changeLookaheadTimeProp = serializedObject.FindProperty("changeLookaheadTime");      
        volumeProp = serializedObject.FindProperty("volume");      
		currentEntryNameProp = serializedObject.FindProperty("currentEntryName");
		playRequestsImmediatelyProp = serializedObject.FindProperty("playRequestsImmediately");
        playOnAwakeProp = serializedObject.FindProperty("playOnAwake");
		playlistEntryNamesProp = serializedObject.FindProperty("playlistEntryNames");
		logPlaylistRequestsProp = serializedObject.FindProperty("logPlaylistRequests");
    }

    /// <inheritdoc/>
    public override void OnInspectorGUI()
    {
        serializedObject.Update();
        EditorGUILayout.Space();

		MusicPlaylistPlayer myPlayer = (MusicPlaylistPlayer)target;
        
        if (serializedObject.isEditingMultipleObjects)
        {
            CLATREditorTools.WarningText("Caution: Changing Multiple Objects");
        }

		EditorGUILayout.PropertyField(implementationNotesProp, new GUIContent("Implementation Notes:", "Optional area to leave comments about how this component is being used.\n\nThis can be especially helpful in modular systems where component usage is flexible."));
        EditorGUILayout.Space();

        EditorGUI.indentLevel++;

        EditorGUILayout.PropertyField(playlistProp, new GUIContent("Music Playlist Asset"));
		EditorGUILayout.PropertyField(playbackDeckPrefabProp, new GUIContent("Playback Deck Prefab", "Reference to a prefab containing a working Sampler, to be used for playing music channels. \n\n" +
                                                                                "A generic prefab for this is included in the CLATR prefabs folder. An example customization here would be setting output mixer groups for submixing."));
        
		EditorGUILayout.PropertyField(playRequestsImmediatelyProp, new GUIContent("Play Requests Immediately", "Rather than wait for the current playlist entry to end, process play requests to start immediately (at their requested scheduled time)."));
        EditorGUILayout.PropertyField(playOnAwakeProp, new GUIContent("Play On Awake"));
        
        EditorGUILayout.PropertyField(volumeProp, new GUIContent("Master Volume"));

		EditorGUILayout.PropertyField(intensityDestinationProp, new GUIContent("Intensity Destination"));
		EditorGUI.indentLevel++;

		switch (intensityDestinationProp.enumValueIndex)
		{
			case (int)MusicPlaylistPlayer.IntensityDestination.IntVariable:
				EditorGUILayout.PropertyField(intensityIntVariableProp, new GUIContent("Int Variable", "The pluggable int variable to send incoming intensity messages to."));
				break;
			case (int)MusicPlaylistPlayer.IntensityDestination.FloatVariable:
				EditorGUILayout.PropertyField(intensityFloatVariableProp, new GUIContent("Float Variable", "The pluggable float variable to send incoming intensity messages to."));
				break;
			default:
				break;
		}
		EditorGUI.indentLevel--;

		EditorGUILayout.PropertyField(changeLookaheadTimeProp, new GUIContent("Change Lookahead Time", "The amount of time before a clip ends to evaluate what clip to play next."));
              
        EditorGUILayout.PropertyField(trackSelectionModeProp, new GUIContent("Track Selection Mode"));



		EditorGUI.indentLevel++;
		switch(trackSelectionModeProp.enumValueIndex)
		{
			case (int)MusicPlaylistPlayer.TrackSelectionMode.Tag:
				EditorGUILayout.PropertyField(currentTagToPlayProp, new GUIContent("Current Tag To Play"));
				break;
			case (int)MusicPlaylistPlayer.TrackSelectionMode.PlaylistCycleMode:            
				break;
			case (int)MusicPlaylistPlayer.TrackSelectionMode.Manual:
				//manualPlaylistIndex = EditorGUILayout.IntSlider(new GUIContent("Playlist Index", "The entry in the playlist to play when in manual mode."), manualPlaylistIndex, 0, myPlayer.GetNumberOfPlaylistEntries());
				//myPlayer.ManualPlaylistIndex = manualPlaylistIndex;

				playlistEntryClipNames = new string[myPlayer.GetNumberOfPlaylistEntries()];
				for (int i = 0; i < myPlayer.GetNumberOfPlaylistEntries(); ++i)
                {
					playlistEntryClipNames[i] = playlistEntryNamesProp.GetArrayElementAtIndex(i).stringValue;
                }

				manualPlaylistIndex = myPlayer.ManualPlaylistIndex;
				manualPlaylistIndex = EditorGUILayout.Popup("Playlist Entry", manualPlaylistIndex, playlistEntryClipNames);
				myPlayer.ManualPlaylistIndex = manualPlaylistIndex;

				break;
		}
		EditorGUI.indentLevel--;
		      
		EditorGUILayout.PropertyField(trackEndBehaviorProp, new GUIContent("Track Progression Mode"));

		EditorGUILayout.PropertyField(logPlaylistRequestsProp,
			new GUIContent("Log Playlist Requests", tooltip: "Whether to publish playlist changes to the Debug.Log."));
		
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
            myPlayer.StopAll();
        }
		if (GUILayout.Button("Reset"))
        {
			myPlayer.ResetPlaylist();
        }
        EditorGUILayout.EndHorizontal();
        EditorGUI.EndDisabledGroup();

		EditorGUILayout.LabelField("Currently Playing clip:" + currentEntryNameProp.stringValue);
              
        EditorGUI.indentLevel--;
        
        serializedObject.ApplyModifiedProperties();
    }
}
