// CLATR - CL Audio Tools for Unity
// Copyright (c) 2018-2026 Christopher Lane
// Licensed under the MIT License. See LICENSE at the repository root.

using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEditor;
using CLATR;

/// <summary>Custom Inspector for <see cref="LayeredMusicAsset"/>.</summary>
[CustomEditor(typeof(LayeredMusicAsset))]
public class LayeredMusicAssetEditor : Editor
{
	SerializedProperty featureModeProp;
	SerializedProperty musicLayerAssignmentsProp;
	SerializedProperty simpleFadeTimeProp;
	SerializedProperty sharedTransitionsProp;

	void OnEnable()
	{
		featureModeProp = serializedObject.FindProperty("featureMode");
		musicLayerAssignmentsProp = serializedObject.FindProperty("musicLayerAssignments");
		simpleFadeTimeProp = serializedObject.FindProperty("simpleFadeTime");
		sharedTransitionsProp = serializedObject.FindProperty("sharedTransitions");
	}

	/// <inheritdoc/>
	public override void OnInspectorGUI()
    {        
        serializedObject.Update();
        EditorGUILayout.Space();     

		LayeredMusicAsset myAsset = (LayeredMusicAsset)target;

		EditorGUILayout.PropertyField(featureModeProp, new GUIContent("Feature Mode", "Simple: Reduced settings for simple implementations.\n\n Advanced: Full feature set with per-track transitions, fades, and delay options."));      
        EditorGUILayout.Space();

		if (featureModeProp.enumValueIndex == (int)FeatureMode.Simple)
        {
			EditorGUILayout.PropertyField(simpleFadeTimeProp, new GUIContent("Fade Time (s)", "The amount of time for layers to start/stop and fade in or out."));
			EditorGUILayout.Space();
        } 
		else
		{
			EditorGUILayout.PropertyField(sharedTransitionsProp, new GUIContent("Shared Transitions Asset", "The generic transitions to use when layers are set to use a shared transition group."));
		}


		DrawMusicLayers(myAsset);

		serializedObject.ApplyModifiedProperties();
    }
   
	void DrawMusicLayers(LayeredMusicAsset myAsset)
	{

		GUIStyle miniButton = CLATREditorTools.MiniButton;

        EditorGUILayout.LabelField("Music Layers:");

        int layerToRemove = -1;

        EditorGUI.indentLevel++;

        for (int i = 0; i < musicLayerAssignmentsProp.arraySize; ++i)
        {
			SerializedProperty layerAssignmentProp = musicLayerAssignmentsProp.GetArrayElementAtIndex(i); 
			SerializedProperty layerProp = layerAssignmentProp.FindPropertyRelative("musicLayer");

            EditorGUILayout.LabelField("", GUI.skin.horizontalSlider);

            EditorGUILayout.BeginHorizontal();
            string layerName = layerProp.FindPropertyRelative("name").stringValue;
            if (layerName == "") layerName = ("Layer " + (i + 1));
            layerProp.FindPropertyRelative("name").stringValue = EditorGUILayout.TextField(layerName);         
            
			if (musicLayerAssignmentsProp.arraySize > 1)
            {
                if (GUILayout.Button("Remove Layer", miniButton))
                {
                    layerToRemove = i;
                }
            }
            EditorGUILayout.EndHorizontal();
            EditorGUILayout.Space();

            EditorGUI.indentLevel++;

            EditorGUILayout.PropertyField(layerProp.FindPropertyRelative("audioClip"));
			
			EditorGUILayout.PropertyField(layerProp.FindPropertyRelative("layerVolume"), new GUIContent("Volume", "Volume of this layer"));
			
			EditorGUILayout.PropertyField(layerAssignmentProp.FindPropertyRelative("volumeGroup"), new GUIContent("Volume Group", "Group for volume submixing"));
			EditorGUILayout.PropertyField(layerProp.FindPropertyRelative("fadeStyle"),
				new GUIContent("Fade Style",
					"Whether to use an AudioRate component for fader control, or an update-rate modulation of the sampler volume. AudioRate is smoother but more costly, but may not work for ambisonic sounds or other special cases."));
            EditorGUILayout.PropertyField(layerProp.FindPropertyRelative("playMode"), new GUIContent("Playback Mode", "Playback mode:\n\n" +
                                                                                                    "Loop: Loops the audio file.\n\n" +
                                                                                                    "OneShot: Plays the file once."));
            SerializedProperty intensityRangesProp = layerProp.FindPropertyRelative("intensityRanges");

            EditorGUILayout.BeginHorizontal();
            EditorGUILayout.PrefixLabel("Intensity Ranges:");         

            if (GUILayout.Button(new GUIContent("-", "Remove an intensity range"), miniButton))
            {
                if (intensityRangesProp.arraySize > 0)
                    intensityRangesProp.arraySize--;
            }
            if (GUILayout.Button(new GUIContent("+", "Add an intensity range"), miniButton))
            {
                intensityRangesProp.arraySize++;
            }
            EditorGUILayout.EndHorizontal();

			EditorGUI.indentLevel++;

            for (int j = 0; j < intensityRangesProp.arraySize; ++j)
            {
                CLATREditorTools.MinMaxRangedIntSlider(new GUIContent("Range " + (j+1), "The range of intensity values that will trigger playing this layer."),
                                                       intensityRangesProp.GetArrayElementAtIndex(j).FindPropertyRelative("rangeMin"),
                                                       intensityRangesProp.GetArrayElementAtIndex(j).FindPropertyRelative("rangeMax"),
                                            0, 100);
            }

            //Volume over intensity curve
            if (intensityRangesProp.arraySize > 0) {
	            SerializedProperty doIntensityVolumeProp = layerProp.FindPropertyRelative("scaleVolumeOverIntensity");
	            EditorGUILayout.PropertyField(doIntensityVolumeProp,
		            new GUIContent("Volume via Intensity",
			            "Whether to scale the volume of this layer across a valid intensity range."));
	            if (doIntensityVolumeProp.boolValue == true) {
		            EditorGUILayout.CurveField(layerProp.FindPropertyRelative("intensityVolumeCurve"), Color.green,
			            new Rect(0, 0, 1f, 1f),
			            new GUIContent("Volume Curve",
				            "How to scale the volume of this layer over the given valid intensity range. Note, if multiple intensity ranges are present, the lowest valid one is used."),new GUILayoutOption[]{GUILayout.Height(20f)});
	            }
            }
            
	        EditorGUI.indentLevel--;
            
			if (featureModeProp.enumValueIndex == (int)FeatureMode.Advanced)
                {
                    EditorGUILayout.Space();
				    ShowAdvancedMusicLayerSettings(layerProp);
                }
            EditorGUI.indentLevel--;
            
        }
        EditorGUILayout.LabelField("", GUI.skin.horizontalSlider);
        EditorGUILayout.Space();


        if (GUILayout.Button("Add Layer"))
        {
	        //AddNewLayer writes to the asset directly, so commit any pending edits first and re-sync
	        //afterwards. Without the re-sync, ApplyModifiedProperties below reverts the new layer.
	        serializedObject.ApplyModifiedProperties();
	        Undo.RecordObject(myAsset, "Add Music Layer");
	        myAsset.AddNewLayer();
	        serializedObject.Update();
        }
        EditorGUI.indentLevel--;

        if (layerToRemove > -1)
        {
            musicLayerAssignmentsProp.DeleteArrayElementAtIndex(layerToRemove);
        }
	}

