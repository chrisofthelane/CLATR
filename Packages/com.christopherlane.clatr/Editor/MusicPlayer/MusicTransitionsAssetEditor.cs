// CLATR - CL Audio Tools for Unity
// Copyright (c) 2018-2026 Christopher Lane
// Licensed under the MIT License. See LICENSE at the repository root.

using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEditor;
using CLATR;

/// <summary>Custom Inspector for <see cref="MusicTransitionsAsset"/>.</summary>
[CustomEditor(typeof(MusicTransitionsAsset))]
public class MusicTransitionsAssetEditor : Editor
{
	SerializedProperty cycleModeProp;
	SerializedProperty startTransitionClipsProp;
	SerializedProperty stopTransitionClipsProp;
	SerializedProperty fadeUpTransitionClipsProp;
	SerializedProperty fadeDownTransitionClipsProp;
      
	void OnEnable()
	{
		cycleModeProp = serializedObject.FindProperty("cycleMode");
		startTransitionClipsProp = serializedObject.FindProperty("startTransitionClips");
		stopTransitionClipsProp = serializedObject.FindProperty("stopTransitionClips");
		fadeUpTransitionClipsProp = serializedObject.FindProperty("fadeUpTransitionClips");
		fadeDownTransitionClipsProp = serializedObject.FindProperty("fadeDownTransitionClips");
	}

	/// <inheritdoc/>
	public override void OnInspectorGUI()
	{
		serializedObject.Update();
		EditorGUILayout.Space();
        
		EditorGUILayout.Space();

		ShowTransitionsArray(startTransitionClipsProp, new GUIContent("Start Transitions"), CLATREditorTools.MiniButtonRight);
		ShowTransitionsArray(stopTransitionClipsProp, new GUIContent("Stop Transitions"), CLATREditorTools.MiniButtonRight);
		ShowTransitionsArray(fadeUpTransitionClipsProp, new GUIContent("FadeUp Transitions"), CLATREditorTools.MiniButtonRight);
		ShowTransitionsArray(fadeDownTransitionClipsProp, new GUIContent("FadeDown Transitions"), CLATREditorTools.MiniButtonRight);

		EditorGUILayout.Space();
        if (MultipleClipsUsed())
		{
			EditorGUILayout.PropertyField(cycleModeProp, new GUIContent("Clip Cycle Mode", "The strategy used to move through the Samples array.\n\n" +
                                                                          "Cycle: Linear cycle. Good for set sequences.\n" +
                                                                          "Shuffle: Randomly uses all samples before repeating any.\n" +
                                                                    "Random: Pure random. Can have repeats."));	
		}
              
		serializedObject.ApplyModifiedProperties();
	}

    bool MultipleClipsUsed()
	{
		return (startTransitionClipsProp.arraySize > 1 || stopTransitionClipsProp.arraySize > 1 || fadeUpTransitionClipsProp.arraySize > 1 || fadeDownTransitionClipsProp.arraySize > 1);
	}

	void ShowTransitionsArray(SerializedProperty transitionProperty, GUIContent content, GUIStyle buttonStyle)   
	{
		
		EditorGUILayout.LabelField(content);
		EditorGUI.indentLevel++;
		int indexToRemove = -1;
		for (int i = 0; i < transitionProperty.arraySize; ++i)
		{
			EditorGUILayout.BeginHorizontal();
			EditorGUILayout.PropertyField(transitionProperty.GetArrayElementAtIndex(i), new GUIContent("Clip " + (i + 1) + ":"));
			if (GUILayout.Button("Remove", buttonStyle, GUILayout.Width(75)))
            {
				indexToRemove = i;
            }
            EditorGUILayout.EndHorizontal();
		}
		if (indexToRemove >= 0)
		{
			transitionProperty.DeleteArrayElementAtIndex(indexToRemove);
		}

		EditorGUILayout.BeginHorizontal();
		EditorGUILayout.LabelField("");
		if (GUILayout.Button("Add Clip", buttonStyle, GUILayout.Width(75)))
        {
			transitionProperty.arraySize += 1;
        }
		EditorGUILayout.EndHorizontal();

		EditorGUI.indentLevel--;
	}
}