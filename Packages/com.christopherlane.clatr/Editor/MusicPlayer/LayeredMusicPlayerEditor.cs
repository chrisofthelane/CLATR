// CLATR - CL Audio Tools for Unity
// Copyright (c) 2018-2026 Christopher Lane
// Licensed under the MIT License. See LICENSE at the repository root.

using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEditor;
using CLATR;

/// <summary>Custom Inspector for <see cref="LayeredMusicPlayer"/>.</summary>
[CustomEditor(typeof(LayeredMusicPlayer))]
public class LayeredMusicPlayerEditor : Editor
{
	SerializedProperty implementationNotesProp;
	SerializedProperty musicStackProp;
    SerializedProperty playbackChannelPrefabProp;
    SerializedProperty playbackChannelAmbiPrefabProp;
    SerializedProperty sharedTransitionsPlayerProp;
	SerializedProperty intensityProp;
	SerializedProperty volumeProp;
	SerializedProperty volumeGroupAProp;
	SerializedProperty volumeGroupBProp;
	SerializedProperty volumeGroupCProp;
	SerializedProperty volumeGroupDProp;
	SerializedProperty currentlyPlayingLayersProp;
	SerializedProperty playOnAwakeProp;

	void OnEnable()
	{
		implementationNotesProp = serializedObject.FindProperty("implementationNotes");
		musicStackProp = serializedObject.FindProperty("musicStack");
		playbackChannelPrefabProp = serializedObject.FindProperty("playbackChannelPrefab");
		playbackChannelAmbiPrefabProp = serializedObject.FindProperty("playbackChannelAmbiPrefab");
		sharedTransitionsPlayerProp = serializedObject.FindProperty("sharedTransitionsPlayer");
		intensityProp = serializedObject.FindProperty("intensity");
		volumeProp = serializedObject.FindProperty("volume");
		volumeGroupAProp = serializedObject.FindProperty("volumeGroupA");
		volumeGroupBProp = serializedObject.FindProperty("volumeGroupB");
		volumeGroupCProp = serializedObject.FindProperty("volumeGroupC");
		volumeGroupDProp = serializedObject.FindProperty("volumeGroupD");
		currentlyPlayingLayersProp = serializedObject.FindProperty("currentlyPlayingLayers");
		playOnAwakeProp = serializedObject.FindProperty("playOnAwake");
	}

	/// <inheritdoc/>
	public override void OnInspectorGUI()
    {
        serializedObject.Update();
        EditorGUILayout.Space();

		LayeredMusicPlayer myPlayer = (LayeredMusicPlayer)target;

        if (serializedObject.isEditingMultipleObjects)
        {
            CLATREditorTools.WarningText("Caution: Changing Multiple Objects");
        }
       
		EditorGUILayout.PropertyField(implementationNotesProp, new GUIContent("Implementation Notes:", "Optional area to leave comments about how this component is being used.\n\nThis can be especially helpful in modular systems where component usage is flexible."));
        EditorGUILayout.Space();

        EditorGUI.indentLevel++;
        
		EditorGUILayout.PropertyField(musicStackProp, new GUIContent("Layered Music Asset"));
		EditorGUILayout.PropertyField(playbackChannelPrefabProp, new GUIContent("Playback Channel Prefab", "Reference to a prefab containing a working Sampler, to be used for playing music channels. \n\n" +
		                                                                        "A generic prefab for this is included in the CLATR prefabs folder. An example customization here would be setting output mixer groups for submixing."));
		EditorGUILayout.PropertyField(playbackChannelAmbiPrefabProp, new GUIContent("Ambisonic Playback Channel Prefab", "Reference to a prefab for ambisonic music containing a working Sampler, to be used for playing music channels. If an audio clip is marked ambisonic, this prefab will be used. \n\n" +
			"A generic prefab for this is included in the CLATR prefabs folder. An example customization here would be setting output mixer groups for an ambisonic group, or adding additional ambisonic processing."));
		EditorGUILayout.PropertyField(sharedTransitionsPlayerProp, new GUIContent("Shared Transitions Player", "Reference to a game object with a Transitions Player. Used for triggering transitions that are shared across all layers.\n\n" +
		                                                                          "Useful for music that does not have specific layer-based transitions."));

		EditorGUILayout.PropertyField(playOnAwakeProp, new GUIContent("Play On Awake"));

		EditorGUI.BeginChangeCheck();
		EditorGUILayout.IntSlider(intensityProp, 0, 100, new GUIContent("Intensity"));
		EditorGUILayout.PropertyField(volumeProp, new GUIContent("Master Volume"));
		EditorGUILayout.PropertyField(volumeGroupAProp, new GUIContent("Volume Group A"));
		EditorGUILayout.PropertyField(volumeGroupBProp, new GUIContent("Volume Group B"));
		EditorGUILayout.PropertyField(volumeGroupCProp, new GUIContent("Volume Group C"));
		EditorGUILayout.PropertyField(volumeGroupDProp, new GUIContent("Volume Group D"));
		if (EditorGUI.EndChangeCheck())
		{
			//Commit the edits before calling into the player. UpdatePlayingChannels reads the
			//intensity field, which does not carry the new value until the properties are applied.
			serializedObject.ApplyModifiedProperties();

			myPlayer.UpdatePlayingChannels();
			myPlayer.SetVolume(volumeProp.floatValue);
			myPlayer.SetGroupVolume(LetteredGroup.A, volumeGroupAProp.floatValue);
			myPlayer.SetGroupVolume(LetteredGroup.B, volumeGroupBProp.floatValue);
			myPlayer.SetGroupVolume(LetteredGroup.C, volumeGroupCProp.floatValue);
			myPlayer.SetGroupVolume(LetteredGroup.D, volumeGroupDProp.floatValue);      
		}
       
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

		DrawCurrentlyPlayingLayers();

        EditorGUI.indentLevel--;


        serializedObject.ApplyModifiedProperties();
    }


    void DrawCurrentlyPlayingLayers()
    {
		EditorGUILayout.LabelField("Currently Playing Layers:");
		EditorGUI.indentLevel++;
		for (int i = 0; i < currentlyPlayingLayersProp.arraySize; ++i)
		{
			EditorGUILayout.LabelField(currentlyPlayingLayersProp.GetArrayElementAtIndex(i).stringValue);
		}
		EditorGUI.indentLevel--;
    }
}
