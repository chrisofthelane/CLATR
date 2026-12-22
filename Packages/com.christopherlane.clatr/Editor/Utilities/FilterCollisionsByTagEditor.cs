// CLATR - CL Audio Tools for Unity
// Copyright (c) 2018-2026 Christopher Lane
// Licensed under the MIT License. See LICENSE at the repository root.

using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEditor;
using CLATR;

/// <summary>Custom Inspector for <see cref="FilterCollisionsByTag"/>.</summary>
[CustomEditor(typeof(FilterCollisionsByTag))]
[CanEditMultipleObjects]
public class FilterCollisionsByTagEditor : Editor
{
	SerializedProperty implementationNotesProp;
	SerializedProperty allowCollisionEnterProp;
	SerializedProperty allowCollisionExitProp;
	SerializedProperty allowCollisionStayProp;
    SerializedProperty allowedTagsProp;

	void OnEnable()
	{
		implementationNotesProp = serializedObject.FindProperty("implementationNotes");
		allowCollisionEnterProp = serializedObject.FindProperty("allowCollisionEnter");
		allowCollisionExitProp = serializedObject.FindProperty("allowCollisionExit");
		allowCollisionStayProp = serializedObject.FindProperty("allowCollisionStay");
		allowedTagsProp = serializedObject.FindProperty("allowedTags");
	}

	/// <inheritdoc/>
	public override void OnInspectorGUI()
	{
		GUIStyle miniButton = CLATREditorTools.MiniButton;

		serializedObject.Update();
		EditorGUILayout.Space();

		if (serializedObject.isEditingMultipleObjects)
		{
			CLATREditorTools.WarningText("Caution: Changing Multiple Objects");
		}

		CLATREditorTools.WarningText("Note: For use alongside CLATR components.");

		EditorGUILayout.PropertyField(implementationNotesProp, new GUIContent("Implementation Notes:", "Optional area to leave comments about how this component is being used.\n\nThis can be especially helpful in modular systems where component usage is flexible."));
        EditorGUILayout.Space();

		EditorGUILayout.PropertyField(allowCollisionEnterProp);
		EditorGUILayout.PropertyField(allowCollisionExitProp);
		EditorGUILayout.PropertyField(allowCollisionStayProp);

		EditorGUILayout.Space();
		EditorGUILayout.LabelField("Current Allowed Tags:");

		EditorGUI.indentLevel++;
		int indexToRemove = -1;

		for (int i = 0; i < allowedTagsProp.arraySize; ++i)
		{
			EditorGUILayout.BeginHorizontal();
			EditorGUILayout.LabelField("Tag: ", allowedTagsProp.GetArrayElementAtIndex(i).stringValue);

			if (GUILayout.Button(new GUIContent("Remove", "Remove this tag from the allowed list"),miniButton))
			{
				indexToRemove = i;
			}
			EditorGUILayout.EndHorizontal();
		}

		//Edit via the SerializedProperty so the change is undoable and marks the object dirty.
		if (indexToRemove >= 0)
		{
			allowedTagsProp.DeleteArrayElementAtIndex(indexToRemove);
		}

		EditorGUILayout.Space();

		EditorGUILayout.BeginHorizontal();
		GUILayout.FlexibleSpace();
		//The label must be a separate argument - a lone string binds to TagField(tag, options)
		//and would be consumed as the tag value, leaving the field unlabeled.
		string newTag = EditorGUILayout.TagField(new GUIContent("Add Tag:", "Choose a tag to add to the allow list"), string.Empty, GUILayout.Width(260));
		GUILayout.FlexibleSpace();
		EditorGUILayout.EndHorizontal();
		EditorGUILayout.Space();

		if (!string.IsNullOrEmpty(newTag) && !AllowedTagsContains(newTag))
		{
			allowedTagsProp.arraySize++;
			allowedTagsProp.GetArrayElementAtIndex(allowedTagsProp.arraySize - 1).stringValue = newTag;
		}

		EditorGUI.indentLevel--;

		serializedObject.ApplyModifiedProperties();
	}

	bool AllowedTagsContains(string tag)
	{
		for (int i = 0; i < allowedTagsProp.arraySize; ++i)
		{
			if (allowedTagsProp.GetArrayElementAtIndex(i).stringValue == tag) { return true; }
		}

		return false;
	}
}
