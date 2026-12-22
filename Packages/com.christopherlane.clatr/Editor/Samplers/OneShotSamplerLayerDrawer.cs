// CLATR - CL Audio Tools for Unity
// Copyright (c) 2018-2026 Christopher Lane
// Licensed under the MIT License. See LICENSE at the repository root.

using System.Collections;
using System.Collections.Generic;
using CLATR;
using UnityEngine;
using UnityEditor;

/// <summary>Draws <see cref="OneShotSamplerLayer"/> fields in the Inspector.</summary>
[CustomPropertyDrawer(typeof(OneShotSamplerLayer))]
public class OneShotSamplerLayerDrawer : PropertyDrawer
{
	bool showCustomRanges;
	float yOffset;
	Rect currentRect;
	Rect startingPosition;
	float numberOfPropertyLines = 8.5f;

    /// <inheritdoc/>
    public override void OnGUI(Rect position, SerializedProperty property, GUIContent label)
    {
	    yOffset = 0.0f;
	    startingPosition = position;
	    currentRect = position;
	    currentRect.height = EditorGUIUtility.singleLineHeight;
	    int startingIndent = EditorGUI.indentLevel;
		
        EditorGUI.BeginProperty(position, label, property);

		// Draw label
		
        EditorGUI.PrefixLabel(currentRect, GUIUtility.GetControlID(FocusType.Passive), label);
        EditorGUI.indentLevel++;
        
        MoveToNextLine();
        SerializedProperty layerNameProp = property.FindPropertyRelative("layerName");
		layerNameProp.stringValue = EditorGUI.TextField(currentRect, new GUIContent("Name: ", "Name of the layer, used only for informational purposes."), layerNameProp.stringValue);
		
        MoveToNextLine();
		SerializedProperty samplerZoneMapProp = property.FindPropertyRelative("zoneMap");
		EditorGUI.PropertyField(currentRect, samplerZoneMapProp, new GUIContent("Zone Map", "A reference to the Sampler Zone Map to use for this layer's sounds."));
		
		MoveToNextLine();
		SerializedProperty scaleVolumeWithIntensityProp = property.FindPropertyRelative("scaleVolumeWithIntensity");
		EditorGUI.PropertyField(currentRect, scaleVolumeWithIntensityProp,
			new GUIContent("Scale Vol by Intensity",
				"When enabled, volume scaling is shaped by the incoming intensity. This makes it possible for a layer to sneak in/out over a range of intensities."));

		if (scaleVolumeWithIntensityProp.boolValue == true)
		{
			EditorGUI.indentLevel++;
			MoveToNextLine();
			SerializedProperty intensityVolumeCurveProp = property.FindPropertyRelative("intensityVolumeCurve");
			EditorGUI.CurveField(currentRect, intensityVolumeCurveProp, Color.green, new Rect(0, 0, 100f, 1f), 
				new GUIContent("Intensity to Volume", "The relationship between intensity (x) and output volume (y) of this layer."));
			EditorGUI.indentLevel--;
		}
		
		MoveToNextLine();
		EditorGUI.LabelField(currentRect, new GUIContent("Per-Play Randomizations"));

		EditorGUI.indentLevel++;
		MoveToNextLine();
		SerializedProperty volumeVariationProp = property.FindPropertyRelative("volumeVariation");
		CLATREditorTools.DrawerPercentageSlider(currentRect, 
			new GUIContent("Volume Variation %", "Amount of Volume Randomization per event on this layer."),
			volumeVariationProp, 0f, 1f);

		MoveToNextLine();
		SerializedProperty minDelayProp = property.FindPropertyRelative("minDelay");
		SerializedProperty maxDelayProp = property.FindPropertyRelative("maxDelay");
		
		EditorGUI.PropertyField(currentRect, minDelayProp,
			new GUIContent("Min Delay (s)", "A randomized minimum amount of delay before starting playback"));
	    MoveToNextLine();
	    EditorGUI.PropertyField(currentRect, maxDelayProp,
		    new GUIContent("Max Delay (s)", "A randomized maximum amount of delay before starting playback"));
	    EditorGUI.indentLevel--;

	    // Set indent back to what it was
		EditorGUI.indentLevel = startingIndent;
		EditorGUI.EndProperty(); 
    }

    /// <inheritdoc/>
    public override float GetPropertyHeight(SerializedProperty property, GUIContent label)
    {
	    var totalNumPropertyLines = property.FindPropertyRelative("scaleVolumeWithIntensity").boolValue
		    ? numberOfPropertyLines + 1f
		    : numberOfPropertyLines;
	    return ((EditorGUIUtility.singleLineHeight + EditorGUIUtility.standardVerticalSpacing) * totalNumPropertyLines);
    }

    void MoveToNextLine(float heightMultiplier = 1f)
    {
	    yOffset = currentRect.y + currentRect.height + EditorGUIUtility.standardVerticalSpacing;
	    currentRect = new Rect(startingPosition.x, yOffset, startingPosition.width, EditorGUIUtility.singleLineHeight * heightMultiplier);
    }

}
