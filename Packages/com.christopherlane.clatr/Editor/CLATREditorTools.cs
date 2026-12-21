// CLATR - CL Audio Tools for Unity
// Copyright (c) 2018-2026 Christopher Lane
// Licensed under the MIT License. See LICENSE at the repository root.

using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEditor;

namespace CLATR
{

	public static class CLATREditorTools
	{
		//Shared GUIStyles. OnGUI runs several times per frame, so building these per call
		//allocates garbage on every repaint. EditorStyles is only valid inside OnGUI, which is
		//why these resolve lazily instead of in a static initializer.
		static GUIStyle cachedMiniButton;
		public static GUIStyle MiniButton
		{
			get
			{
				if (cachedMiniButton == null) { cachedMiniButton = new GUIStyle(EditorStyles.miniButton); }
				return cachedMiniButton;
			}
		}

		static GUIStyle cachedMiniButtonRight;
		public static GUIStyle MiniButtonRight
		{
			get
			{
				if (cachedMiniButtonRight == null) { cachedMiniButtonRight = new GUIStyle(EditorStyles.miniButtonRight); }
				return cachedMiniButtonRight;
			}
		}

		static GUIStyle cachedWarningStyle;
		static GUIStyle WarningStyle
		{
			get
			{
				if (cachedWarningStyle == null) { cachedWarningStyle = new GUIStyle { fontSize = 12 }; }
				return cachedWarningStyle;
			}
		}

        public static void Header(string label, string tooltip = "")
		{
			EditorGUILayout.LabelField(new GUIContent(label, tooltip), EditorStyles.boldLabel);
		}

		public static void ShowArray(SerializedProperty array, string countName = "Size", string itemLabel = "Element", bool alwaysShow = false, bool showDividers = false)
		{
			if (alwaysShow)
			{
				EditorGUILayout.LabelField(new GUIContent(array.displayName,array.tooltip));	
			}
			else
			{
				EditorGUILayout.PropertyField(array);	
			}

			EditorGUI.indentLevel++;
         
			if (alwaysShow || array.isExpanded)
			{
				EditorGUILayout.PropertyField(array.FindPropertyRelative("Array.size"), new GUIContent(countName));
				EditorGUI.indentLevel++;
				for (int i = 0; i < array.arraySize; ++i)
				{
					if (showDividers) EditorGUILayout.LabelField("", GUI.skin.horizontalSlider);
					EditorGUILayout.PropertyField(array.GetArrayElementAtIndex(i),
												  new GUIContent(itemLabel + " " + (i + 1).ToString()));
				}
				EditorGUI.indentLevel--;
			}
			EditorGUI.indentLevel--;
		}

		public static void ShowArrayWithRemovableItems(SerializedProperty array, string countName = "Size", string itemLabel = "Element", bool alwaysShow = false, bool showDividers = false, bool showItemLabels = true, bool showPropertyName = true)
        {
			GUIStyle miniButton = MiniButton;
			int layerToRemove = -1;

            if (alwaysShow)
            {
	            if (showPropertyName)
	            {
		            EditorGUILayout.LabelField(new GUIContent(array.displayName, array.tooltip));    
	            }
            }
            else
            {
               EditorGUILayout.PropertyField(array);
            }

            EditorGUI.indentLevel++;

            if (alwaysShow || array.isExpanded)
            {
                for (int i = 0; i < array.arraySize; ++i)
                {
                    if (showDividers) EditorGUILayout.LabelField("", GUI.skin.horizontalSlider);
					EditorGUILayout.BeginHorizontal();
					if (showItemLabels)
					{
						EditorGUILayout.PropertyField(array.GetArrayElementAtIndex(i), new GUIContent(itemLabel + " " + (i + 1).ToString()));	
					}
					else
					{
						EditorGUILayout.PropertyField(array.GetArrayElementAtIndex(i), GUIContent.none); 
					}
                    
                    if (GUILayout.Button("Remove", miniButton))
                    {
                        layerToRemove = i;
                    }

                    EditorGUILayout.EndHorizontal();
                }

				if (GUILayout.Button("Add " + itemLabel))
                {
                    array.arraySize += 1;
                }

                if (layerToRemove > -1)
                {
                    array.DeleteArrayElementAtIndex(layerToRemove);
                }
            }
            EditorGUI.indentLevel--;
        }

