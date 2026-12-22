// CLATR - CL Audio Tools for Unity
// Copyright (c) 2018-2026 Christopher Lane
// Licensed under the MIT License. See LICENSE at the repository root.

using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEditor;
using CLATR;

/// <summary>Draws <see cref="RangedAHDSREnvelopeData"/> fields in the Inspector.</summary>
[CustomPropertyDrawer(typeof(RangedAHDSREnvelopeData))]
public class RangedAHDSREnvelopeDataDrawer : PropertyDrawer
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
		SerializedProperty AHDSREnvelopeDataProp = FindEnvelopeDataProperty(property);
		if (AHDSREnvelopeDataProp == null)
		{
			EditorGUI.HelpBox(currentRect, "No AHDSREnvelopeData named 'envelopeData' found next to this ranged envelope.", MessageType.Warning);
			MoveToNextLine();
			EditorGUI.indentLevel = startingIndent;
			EditorGUI.EndProperty();
			numberOfPropertyLines = lineNumber;
			return;
		}


		EditorGUI.PropertyField(currentRect, AHDSREnvelopeDataProp.FindPropertyRelative("startMode"), new GUIContent("Start Mode", "Method used when new Envelope starts are requested:\n\n" +
                                                                    "Catch: Move from current envelope value towards the Attack value.\n\n" +
                                                                    "Legato: Stay at the current sustain value during overlapping notes.\n\n" +
                                                                    "Retrigger: Always jump to silence and start the Attack phase from scratch."));

		MoveToNextLine();
		EditorGUI.PropertyField(currentRect, property.FindPropertyRelative("rangeSelectionMode"), new GUIContent("Range Selection Mode", "Whether to use random value between min and max, or choose a value based on a RangeValue float.\n\n" +
                                                                             "Choosing by RangeValue float is a 0-1 normalized float, which picks between min and max as if between 0 and 1.\n\n" +
                                                                            "An example is a low intensity sound might have a slow attack envelope, but when it is high intensity needs a sharp one."));

		if (property.FindPropertyRelative("rangeSelectionMode").enumValueIndex == (int)RangedAHDSREnvelopeData.RangeSelectionMode.RangePosition)
        {
            EditorGUI.indentLevel++;
            
			MoveToNextLine();
			EditorGUI.PropertyField(currentRect, property.FindPropertyRelative("rangePosition"), new GUIContent("Range Position", "The float to use to select between min and max. Will be clamped to 0-1."));
			MoveToNextLine();
			MoveToNextLine();
            EditorGUI.PropertyField(currentRect, property.FindPropertyRelative("invertPeak"), new GUIContent("Invert Peak", "Whether to invert the min/max values when using a RangeValue float"));
			MoveToNextLine();
			EditorGUI.PropertyField(currentRect, property.FindPropertyRelative("invertAttack"), new GUIContent("Invert Attack", "Whether to invert the min/max values when using a RangeValue float"));
			MoveToNextLine();
			EditorGUI.PropertyField(currentRect, property.FindPropertyRelative("invertHold"), new GUIContent("Invert Hold", "Whether to invert the min/max values when using a RangeValue float"));
			MoveToNextLine();
			EditorGUI.PropertyField(currentRect, property.FindPropertyRelative("invertDecay"), new GUIContent("Invert Decay", "Whether to invert the min/max values when using a RangeValue float"));
			MoveToNextLine();
			EditorGUI.PropertyField(currentRect, property.FindPropertyRelative("invertSustain"), new GUIContent("Invert Sustain", "Whether to invert the min/max values when using a RangeValue float"));
			MoveToNextLine();
			EditorGUI.PropertyField(currentRect, property.FindPropertyRelative("invertRelease"), new GUIContent("Invert Release", "Whether to invert the min/max values when using a RangeValue float"));
			MoveToNextLine();
			EditorGUI.indentLevel--;
        }

		MoveToNextLine();      
		EditorGUI.LabelField(currentRect, "Variable Ranges:");
        EditorGUI.indentLevel++;
        
		MoveToNextLine();
		MinMaxRangedSlider(new GUIContent("Peak", "The high value of the envelope that attack will reach."), property.FindPropertyRelative("peakMin"), property.FindPropertyRelative("peakMax"),
		                   0.0f, AHDSREnvelopeDataProp.FindPropertyRelative("peakMaxDisplay").floatValue,"F2");
		MoveToNextLine();
		MinMaxRangedSlider(new GUIContent("Attack (s)", "Time in seconds to go from silence to Peak."), 
		                   property.FindPropertyRelative("attackMin"), property.FindPropertyRelative("attackMax"), 
		                   0.0f, AHDSREnvelopeDataProp.FindPropertyRelative("attackMaxDisplay").floatValue,"F2", "s");
		MoveToNextLine();
		MinMaxRangedSlider(new GUIContent("Hold (s)", "Time in seconds to wait between reaching the peak and starting decay."),
		                   property.FindPropertyRelative("holdMin"), property.FindPropertyRelative("holdMax"),
		                   0.0f, AHDSREnvelopeDataProp.FindPropertyRelative("holdMaxDisplay").floatValue,"F2", "s");
		MoveToNextLine();
		MinMaxRangedSlider(new GUIContent("Decay (s)", "After Attack, the time in seconds to go to the sustain level"), 
		                   property.FindPropertyRelative("decayMin"), property.FindPropertyRelative("decayMax"), 
		                   0.0f, AHDSREnvelopeDataProp.FindPropertyRelative("decayMaxDisplay").floatValue, "F2", "s");
		MoveToNextLine();
		MinMaxPercentageSlider(new GUIContent("Sustain (%)", "The percentage of the peak value to sustain at while a sound is playing"), 
		                       property.FindPropertyRelative("sustainMin"), property.FindPropertyRelative("sustainMax"));
		MoveToNextLine();
		MinMaxRangedSlider(new GUIContent("Release (s)", "Time in seconds for a sound to reach silence when it is stopped."), 
		                   property.FindPropertyRelative("releaseMin"), property.FindPropertyRelative("releaseMax"), 
		                   0.0f, AHDSREnvelopeDataProp.FindPropertyRelative("releaseMaxDisplay").floatValue, "F2", "s");

		MoveToNextLine();
		MoveToNextLine();

		EditorGUI.LabelField(currentRect,"Custom Curves:");
		EditorGUI.indentLevel++;

		MoveToNextLine(1f, 1.5f);
		EditorGUI.CurveField(currentRect, AHDSREnvelopeDataProp.FindPropertyRelative("attackCurve"), Color.blue,
			new Rect(0, 0, 1f, 1f), new GUIContent("Attack", "The curve shape to interpolate attack values when in Curved mode"));
		MoveToNextLine(1f, 1.5f);
		EditorGUI.CurveField(currentRect, AHDSREnvelopeDataProp.FindPropertyRelative("decayCurve"), Color.blue,
			new Rect(0, 0, 1f, 1f), new GUIContent("Decay", "The curve shape to interpolate decay values when in Curved mode"));
		MoveToNextLine(1f, 1.5f);
		EditorGUI.CurveField(currentRect, AHDSREnvelopeDataProp.FindPropertyRelative("releaseCurve"), Color.blue,
			new Rect(0, 0, 1f, 1f), new GUIContent("Release", "The curve shape to interpolate release values when in Curved mode"));
		
		MoveToNextLine();
		MoveToNextLine();
		
		showCustomRanges = EditorGUI.Foldout(currentRect, showCustomRanges, new GUIContent("Edit Visible Ranges"));
        if (showCustomRanges)
        {
            EditorGUI.indentLevel++;
            MoveToNextLine();
			EditorGUI.PropertyField(currentRect, AHDSREnvelopeDataProp.FindPropertyRelative("peakMaxDisplay"), new GUIContent("Peak Max"));
            MoveToNextLine();
			EditorGUI.PropertyField(currentRect, AHDSREnvelopeDataProp.FindPropertyRelative("attackMaxDisplay"), new GUIContent("Attack Max (s)"));
            MoveToNextLine();
			EditorGUI.PropertyField(currentRect, AHDSREnvelopeDataProp.FindPropertyRelative("holdMaxDisplay"), new GUIContent("Hold Max (s)"));
            MoveToNextLine();
			EditorGUI.PropertyField(currentRect, AHDSREnvelopeDataProp.FindPropertyRelative("decayMaxDisplay"), new GUIContent("Decay Max (s)"));
            MoveToNextLine();
			EditorGUI.PropertyField(currentRect, AHDSREnvelopeDataProp.FindPropertyRelative("releaseMaxDisplay"), new GUIContent("Release Max (s)"));
            EditorGUI.indentLevel--;
        }
        
		MoveToNextLine(3);

		EditorGUI.indentLevel = startingIndent;
        EditorGUI.EndProperty();

		numberOfPropertyLines = lineNumber;
    }

    /// <summary>
    /// RangedAHDSREnvelopeData does not serialize its own base envelope; the base AHDSREnvelopeData lives next to it,
    /// as an "envelopeData" field on the same asset or component. Look there (and inside, for forward compatibility).
    /// </summary>
    static SerializedProperty FindEnvelopeDataProperty(SerializedProperty property)
    {
	    SerializedProperty nested = property.FindPropertyRelative("envelopeData");
	    if (nested != null) return nested;

	    string path = property.propertyPath;
	    int lastDot = path.LastIndexOf('.');
	    string siblingPath = lastDot >= 0 ? path.Substring(0, lastDot + 1) + "envelopeData" : "envelopeData";
	    return property.serializedObject.FindProperty(siblingPath);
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
       
	void MinMaxRangedSlider(GUIContent guiContent, SerializedProperty minProperty, SerializedProperty maxProperty, float minValue, float maxValue, string roundingString = "F2", string unit = "")
	{      
        float currentMin = minProperty.floatValue;
        float currentMax = maxProperty.floatValue;

        EditorGUI.BeginChangeCheck();

		EditorGUI.MinMaxSlider(currentRect, guiContent, ref currentMin, ref currentMax, minValue, maxValue);
        EditorGUI.indentLevel++;
		MoveToNextLine();
		EditorGUI.LabelField(currentRect,"  ", "Min: " + currentMin.ToString(roundingString) + unit + "  Max: " + currentMax.ToString(roundingString) + unit);
        EditorGUI.indentLevel--;

        if (EditorGUI.EndChangeCheck())
		{
			minProperty.floatValue = currentMin;
            maxProperty.floatValue = currentMax;	
		}
    }

	void MinMaxPercentageSlider(GUIContent guiContent, SerializedProperty minProperty, SerializedProperty maxProperty, float minValue = 0.0f, float maxValue = 1.0f, string roundingString = "F0")
    {
        float currentMin = minProperty.floatValue;
        float currentMax = maxProperty.floatValue;
        
        EditorGUI.BeginChangeCheck();

        EditorGUI.MinMaxSlider(currentRect, guiContent, ref currentMin, ref currentMax, minValue, maxValue);
        EditorGUI.indentLevel++;
        MoveToNextLine();
		EditorGUI.LabelField(currentRect,"  ", "Min: " + ((currentMin / (maxValue - minValue)) * 100).ToString(roundingString) + "%" + "  Max: " + ((currentMax / (maxValue - minValue)) * 100).ToString(roundingString) + "%");
        EditorGUI.indentLevel--;

        if (EditorGUI.EndChangeCheck())
		{
			minProperty.floatValue = currentMin;
            maxProperty.floatValue = currentMax;
		}
    }
}