// CLATR - CL Audio Tools for Unity
// Copyright (c) 2018-2026 Christopher Lane
// Licensed under the MIT License. See LICENSE at the repository root.

using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEditor;
using CLATR;

[CustomPropertyDrawer(typeof(SoundBank))]
public class SoundBankDrawer : PropertyDrawer
{
    public override void OnGUI(Rect position, SerializedProperty property, GUIContent label)
    {
        EditorGUI.BeginProperty(position, label, property);

        // Draw label
        position = EditorGUI.PrefixLabel(position, GUIUtility.GetControlID(FocusType.Passive), label);
        EditorGUI.indentLevel++;
        
		EditorGUILayout.PropertyField(property.FindPropertyRelative("samplerObject"), new GUIContent("Sampler Object", "A reference to the object (or prefab) that will play the sounds using a Sampler and any other scripts/processing desired."));

        CLATREditorTools.MinMaxRangedIntSlider(new GUIContent("Intensity Range", "The range of intensity values that will trigger playing this SoundBank."),
                                            property.FindPropertyRelative("intensityMin"),
                                            property.FindPropertyRelative("intensityMax"),
                                            0,
                                            100);
                    
        EditorGUI.indentLevel--;
        EditorGUI.EndProperty();
    }
}