		public static void ShowCompactArray(SerializedProperty array, string countName = "Size", string itemLabel = "Element", bool alwaysShow = false)
        {
			if (alwaysShow)
            {
                EditorGUILayout.LabelField(new GUIContent(array.displayName, array.tooltip));
            }
            else
            {
                EditorGUILayout.PropertyField(array);
            }
            EditorGUI.indentLevel++;
			if (alwaysShow || array.isExpanded)
            {
                EditorGUILayout.PropertyField(array.FindPropertyRelative("Array.size"));
                for (int i = 0; i < array.arraySize; ++i)
                {
					EditorGUILayout.PropertyField(array.GetArrayElementAtIndex(i),GUIContent.none);
                }
            }
            EditorGUI.indentLevel--;
        }

		public static void ProgressBar(float value, string label, float range = 1.0f)
		{
			// Get a rect for the progress bar using the same margins as a textfield:      
			Rect rect = GUILayoutUtility.GetRect(18, 18, "TextField");
			EditorGUI.ProgressBar(rect, value / range, label);
			EditorGUILayout.Space();
		}

		public static void OnOffBox(bool state, string label)
		{
			Rect rect = GUILayoutUtility.GetRect(18, 18, "TextField");
			EditorGUI.ProgressBar(rect, state ? 1.0f : 0.0f, label + ": " + (state ? "On" : "Off"));
			EditorGUILayout.Space();
		}

		// A MinMaxSlider that takes a SerializedProperty
		public static void DrawerMinMaxRangedSlider(Rect position, GUIContent guiContent, SerializedProperty minProperty, SerializedProperty maxProperty, float minValue, float maxValue, string roundingString = "F2", string unit = "")
		{
			EditorGUI.BeginProperty(GUILayoutUtility.GetRect(0, 0), guiContent, minProperty);

			float currentMin = minProperty.floatValue;
			float currentMax = maxProperty.floatValue;

			EditorGUI.BeginChangeCheck();

			EditorGUI.MinMaxSlider(position, guiContent, ref currentMin, ref currentMax, minValue, maxValue);
			EditorGUI.indentLevel++;

			position.y += EditorGUIUtility.singleLineHeight + EditorGUIUtility.standardVerticalSpacing;
			EditorGUI.LabelField(position, "  ",
				"Min: " + currentMin.ToString(roundingString) + unit + "  Max: " + currentMax.ToString(roundingString) +
				unit);
			position.y += EditorGUIUtility.singleLineHeight + EditorGUIUtility.standardVerticalSpacing;
			EditorGUI.indentLevel--;

			if (EditorGUI.EndChangeCheck())
			{
				minProperty.floatValue = currentMin;
				maxProperty.floatValue = currentMax;
			}

			EditorGUI.EndProperty();
		}
		
		// A MinMaxSlider that takes a SerializedProperty
		public static void MinMaxRangedSlider(GUIContent guiContent, SerializedProperty minProperty, SerializedProperty maxProperty, float minValue, float maxValue, string roundingString = "F2", string unit = "")
		{
			EditorGUI.BeginProperty(GUILayoutUtility.GetRect(0, 0), guiContent, minProperty);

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
			
			EditorGUI.EndProperty();
		}



