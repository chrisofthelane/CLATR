// CLATR - CL Audio Tools for Unity
// Copyright (c) 2018-2026 Christopher Lane
// Licensed under the MIT License. See LICENSE at the repository root.

using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEditor;
using CLATR;

/// <summary>Draws <see cref="AHDSREnvelopeData"/> fields in the Inspector.</summary>
[CustomPropertyDrawer(typeof(AHDSREnvelopeData))]
public class AHDSREnvelopeDataDrawer : PropertyDrawer
{
    bool showCustomRanges;
	float lineNumber;
    float yOffset;
	Rect currentRect;
	Rect startingPosition;
	float numberOfPropertyLines = 1f;
    
    /// <inheritdoc/>
    public override void OnGUI(Rect position, SerializedProperty property, GUIContent label)
    {
		lineNumber = 0f;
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
        EditorGUI.PropertyField(currentRect,property.FindPropertyRelative("startMode"), new GUIContent("Start Mode", "Method used when new Envelope starts are requested:\n\n" +
                                                                    "Catch: Move from current envelope value towards the Attack value.\n\n" +
                                                                    "Legato: Stay at the current sustain value during overlapping notes.\n\n" +
                                                                    "Retrigger: Always jump to silence and start the Attack phase from scratch."));            
		MoveToNextLine();
		EditorGUI.Slider(currentRect, property.FindPropertyRelative("peak"), 0.0f, property.FindPropertyRelative("peakMaxDisplay").floatValue, new GUIContent("Peak Value",
                                                      "The high value of the envelope that attack will reach. Essentially, the max volume."));
		MoveToNextLine();
		EditorGUI.Slider(currentRect, property.FindPropertyRelative("attack"), 0.0f, property.FindPropertyRelative("attackMaxDisplay").floatValue, new GUIContent("Attack (s)",
                                                                "Time in seconds to go from silence to Peak."));
		MoveToNextLine();
		EditorGUI.Slider(currentRect, property.FindPropertyRelative("hold"), 0.0f, property.FindPropertyRelative("holdMaxDisplay").floatValue, new GUIContent("Hold (s)",
                                                                "Time in seconds to wait between reaching peak and starting decay."));
		MoveToNextLine();
		EditorGUI.Slider(currentRect, property.FindPropertyRelative("decay"), 0.0f, property.FindPropertyRelative("decayMaxDisplay").floatValue, new GUIContent("Decay (s)",
                                                                "After Attack, the time in seconds to go to the sustain level"));		
		MoveToNextLine();
		EditorGUI.PropertyField(currentRect, property.FindPropertyRelative("sustain"), new GUIContent("Sustain (%)"
                                                                 , "The percentage of the peak value to sustain at while a sound is playing"));
		MoveToNextLine();
		EditorGUI.Slider(currentRect, property.FindPropertyRelative("release"), 0.0f, property.FindPropertyRelative("releaseMaxDisplay").floatValue, new GUIContent("Release (s)",
                                                                "Time in seconds for a sound to reach silence when it is stopped."));
		MoveToNextLine();
		MoveToNextLine();
		EditorGUI.LabelField(currentRect,"Custom Curves:");
		EditorGUI.indentLevel++;

		MoveToNextLine(1f, 1.5f);
		EditorGUI.CurveField(currentRect, property.FindPropertyRelative("attackCurve"), Color.blue,
			new Rect(0, 0, 1f, 1f), new GUIContent("Attack", "The curve shape to interpolate attack values when in Curved mode"));
		MoveToNextLine(1f, 1.5f);
		EditorGUI.CurveField(currentRect, property.FindPropertyRelative("decayCurve"), Color.blue,
			new Rect(0, 0, 1f, 1f), new GUIContent("Decay", "The curve shape to interpolate decay values when in Curved mode"));
		MoveToNextLine(1f, 1.5f);
		EditorGUI.CurveField(currentRect, property.FindPropertyRelative("releaseCurve"), Color.blue,
			new Rect(0, 0, 1f, 1f), new GUIContent("Release", "The curve shape to interpolate release values when in Curved mode"));
		
		MoveToNextLine();
		MoveToNextLine();
		
		showCustomRanges = EditorGUI.Foldout(currentRect, showCustomRanges, new GUIContent("Edit Visible Ranges"));
        if (showCustomRanges)
        {
            EditorGUI.indentLevel++;
			MoveToNextLine();
			EditorGUI.PropertyField(currentRect, property.FindPropertyRelative("peakMaxDisplay"), new GUIContent("Peak Max"));
			MoveToNextLine();
			EditorGUI.PropertyField(currentRect, property.FindPropertyRelative("attackMaxDisplay"), new GUIContent("Attack Max (s)"));
			MoveToNextLine();
			EditorGUI.PropertyField(currentRect, property.FindPropertyRelative("holdMaxDisplay"), new GUIContent("Hold Max (s)"));  
			MoveToNextLine();
			EditorGUI.PropertyField(currentRect, property.FindPropertyRelative("decayMaxDisplay"), new GUIContent("Decay Max (s)"));
			MoveToNextLine();
			EditorGUI.PropertyField(currentRect, property.FindPropertyRelative("releaseMaxDisplay"), new GUIContent("Release Max (s)"));
            EditorGUI.indentLevel--;
        }

		MoveToNextLine(3);
		EditorGUI.indentLevel = startingIndent;
        
        EditorGUI.EndProperty();

		numberOfPropertyLines = lineNumber;
    }

	/// <inheritdoc/>
	public override float GetPropertyHeight(SerializedProperty property, GUIContent label)
    {
		return ((EditorGUIUtility.singleLineHeight + EditorGUIUtility.standardVerticalSpacing) * numberOfPropertyLines);
    }

	void MoveToNextLine(float lineSize = 1, float heightMultiplier = 1f)
	{
		lineNumber += lineSize;
		yOffset = currentRect.y + currentRect.height + EditorGUIUtility.standardVerticalSpacing;
		currentRect = new Rect(startingPosition.x, yOffset, startingPosition.width, EditorGUIUtility.singleLineHeight * heightMultiplier);
	}
}