	void ShowAdvancedMusicLayerSettings(SerializedProperty layerProp)
	{
		EditorGUILayout.Space();
		EditorGUILayout.LabelField(new GUIContent("Layer Fade/Delays:", "Settings for this layer's fade and delayed start/stop times."));
		EditorGUI.indentLevel++;

		EditorGUILayout.PropertyField(layerProp.FindPropertyRelative("startFadeTime"), new GUIContent("Start Fade Time (s)", "Time in seconds to fade in the layer when it first starts.\n\n" +
                                                                                                "It can be useful to set this short for percussive layers, and longer for ambience layers."));      
        EditorGUILayout.PropertyField(layerProp.FindPropertyRelative("stopFadeTime"), new GUIContent("Stop Fade Time (s)", "Time in seconds to fade out the layer when it stops.\n\n" +
                                                                                                "It can be useful to set this short for percussive layers, and longer for ambience layers."));      
              
		EditorGUILayout.PropertyField(layerProp.FindPropertyRelative("fadeUpTime"), new GUIContent("Fade Up Time (s)", "Time in seconds to fade in the layer when it is playing and fades up from silence.\n\n" +
                                                                                                "It can be useful to set this short for percussive layers, and longer for ambience layers."));      
		EditorGUILayout.PropertyField(layerProp.FindPropertyRelative("fadeDownTime"), new GUIContent("Fade Down Time (s)", "Time in seconds to fade out the layer when it is playing and fades down to silence.\n\n" +
                                                                                                "It can be useful to set this short for percussive layers, and longer for ambience layers."));      

		EditorGUILayout.Space();
		EditorGUILayout.PropertyField(layerProp.FindPropertyRelative("startDelay"), new GUIContent("Start Delay (s)", "Time in seconds to wait before starting the fade-in when first playing.\n\n" +
                                                                                                "This is useful to allow transitions to play before the main layer starts."));      
		EditorGUILayout.PropertyField(layerProp.FindPropertyRelative("stopDelay"), new GUIContent("Stop Delay (s)", "Time in seconds to wait before starting the stopping fade-out.\n\n" +
                                                                                                 "This is useful to allow transitions to play before the main layer ends."));      
        

		EditorGUILayout.PropertyField(layerProp.FindPropertyRelative("fadeUpDelay"), new GUIContent("Fade Up Delay (s)", "Time in seconds to wait before starting the fade-up.\n\n" +
                                                                                                "This is useful to allow transitions to play before the main layer is heard."));      
		EditorGUILayout.PropertyField(layerProp.FindPropertyRelative("fadeDownDelay"), new GUIContent("Fade Down Delay (s)", "Time in seconds to wait before starting the fade-down.\n\n" +
                                                                                                 "This is useful to allow transitions to play without the main layer ending early."));      
        
		EditorGUI.indentLevel--;
		EditorGUILayout.Space();
		EditorGUILayout.LabelField(new GUIContent("Transitions:", "Transition settings for when this layer starts/stops or fades in/out."));
		EditorGUI.indentLevel++;
		SerializedProperty transitionSourceProp = layerProp.FindPropertyRelative("transitionSource");
		EditorGUILayout.PropertyField(transitionSourceProp, new GUIContent("Transition Source", "Whether to use generic, track specific, or no transitions"));
		if (transitionSourceProp.enumValueIndex == (int)TransitionSource.LayerSpecific)
		{
			EditorGUILayout.PropertyField(layerProp.FindPropertyRelative("transitionsData"), new GUIContent("Transitions Asset","Asset with data about what transitions to use for this layer."));      	
		}

		if (transitionSourceProp.enumValueIndex != (int)TransitionSource.None)
		{
			EditorGUILayout.Slider(layerProp.FindPropertyRelative("transitionsVolume"), 0.0f, 1.0f);
		}
		EditorGUI.indentLevel--;
	}

}


