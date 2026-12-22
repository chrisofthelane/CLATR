// CLATR - CL Audio Tools for Unity
// Copyright (c) 2018-2026 Christopher Lane
// Licensed under the MIT License. See LICENSE at the repository root.

using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEditor;
using CLATR;

/// <summary>Custom Inspector for <see cref="MusicPlaylistAsset"/>.</summary>
[CustomEditor(typeof(MusicPlaylistAsset))]
public class MusicPlaylistAssetEditor : Editor
{
    SerializedProperty playlistEntriesProp;
    SerializedProperty playlistVolumeProp;
    SerializedProperty playlistCycleModeProp;
    SerializedProperty scenarioTagProp;

	UnityEditorInternal.ReorderableList entryOrder;

    void OnEnable()
    {
		playlistEntriesProp = serializedObject.FindProperty("playlistEntries");
		playlistVolumeProp = serializedObject.FindProperty("playlistVolume");
		playlistCycleModeProp = serializedObject.FindProperty("playlistCycleMode");
		scenarioTagProp = serializedObject.FindProperty("scenarioTag");

		entryOrder = new UnityEditorInternal.ReorderableList(serializedObject, serializedObject.FindProperty("playlistEntries"));
		entryOrder.drawHeaderCallback = (Rect rect) =>
		{
			EditorGUI.LabelField(rect, "Reorder or Add/Remove Entries");
		};      
     }

    /// <inheritdoc/>
    public override void OnInspectorGUI()
    {
        serializedObject.Update();
        EditorGUILayout.Space();

		MusicPlaylistAsset myAsset = (MusicPlaylistAsset)target;
        
		EditorGUILayout.LabelField(new GUIContent("Playlist Settings", "Playlist-level settings"), EditorStyles.boldLabel);
		EditorGUI.indentLevel++;

		float volumeInDB = EditorGUILayout.Slider(new GUIContent("Playlist Volume (dB)", "Overall volume of the playlist when played"), CLMath.LinearToDecibel(playlistVolumeProp.floatValue), -60f, 0f);
		playlistVolumeProp.floatValue = CLMath.DecibelToLinear(volumeInDB);      

		EditorGUILayout.PropertyField(playlistCycleModeProp, new GUIContent("Cycle Mode", "How to progress through entries in the playlist."));
        EditorGUILayout.PropertyField(scenarioTagProp, new GUIContent("Scenario Tag", "Scenario tag for the playlist as a whole."));
		EditorGUI.indentLevel--;

		EditorGUILayout.LabelField("", GUI.skin.horizontalSlider);

		EditorGUILayout.LabelField(new GUIContent("Playlist Order", "Reorder, add, remove entries to the playlist"), EditorStyles.boldLabel);
		entryOrder.DoLayoutList();
        
		DrawPlaylistEntryArray(playlistEntriesProp, showDividers: true, showAddRemoveButtons: false);
  
        serializedObject.ApplyModifiedProperties();
    }   

	/// <summary>Draws a list of playlist entries, each with a numbered name heading.</summary>
	/// <param name="array">The playlistEntries array property.</param>
	/// <param name="showDividers">If true, draws a divider line above each entry.</param>
	/// <param name="showAddRemoveButtons">If true, draws a Remove button for each entry and an Add Entry button below.</param>
	public static void DrawPlaylistEntryArray(SerializedProperty array, bool showDividers = false, bool showAddRemoveButtons = true)
    {
        GUIStyle miniButton = CLATREditorTools.MiniButton;
        int layerToRemove = -1;

		EditorGUILayout.LabelField(new GUIContent(array.displayName, "Music details for each entry of this playlist."),EditorStyles.boldLabel);

        EditorGUI.indentLevel++;

        for (int i = 0; i < array.arraySize; ++i)
        {
            if (showDividers) EditorGUILayout.LabelField("", GUI.skin.horizontalSlider);
            EditorGUILayout.BeginHorizontal();

			EditorGUILayout.LabelField((i+1) + ") " + array.GetArrayElementAtIndex(i).FindPropertyRelative("entryName").stringValue);
            
			if (showAddRemoveButtons)
			{
				if (GUILayout.Button("Remove", miniButton))
                {
                    layerToRemove = i;
                }	
			}

            EditorGUILayout.EndHorizontal();

            EditorGUILayout.PropertyField(array.GetArrayElementAtIndex(i), GUIContent.none);
        }
        
		if (showAddRemoveButtons)
		{
			GUILayout.Space(7f);
			if (GUILayout.Button("Add Entry"))
            {
                array.arraySize += 1;
            }	
		}
              
		GUILayout.Space(7f);

        if (layerToRemove > -1)
        {
            array.DeleteArrayElementAtIndex(layerToRemove);
        }

        EditorGUI.indentLevel--;
    }
}


