// CLATR - CL Audio Tools for Unity
// Copyright (c) 2018-2026 Christopher Lane
// Licensed under the MIT License. See LICENSE at the repository root.

using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEditor;
using CLATR;

/// <summary>Custom Inspector for <see cref="RangedAHDSREnvelopeDataAsset"/>.</summary>
[CustomEditor(typeof(RangedAHDSREnvelopeDataAsset))]
public class RangedAHDSREnvelopeDataAssetEditor : Editor
{

    SerializedProperty implementationNotesProp;
    SerializedProperty envelopeDataProp;
    SerializedProperty rangedEnvelopeDataProp;
    SerializedProperty startModeProp;
    SerializedProperty rangeSelectionModeProp;
    SerializedProperty rangePositionProp;
    SerializedProperty invertPeakProp;
    SerializedProperty invertAttackProp;
    SerializedProperty invertHoldProp;
    SerializedProperty invertDecayProp;
    SerializedProperty invertSustainProp;
    SerializedProperty invertReleaseProp;
    SerializedProperty peakMinProp;
    SerializedProperty peakMaxProp;
    SerializedProperty peakMaxDisplayProp;
    SerializedProperty attackMinProp;
    SerializedProperty attackMaxProp;
    SerializedProperty attackMaxDisplayProp;
    SerializedProperty holdMinProp;
    SerializedProperty holdMaxProp;
    SerializedProperty holdMaxDisplayProp;
    SerializedProperty decayMinProp;
    SerializedProperty decayMaxProp;
    SerializedProperty decayMaxDisplayProp;
    SerializedProperty sustainMinProp;
    SerializedProperty sustainMaxProp;
    SerializedProperty releaseMinProp;
    SerializedProperty releaseMaxProp;
    SerializedProperty releaseMaxDisplayProp;
    SerializedProperty attackCurveProp;
    SerializedProperty decayCurveProp;
    SerializedProperty releaseCurveProp;

    private float curvesHeight = 30f;
    private bool showCustomRanges;

    void OnEnable()
    {
		implementationNotesProp = serializedObject.FindProperty("implementationNotes");
		envelopeDataProp = serializedObject.FindProperty("envelopeData");
		rangedEnvelopeDataProp = serializedObject.FindProperty("rangedAHDSREnvelopeData");
		startModeProp = envelopeDataProp.FindPropertyRelative("startMode");
		rangeSelectionModeProp = rangedEnvelopeDataProp.FindPropertyRelative("rangeSelectionMode");
		rangePositionProp = rangedEnvelopeDataProp.FindPropertyRelative("rangePosition");
		invertPeakProp = rangedEnvelopeDataProp.FindPropertyRelative("invertPeak");
		invertAttackProp = rangedEnvelopeDataProp.FindPropertyRelative("invertAttack");
		invertHoldProp = rangedEnvelopeDataProp.FindPropertyRelative("invertHold");
		invertDecayProp = rangedEnvelopeDataProp.FindPropertyRelative("invertDecay");
		invertSustainProp = rangedEnvelopeDataProp.FindPropertyRelative("invertSustain");
		invertReleaseProp = rangedEnvelopeDataProp.FindPropertyRelative("invertRelease");
		peakMinProp = rangedEnvelopeDataProp.FindPropertyRelative("peakMin");
		peakMaxProp = rangedEnvelopeDataProp.FindPropertyRelative("peakMax");
		peakMaxDisplayProp = envelopeDataProp.FindPropertyRelative("peakMaxDisplay");
		attackMinProp = rangedEnvelopeDataProp.FindPropertyRelative("attackMin");
		attackMaxProp = rangedEnvelopeDataProp.FindPropertyRelative("attackMax");
		attackMaxDisplayProp = envelopeDataProp.FindPropertyRelative("attackMaxDisplay");
		holdMinProp = rangedEnvelopeDataProp.FindPropertyRelative("holdMin");
		holdMaxProp = rangedEnvelopeDataProp.FindPropertyRelative("holdMax");
		holdMaxDisplayProp = envelopeDataProp.FindPropertyRelative("holdMaxDisplay");
		decayMinProp = rangedEnvelopeDataProp.FindPropertyRelative("decayMin");
		decayMaxProp = rangedEnvelopeDataProp.FindPropertyRelative("decayMax");
		decayMaxDisplayProp = envelopeDataProp.FindPropertyRelative("decayMaxDisplay");
		sustainMinProp = rangedEnvelopeDataProp.FindPropertyRelative("sustainMin");
		sustainMaxProp = rangedEnvelopeDataProp.FindPropertyRelative("sustainMax");
		releaseMinProp = rangedEnvelopeDataProp.FindPropertyRelative("releaseMin");
		releaseMaxProp = rangedEnvelopeDataProp.FindPropertyRelative("releaseMax");
		releaseMaxDisplayProp = envelopeDataProp.FindPropertyRelative("releaseMaxDisplay");
		attackCurveProp = envelopeDataProp.FindPropertyRelative("attackCurve");
		decayCurveProp = envelopeDataProp.FindPropertyRelative("decayCurve");
		releaseCurveProp = envelopeDataProp.FindPropertyRelative("releaseCurve");
    }

