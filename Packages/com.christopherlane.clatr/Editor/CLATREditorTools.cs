// CLATR - CL Audio Tools for Unity
// Copyright (c) 2018-2026 Christopher Lane
// Licensed under the MIT License. See LICENSE at the repository root.

using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEditor;

namespace CLATR
{

	/// <summary>Shared drawing helpers and styles for the CLATR Inspectors.</summary>
	public static class CLATREditorTools
	{
		//Shared GUIStyles. OnGUI runs several times per frame, so building these per call
		//allocates garbage on every repaint. EditorStyles is only valid inside OnGUI, which is
		//why these resolve lazily instead of in a static initializer.
		static GUIStyle cachedMiniButton;
		/// <summary>A cached copy of EditorStyles.miniButton. Only use it inside OnGUI.</summary>
		public static GUIStyle MiniButton
		{
			get
			{
				if (cachedMiniButton == null) { cachedMiniButton = new GUIStyle(EditorStyles.miniButton); }
				return cachedMiniButton;
			}
		}

		static GUIStyle cachedMiniButtonRight;
		/// <summary>A cached copy of EditorStyles.miniButtonRight. Only use it inside OnGUI.</summary>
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

        /// <summary>Draws a bold section header.</summary>
        /// <param name="label">Header text.</param>
        /// <param name="tooltip">Tooltip shown on hover.</param>
        public static void Header(string label, string tooltip = "")
		{
			EditorGUILayout.LabelField(new GUIContent(label, tooltip), EditorStyles.boldLabel);
		}

		/// <summary>Draws an array with a size field and a numbered field for each element.</summary>
		/// <param name="array">The array property to draw.</param>
		/// <param name="countName">Label for the size field.</param>
		/// <param name="itemLabel">Label for each element, followed by its 1-based number.</param>
		/// <param name="alwaysShow">If true, the array is always expanded and its foldout is replaced by a plain label.</param>
		/// <param name="showDividers">If true, draws a divider line above each element.</param>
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

		/// <summary>Draws an array with a Remove button beside each element and an Add button below.</summary>
		/// <param name="array">The array property to draw.</param>
		/// <param name="itemLabel">Label for each element, followed by its 1-based number. Also used for the Add button text.</param>
		/// <param name="alwaysShow">If true, the array is always expanded and its foldout is replaced by a plain label.</param>
		/// <param name="showDividers">If true, draws a divider line above each element.</param>
		/// <param name="showItemLabels">If false, elements are drawn without labels.</param>
		/// <param name="showPropertyName">If false (and alwaysShow is true), the array name label is not drawn.</param>
		public static void ShowArrayWithRemovableItems(SerializedProperty array, string itemLabel = "Element", bool alwaysShow = false, bool showDividers = false, bool showItemLabels = true, bool showPropertyName = true)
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