		// A MinMaxSlider that takes a SerializedProperty
		public static void MinMaxRangedIntSlider(GUIContent guiContent, SerializedProperty minProperty, SerializedProperty maxProperty, int minValue, int maxValue, string unit = "")
		{
			EditorGUI.BeginProperty(GUILayoutUtility.GetRect(0, 0), guiContent, minProperty);

			float currentMin = minProperty.intValue;
			float currentMax = maxProperty.intValue;

			EditorGUI.BeginChangeCheck();

			EditorGUILayout.MinMaxSlider(guiContent, ref currentMin, ref currentMax, minValue, maxValue);
			EditorGUI.indentLevel++;
			EditorGUILayout.LabelField("  ", "Min: " + ((int)currentMin).ToString() + unit + "  Max: " + ((int)currentMax).ToString() + unit);
			EditorGUI.indentLevel--;

			if (EditorGUI.EndChangeCheck())
			{
				minProperty.intValue = (int)currentMin;
                maxProperty.intValue = (int)currentMax;
			}

			EditorGUI.EndProperty();
		}

		public static void MinMaxPercentageSlider(GUIContent guiContent, SerializedProperty minProperty, SerializedProperty maxProperty, float minValue = 0.0f, float maxValue = 1.0f, string roundingString = "F0")
		{
			EditorGUI.BeginProperty(GUILayoutUtility.GetRect(0, 0), guiContent, minProperty);

			float currentMin = minProperty.floatValue;
			float currentMax = maxProperty.floatValue;

			EditorGUI.BeginChangeCheck();

			EditorGUILayout.MinMaxSlider(guiContent, ref currentMin, ref currentMax, minValue, maxValue);
			EditorGUI.indentLevel++;
			EditorGUILayout.LabelField("  ", "Min: " + ValueToPercent(currentMin, minValue, maxValue).ToString(roundingString) + "%" + "  Max: " + ValueToPercent(currentMax, minValue, maxValue).ToString(roundingString) + "%");
			EditorGUI.indentLevel--;

			if (EditorGUI.EndChangeCheck())
			{
				minProperty.floatValue = currentMin;
                maxProperty.floatValue = currentMax;
			}
				         
			EditorGUI.EndProperty();
		}

		public static void PercentageSlider(GUIContent guiContent, SerializedProperty valueProperty, float minValue = 0.0f, float maxValue = 1.0f, string roundingString = "F0")
		{
			EditorGUI.BeginProperty(GUILayoutUtility.GetRect(0, 0), guiContent, valueProperty);

			int currentValue = Mathf.RoundToInt(ValueToPercent(valueProperty.floatValue, minValue, maxValue));

            EditorGUI.BeginChangeCheck();

			currentValue = EditorGUILayout.IntSlider(guiContent, currentValue, 0, 100);

            if (EditorGUI.EndChangeCheck())
				valueProperty.floatValue = PercentToValue(currentValue, minValue, maxValue);
            EditorGUI.EndProperty();
		}
		
		public static void DrawerPercentageSlider(Rect position, GUIContent guiContent, SerializedProperty valueProperty, float minValue = 0.0f, float maxValue = 1.0f, string roundingString = "F0")
		{
			EditorGUI.BeginProperty(position, guiContent, valueProperty);

			int currentValue = Mathf.RoundToInt(ValueToPercent(valueProperty.floatValue, minValue, maxValue));

			EditorGUI.BeginChangeCheck();
			
			currentValue = EditorGUI.IntSlider(position, guiContent, currentValue, 0, 100);

			if (EditorGUI.EndChangeCheck())
				valueProperty.floatValue = PercentToValue(currentValue, minValue, maxValue);
			EditorGUI.EndProperty();
		}

		/// <summary>
		/// Position of a value within min..max, as 0-100. Accounts for a non-zero minimum.
		/// </summary>
		static float ValueToPercent(float value, float minValue, float maxValue)
		{
			float range = maxValue - minValue;
			if (Mathf.Approximately(range, 0f)) return 0f;
			return (value - minValue) / range * 100f;
		}

		static float PercentToValue(float percent, float minValue, float maxValue)
		{
			return minValue + (percent * 0.01f) * (maxValue - minValue);
		}

		public static void WarningText(string text)
		{
			GUILayout.BeginHorizontal(EditorStyles.helpBox);
			EditorGUILayout.TextField(text, WarningStyle);
			GUILayout.EndHorizontal();
		}

	}
}