    /// <inheritdoc/>
    public override void OnInspectorGUI()
    {
        serializedObject.Update();
        EditorGUILayout.Space();

        if (serializedObject.isEditingMultipleObjects)
        {
            CLATREditorTools.WarningText("Caution: Changing Multiple Objects");
        }

		EditorGUILayout.PropertyField(implementationNotesProp, new GUIContent("Implementation Notes:", "Optional area to leave comments about how this component is being used.\n\nThis can be especially helpful in modular systems where component usage is flexible."));
		
		EditorGUILayout.Space();
		EditorGUILayout.PropertyField(startModeProp, new GUIContent("Start Mode", "Method used when new Envelope starts are requested:\n\n" +
			"Catch: Move from current envelope value towards the Attack value.\n\n" +
			"Legato: Stay at the current sustain value during overlapping notes.\n\n" +
			"Retrigger: Always jump to silence and start the Attack phase from scratch."));

		EditorGUILayout.PropertyField(rangeSelectionModeProp, new GUIContent("Range Selection Mode", "Whether to use random value between min and max, or choose a value based on a RangeValue float.\n\n" +
			"Choosing by RangeValue float is a 0-1 normalized float, which picks between min and max as if between 0 and 1.\n\n" +
			"An example is a low intensity sound might have a slow attack envelope, but when it is high intensity needs a sharp one."));

		if (rangeSelectionModeProp.enumValueIndex == (int)RangedAHDSREnvelopeData.RangeSelectionMode.RangePosition)
		{
			EditorGUI.indentLevel++;
			
			EditorGUILayout.PropertyField(rangePositionProp, new GUIContent("Range Position", "The float to use to select between min and max. Will be clamped to 0-1."));
			
			EditorGUILayout.PropertyField(invertPeakProp, new GUIContent("Invert Peak", "Whether to invert the min/max values when using a RangeValue float"));
			
			EditorGUILayout.PropertyField(invertAttackProp, new GUIContent("Invert Attack", "Whether to invert the min/max values when using a RangeValue float"));
			EditorGUILayout.PropertyField(invertHoldProp, new GUIContent("Invert Hold", "Whether to invert the min/max values when using a RangeValue float"));
			
			EditorGUILayout.PropertyField(invertDecayProp, new GUIContent("Invert Decay", "Whether to invert the min/max values when using a RangeValue float"));
			
			EditorGUILayout.PropertyField(invertSustainProp, new GUIContent("Invert Sustain", "Whether to invert the min/max values when using a RangeValue float"));
			
			EditorGUILayout.PropertyField(invertReleaseProp, new GUIContent("Invert Release", "Whether to invert the min/max values when using a RangeValue float"));
			
			EditorGUI.indentLevel--;
		}
		
		EditorGUILayout.Space();
		EditorGUILayout.LabelField("Variable Ranges:");
		EditorGUI.indentLevel++;
	    
		MinMaxRangedSlider(new GUIContent("Peak", "The high value of the envelope that attack will reach."), peakMinProp, peakMaxProp,
			0.0f, peakMaxDisplayProp.floatValue,"F2");
		
		MinMaxRangedSlider(new GUIContent("Attack (s)", "Time in seconds to go from silence to Peak."), 
			attackMinProp, attackMaxProp, 
			0.0f,attackMaxDisplayProp.floatValue,"F2", "s");
		
		MinMaxRangedSlider(new GUIContent("Hold (s)", "Time in seconds to wait between reaching the peak and starting decay."),
			holdMinProp, holdMaxProp,
			0.0f, holdMaxDisplayProp.floatValue,"F2", "s");
		
		MinMaxRangedSlider(new GUIContent("Decay (s)", "After Attack, the time in seconds to go to the sustain level"), 
			decayMinProp,decayMaxProp, 
			0.0f, decayMaxDisplayProp.floatValue, "F2", "s");
		
		MinMaxPercentageSlider(new GUIContent("Sustain (%)", "The percentage of the peak value to sustain at while a sound is playing"), 
			sustainMinProp,sustainMaxProp);
		
		MinMaxRangedSlider(new GUIContent("Release (s)", "Time in seconds for a sound to reach silence when it is stopped."), 
			releaseMinProp, releaseMaxProp, 
			0.0f, releaseMaxDisplayProp.floatValue, "F2", "s");

		EditorGUILayout.Space();
		EditorGUILayout.LabelField("Custom Curves:");
		EditorGUI.indentLevel++;
		
		EditorGUILayout.CurveField(attackCurveProp, Color.blue,
			new Rect(0, 0, 1f, 1f), new GUIContent("Attack", "The curve shape to interpolate attack values when in Curved mode"),new GUILayoutOption[]{GUILayout.Height(curvesHeight)});
		EditorGUILayout.CurveField(decayCurveProp, Color.blue,
			new Rect(0, 0, 1f, 1f), new GUIContent("Decay", "The curve shape to interpolate decay values when in Curved mode"),new GUILayoutOption[]{GUILayout.Height(curvesHeight)});
		EditorGUILayout.CurveField(releaseCurveProp, Color.blue,
			new Rect(0, 0, 1f, 1f), new GUIContent("Release", "The curve shape to interpolate release values when in Curved mode"),new GUILayoutOption[]{GUILayout.Height(curvesHeight)});

		EditorGUILayout.Space();
		showCustomRanges = EditorGUILayout.Foldout(showCustomRanges, new GUIContent("Edit Visible Ranges"));
		if (showCustomRanges)
		{
			EditorGUI.indentLevel++;
			EditorGUILayout.PropertyField(peakMaxDisplayProp, new GUIContent("Peak Max"));
			EditorGUILayout.PropertyField(attackMaxDisplayProp, new GUIContent("Attack Max (s)"));
			EditorGUILayout.PropertyField(holdMaxDisplayProp, new GUIContent("Hold Max (s)"));
			EditorGUILayout.PropertyField(decayMaxDisplayProp, new GUIContent("Decay Max (s)"));
			EditorGUILayout.PropertyField(releaseMaxDisplayProp, new GUIContent("Release Max (s)"));
			EditorGUI.indentLevel--;
		}
        
        serializedObject.ApplyModifiedProperties();
    }
    