		/// <summary>Draws an array with a size field and unlabelled elements.</summary>
		/// <param name="array">The array property to draw.</param>
		/// <param name="countName">Label for the size field.</param>
		/// <param name="alwaysShow">If true, the array is always expanded and its foldout is replaced by a plain label.</param>
		public static void ShowCompactArray(SerializedProperty array, string countName = "Size", bool alwaysShow = false)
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
                EditorGUILayout.PropertyField(array.FindPropertyRelative("Array.size"), new GUIContent(countName));
                for (int i = 0; i < array.arraySize; ++i)
                {
					EditorGUILayout.PropertyField(array.GetArrayElementAtIndex(i),GUIContent.none);
                }
            }
            EditorGUI.indentLevel--;
        }

		/// <summary>Draws a read-only bar filled to value / range.</summary>
		/// <param name="value">The value to show.</param>
		/// <param name="label">Text drawn on the bar.</param>
		/// <param name="range">The value that fills the bar.</param>
		public static void ProgressBar(float value, string label, float range = 1.0f)
		{
			// Get a rect for the progress bar using the same margins as a textfield:      
			Rect rect = GUILayoutUtility.GetRect(18, 18, "TextField");
			EditorGUI.ProgressBar(rect, value / range, label);
			EditorGUILayout.Space();
		}

		/// <summary>
		/// Draws a bar that is full when on and empty when off, labelled "label: On" or "label: Off".
		/// </summary>
		/// <param name="state">The state to show.</param>
		/// <param name="label">Text drawn before the state.</param>
		public static void OnOffBox(bool state, string label)
		{
			Rect rect = GUILayoutUtility.GetRect(18, 18, "TextField");
			EditorGUI.ProgressBar(rect, state ? 1.0f : 0.0f, label + ": " + (state ? "On" : "Off"));
			EditorGUILayout.Space();
		}

		// A MinMaxSlider that takes a SerializedProperty
		/// <summary>
		/// Draws a min/max slider bound to two float properties, with a line below showing both values. For property drawers: it takes two lines of height.
		/// </summary>
		/// <param name="position">Rect of the slider line. The value line is drawn one line below it.</param>
		/// <param name="guiContent">Label for the slider.</param>
		/// <param name="minProperty">Float property for the lower value.</param>
		/// <param name="maxProperty">Float property for the upper value.</param>
		/// <param name="minValue">Lowest value the slider allows.</param>
		/// <param name="maxValue">Highest value the slider allows.</param>
		/// <param name="roundingString">Number format for the shown values, for example "F2".</param>
		/// <param name="unit">Text appended to each shown value, for example "s".</param>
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
		/// <summary>
		/// Draws a min/max slider bound to two float properties, with a line below showing both values. Uses automatic layout.
		/// </summary>
		/// <param name="guiContent">Label for the slider.</param>
		/// <param name="minProperty">Float property for the lower value.</param>
		/// <param name="maxProperty">Float property for the upper value.</param>
		/// <param name="minValue">Lowest value the slider allows.</param>
		/// <param name="maxValue">Highest value the slider allows.</param>
		/// <param name="roundingString">Number format for the shown values, for example "F2".</param>
		/// <param name="unit">Text appended to each shown value, for example "s".</param>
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
		/// <summary>
		/// Draws a min/max slider bound to two int properties, with a line below showing both values.
		/// </summary>
		/// <param name="guiContent">Label for the slider.</param>
		/// <param name="minProperty">Int property for the lower value.</param>
		/// <param name="maxProperty">Int property for the upper value.</param>
		/// <param name="minValue">Lowest value the slider allows.</param>
		/// <param name="maxValue">Highest value the slider allows.</param>
		/// <param name="unit">Text appended to each shown value.</param>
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

		/// <summary>
		/// Draws a min/max slider bound to two float properties, showing each value as a percentage of the range.
		/// </summary>
		/// <param name="guiContent">Label for the slider.</param>
		/// <param name="minProperty">Float property for the lower value.</param>
		/// <param name="maxProperty">Float property for the upper value.</param>
		/// <param name="minValue">The value shown as 0%.</param>
		/// <param name="maxValue">The value shown as 100%.</param>
		/// <param name="roundingString">Number format for the percentages, for example "F0".</param>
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

		/// <summary>
		/// Draws a 0 to 100% int slider bound to a float property. The property is stored in the minValue..maxValue range. Uses automatic layout.
		/// </summary>
		/// <param name="guiContent">Label for the slider.</param>
		/// <param name="valueProperty">The float property to edit.</param>
		/// <param name="minValue">The value stored at 0%.</param>
		/// <param name="maxValue">The value stored at 100%.</param>
		public static void PercentageSlider(GUIContent guiContent, SerializedProperty valueProperty, float minValue = 0.0f, float maxValue = 1.0f)
		{
			EditorGUI.BeginProperty(GUILayoutUtility.GetRect(0, 0), guiContent, valueProperty);

			int currentValue = Mathf.RoundToInt(ValueToPercent(valueProperty.floatValue, minValue, maxValue));

            EditorGUI.BeginChangeCheck();

			currentValue = EditorGUILayout.IntSlider(guiContent, currentValue, 0, 100);

            if (EditorGUI.EndChangeCheck())
				valueProperty.floatValue = PercentToValue(currentValue, minValue, maxValue);
            EditorGUI.EndProperty();
		}
		
		/// <summary>
		/// Draws a 0 to 100% int slider bound to a float property, at a fixed position. For property drawers.
		/// </summary>
		/// <param name="position">Rect to draw in.</param>
		/// <param name="guiContent">Label for the slider.</param>
		/// <param name="valueProperty">The float property to edit.</param>
		/// <param name="minValue">The value stored at 0%.</param>
		/// <param name="maxValue">The value stored at 100%.</param>
		public static void DrawerPercentageSlider(Rect position, GUIContent guiContent, SerializedProperty valueProperty, float minValue = 0.0f, float maxValue = 1.0f)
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

		/// <summary>Draws text inside a help box.</summary>
		/// <param name="text">The text to show.</param>
		public static void WarningText(string text)
		{
			GUILayout.BeginHorizontal(EditorStyles.helpBox);
			EditorGUILayout.TextField(text, WarningStyle);
			GUILayout.EndHorizontal();
		}

	}
}