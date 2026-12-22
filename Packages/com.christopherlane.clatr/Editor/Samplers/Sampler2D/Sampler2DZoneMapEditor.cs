// CLATR - CL Audio Tools for Unity
// Copyright (c) 2018-2026 Christopher Lane
// Licensed under the MIT License. See LICENSE at the repository root.

using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEditor;
using CLATR;

/// <summary>Custom Inspector for <see cref="Sampler2DZoneMap"/>.</summary>
[CustomEditor(typeof(Sampler2DZoneMap))]
public class Sampler2DZoneMapEditor : Editor
{
	SerializedProperty zoneAssignmentsProp;
	//SerializedProperty showZoneDetailsProp;
   
	void OnEnable()
	{
		zoneAssignmentsProp = serializedObject.FindProperty("zoneAssignments");
		//showZoneDetailsProp = serializedObject.FindProperty("showZoneDetails");
	}

	/// <inheritdoc/>
	public override void OnInspectorGUI()
	{
		serializedObject.Update();

		EditorGUILayout.Space();

		Sampler2DZoneMap myZoneMap = (Sampler2DZoneMap)target;

		EditorGUILayout.BeginHorizontal();
		//Writes the asset directly - apply first, re-sync after, or the change is reverted.
		if (GUILayout.Button("Distribute over X"))
		{
			serializedObject.ApplyModifiedProperties();
			Undo.RecordObject(myZoneMap, "Distribute Zones Over X");
			myZoneMap.DistributeAcrossX();
			serializedObject.Update();
		}
		if (GUILayout.Button("Distribute over Y"))
        {
			serializedObject.ApplyModifiedProperties();
			Undo.RecordObject(myZoneMap, "Distribute Zones Over Y");
            myZoneMap.DistributeAcrossY();
			serializedObject.Update();
        }
		EditorGUILayout.EndHorizontal();

		DrawZoneAssignments();

		serializedObject.ApplyModifiedProperties();
	}

	void DrawZoneAssignments()
	{

		GUIStyle miniButton = CLATREditorTools.MiniButton;

        EditorGUILayout.LabelField("Zone Assignments:");

		int zoneToRemove = -1;

        EditorGUI.indentLevel++;

        
        for (int i = 0; i < zoneAssignmentsProp.arraySize; ++i)
        {
			SerializedProperty assignmentProp = zoneAssignmentsProp.GetArrayElementAtIndex(i);

            EditorGUILayout.LabelField("", GUI.skin.horizontalSlider);

            EditorGUILayout.BeginHorizontal();
            
			if (zoneAssignmentsProp.arraySize > 1)
            {
                if (GUILayout.Button("Remove Zone", miniButton))
                {
                    zoneToRemove = i;
                }
            }
            EditorGUILayout.EndHorizontal();
            EditorGUILayout.Space();

            EditorGUI.indentLevel++;

			SerializedProperty zoneProp = assignmentProp.FindPropertyRelative("zone");

			EditorGUILayout.PropertyField(zoneProp, new GUIContent("Zone " + (i + 1)), true);
            
			//TODO: Detail editing
            /*
			showZoneDetailsProp.boolValue = EditorGUILayout.Foldout(showZoneDetailsProp.boolValue, new GUIContent("Edit Zone Details"));
      
			if (showZoneDetailsProp.boolValue)
            {            
                EditorGUI.indentLevel++;
				EditorGUILayout.PropertyField(zoneProp, new GUIContent("detail"));
                EditorGUI.indentLevel--;
            }     
            */

			SerializedProperty rangeXProp = assignmentProp.FindPropertyRelative("rangeX");
            
            CLATREditorTools.MinMaxRangedIntSlider(new GUIContent("Range X ", "The range of X values that will trigger playing this zone."),
			                                       rangeXProp.FindPropertyRelative("rangeMin"),
			                                       rangeXProp.FindPropertyRelative("rangeMax"),
                                            0, 100);

			SerializedProperty rangeYProp = assignmentProp.FindPropertyRelative("rangeY");

            CLATREditorTools.MinMaxRangedIntSlider(new GUIContent("Range Y ", "The range of Y values that will trigger playing this zone."),
                                                   rangeYProp.FindPropertyRelative("rangeMin"),
                                                   rangeYProp.FindPropertyRelative("rangeMax"),
                                            0, 100);
            
            EditorGUI.indentLevel--;
            
        }
        
        EditorGUILayout.LabelField("", GUI.skin.horizontalSlider);
        EditorGUILayout.Space();


        if (GUILayout.Button("Add Zone"))
        {
		zoneAssignmentsProp.arraySize += 1;
        }
        EditorGUI.indentLevel--;

        if (zoneToRemove > -1)
        {
		zoneAssignmentsProp.DeleteArrayElementAtIndex(zoneToRemove);
        }
	}
}