    void MinMaxRangedSlider(GUIContent guiContent, SerializedProperty minProperty, SerializedProperty maxProperty, float minValue, float maxValue, string roundingString = "F2", string unit = "")
    {      
	    float currentMin = minProperty.floatValue;
	    float currentMax = maxProperty.floatValue;

	    EditorGUI.BeginChangeCheck();

	    EditorGUILayout.MinMaxSlider(guiContent, ref currentMin, ref currentMax, minValue, maxValue);
	    EditorGUI.indentLevel++;
	    EditorGUILayout.LabelField("  ", "Min: " + currentMin.ToString(roundingString) + unit + "  Max: " + currentMax.ToString(roundingString) + unit);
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

	    EditorGUILayout.MinMaxSlider(guiContent, ref currentMin, ref currentMax, minValue, maxValue);
	    EditorGUI.indentLevel++;
	    EditorGUILayout.LabelField("  ", "Min: " + ((currentMin / (maxValue - minValue)) * 100).ToString(roundingString) + "%" + "  Max: " + ((currentMax / (maxValue - minValue)) * 100).ToString(roundingString) + "%");
	    EditorGUI.indentLevel--;

	    if (EditorGUI.EndChangeCheck())
	    {
		    minProperty.floatValue = currentMin;
		    maxProperty.floatValue = currentMax;
	    }
    }
}