// CLATR - CL Audio Tools for Unity
// Copyright (c) 2018-2026 Christopher Lane
// Licensed under the MIT License. See LICENSE at the repository root.

using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEditor;
using CLATR;

/// <summary>Custom Inspector for <see cref="LayeredOneShotAsset"/>.</summary>
[CustomEditor(typeof(LayeredOneShotAsset))]
public class LayeredOneShotAssetEditor : Editor
{
	SerializedProperty layersProp;
	
	void OnEnable()
	{
		layersProp = serializedObject.FindProperty("layers");
	}

	/// <inheritdoc/>
	public override void OnInspectorGUI()
    {        
        serializedObject.Update();
        EditorGUILayout.Space();     

		LayeredOneShotAsset myAsset = (LayeredOneShotAsset)target;
		
        EditorGUILayout.Space();
        
		DrawOneShotLayers(myAsset);

		serializedObject.ApplyModifiedProperties();
    }
   
	void DrawOneShotLayers(LayeredOneShotAsset myAsset)
	{

		GUIStyle miniButton = CLATREditorTools.MiniButton;

        EditorGUILayout.LabelField("OneShot Layers:");

        int layerToRemove = -1;

        EditorGUI.indentLevel++;

        for (int i = 0; i < layersProp.arraySize; ++i)
        {
			SerializedProperty layerAssignmentProp = layersProp.GetArrayElementAtIndex(i);

			EditorGUILayout.LabelField("", GUI.skin.horizontalSlider);
			
			if (layersProp.arraySize > 0)
            {
                if (GUILayout.Button("Remove Layer", miniButton))
                {
                    layerToRemove = i;
                }
            }
			EditorGUILayout.PropertyField(layerAssignmentProp);
			
            EditorGUILayout.Space();
        }
        EditorGUILayout.LabelField("", GUI.skin.horizontalSlider);
        EditorGUILayout.Space();


        if (GUILayout.Button("Add Layer")) {
	        string newLayerName = "Layer " + (layersProp.arraySize + 1);

	        //AddNewLayer writes to the asset directly, so commit any pending edits first and re-sync
	        //afterwards. Without the re-sync, ApplyModifiedProperties below reverts the new layer.
	        serializedObject.ApplyModifiedProperties();
	        Undo.RecordObject(myAsset, "Add OneShot Layer");
	        myAsset.AddNewLayer(newLayerName);
	        serializedObject.Update();
        }
        EditorGUI.indentLevel--;

        if (layerToRemove > -1)
        {
            layersProp.DeleteArrayElementAtIndex(layerToRemove);
        }
	}
}


