// CLATR - CL Audio Tools for Unity
// Copyright (c) 2018-2026 Christopher Lane
// Licensed under the MIT License. See LICENSE at the repository root.

using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEditor;
using CLATR;

/// <summary>Custom Inspector for <see cref="AudioParticlePooledEmitter"/>.</summary>
[CustomEditor(typeof(AudioParticlePooledEmitter))]
[CanEditMultipleObjects]
public class AudioParticlePooledEmitterEditor : Editor
{
	SerializedProperty implementationNotesProp;
	SerializedProperty samplerZoneProp;
	SerializedProperty playOnAwakeProp;
	SerializedProperty playBehaviorProp;
	SerializedProperty stopBehaviorProp;
	SerializedProperty emitterPoolProp;
	SerializedProperty overridePrefabSettingsProp;

	SerializedProperty masterVolumeProp;
	SerializedProperty masterPitchProp;
    SerializedProperty randomVolumeProp;
    SerializedProperty randomPitchProp;
    SerializedProperty reverseChanceProp;
    SerializedProperty minStartPositionProp;
    SerializedProperty maxStartPositionProp;
	SerializedProperty minStartDelayProp;
    SerializedProperty maxStartDelayProp;

	SerializedProperty minEmitterRateProp;
    SerializedProperty maxEmitterRateProp;
    
	SerializedProperty spreadInDegreesProp;
	SerializedProperty distanceMinProp;
	SerializedProperty distanceMaxProp;
	SerializedProperty angleMinProp;
	SerializedProperty angleMaxProp;
	SerializedProperty resetVelocityProp;
	SerializedProperty playLocationProp;
	SerializedProperty worldPositionPlayLocationProp;
	SerializedProperty worldRotationPlayLocationProp;
	SerializedProperty otherTransformPlayLocationProp;
	SerializedProperty lifespanProp;
	SerializedProperty unparentedCollectionObjectProp;

	void OnEnable()
	{
		implementationNotesProp = serializedObject.FindProperty("implementationNotes");
		samplerZoneProp = serializedObject.FindProperty("samplerZone");
		playOnAwakeProp = serializedObject.FindProperty("playOnAwake");
		playBehaviorProp = serializedObject.FindProperty("playBehavior");
		stopBehaviorProp = serializedObject.FindProperty("stopBehavior");
		emitterPoolProp = serializedObject.FindProperty("emitterPool");
		overridePrefabSettingsProp = serializedObject.FindProperty("overridePrefabSettings");      
		masterVolumeProp = serializedObject.FindProperty("masterVolume");
		masterPitchProp = serializedObject.FindProperty("masterPitch");
		randomVolumeProp = serializedObject.FindProperty("randomVolume");
		randomPitchProp = serializedObject.FindProperty("randomPitch");
		reverseChanceProp = serializedObject.FindProperty("reverseChance");
		minStartPositionProp = serializedObject.FindProperty("minStartPosition");
		maxStartPositionProp = serializedObject.FindProperty("maxStartPosition");  
		minStartDelayProp = serializedObject.FindProperty("minStartDelay");
        maxStartDelayProp = serializedObject.FindProperty("maxStartDelay");
		minEmitterRateProp = serializedObject.FindProperty("minEmitterRate");
		maxEmitterRateProp = serializedObject.FindProperty("maxEmitterRate");

		spreadInDegreesProp = serializedObject.FindProperty("spreadInDegrees");
		distanceMinProp = serializedObject.FindProperty("distanceMin");
		distanceMaxProp = serializedObject.FindProperty("distanceMax");
		angleMinProp = serializedObject.FindProperty("angleMin");
		angleMaxProp = serializedObject.FindProperty("angleMax");
		resetVelocityProp = serializedObject.FindProperty("resetVelocity");
		playLocationProp = serializedObject.FindProperty("playLocation");
		worldPositionPlayLocationProp = serializedObject.FindProperty("worldPositionPlayLocation");
		worldRotationPlayLocationProp = serializedObject.FindProperty("worldRotationPlayLocation");
		otherTransformPlayLocationProp = serializedObject.FindProperty("otherTransformPlayLocation");
		lifespanProp = serializedObject.FindProperty("lifespan");
		unparentedCollectionObjectProp = serializedObject.FindProperty("unparentedCollectionObject");
	}
       
	/// <inheritdoc/>
	public override void OnInspectorGUI()
	{
		serializedObject.Update();      
		EditorGUILayout.Space();

		int startingIndent = EditorGUI.indentLevel;      

		if (serializedObject.isEditingMultipleObjects)
        {
            CLATREditorTools.WarningText("Caution: Changing Multiple Objects");
        }

		EditorGUILayout.PropertyField(implementationNotesProp, new GUIContent("Implementation Notes:", "Optional area to leave comments about how this component is being used.\n\nThis can be especially helpful in modular systems where component usage is flexible."));
        EditorGUILayout.Space();

		EditorGUILayout.LabelField("Emitter Settings:",EditorStyles.boldLabel);
		EditorGUI.indentLevel++;
        
		EditorGUILayout.PropertyField(samplerZoneProp, new GUIContent("Sampler Zone", "The sampler zone asset to pull samples from for this emitter."));

		EditorGUILayout.PropertyField(playOnAwakeProp, new GUIContent("Play on Awake"));
		EditorGUILayout.PropertyField(playBehaviorProp, new GUIContent("Play Behavior", "Is the emitter continuous while active, or only plays when triggered."));
		EditorGUILayout.PropertyField(stopBehaviorProp, new GUIContent("Stop Behavior", "When to stop and destroy the instantiated voice./n/n" +
		                                                               "Sound Done Playing: Wait for the sampler to stop before destroying./n/n" +
		                                                               "Playtime in Seconds: Play the sound for the allotted time, then stop and destroy."));

		if (stopBehaviorProp.enumValueIndex == (int)AudioParticleEmitter.StopBehavior.PlayTimeInSeconds)
		{
			EditorGUI.indentLevel++;
			EditorGUILayout.PropertyField(lifespanProp, new GUIContent("Lifespan (sec)", "Length of time (in seconds) that the particle will play before stopping."));
			EditorGUI.indentLevel--;
		}

		EditorGUILayout.PropertyField(emitterPoolProp, new GUIContent("Emitter Pool",
		                                                             "A voice pool to use for these audio particles. The emitter uses one of these voices each time a sound is triggered."));

		EditorGUILayout.LabelField(new GUIContent("Emitter Rate (sec):", "Amount of time to between playing sounds while active."));
		EditorGUI.indentLevel++;
		EditorGUILayout.PropertyField(minEmitterRateProp, new GUIContent("Min:", "The shortest amount of time to wait between sounds."));
		EditorGUILayout.PropertyField(maxEmitterRateProp, new GUIContent("Max:", "The longest amount of time to wait between sounds."));
		EditorGUI.indentLevel--;

		EditorGUI.indentLevel--;
		EditorGUILayout.LabelField(new GUIContent("Particle Placement:", "Placement, parenting, and offsets of the particle,"), EditorStyles.boldLabel);
		EditorGUI.indentLevel++;
		EditorGUILayout.PropertyField(playLocationProp, new GUIContent("Play Location", "Where in the gamespace to place the sound."));

		EditorGUI.indentLevel++;
		switch(playLocationProp.enumValueIndex)
		{
			case (int)AudioParticleEmitter.PlayLocation.EmitterPosition:
				EditorGUILayout.PropertyField(unparentedCollectionObjectProp, new GUIContent("Collection Object", "An object to move the pooled voice to limit clutter in the hierarchy."));
				break;
			case (int)AudioParticleEmitter.PlayLocation.ParentToEmitter:
				break;
			case (int)AudioParticleEmitter.PlayLocation.ParentToOther:
				EditorGUILayout.PropertyField(otherTransformPlayLocationProp, new GUIContent("Other Transform", "The transform that the particle should follow."));
				break;
			case (int)AudioParticleEmitter.PlayLocation.WorldPosition:
				EditorGUILayout.PropertyField(unparentedCollectionObjectProp, new GUIContent("Collection Object", "An object to move the pooled voice to limit clutter in the hierarchy."));
				EditorGUILayout.PropertyField(worldPositionPlayLocationProp, new GUIContent("World Position", "The world space position to spawn the particle."));
				EditorGUILayout.PropertyField(worldRotationPlayLocationProp, new GUIContent("World Rotation", "The world space rotation to give the particle."));
				break;
		}
		EditorGUI.indentLevel--;
		EditorGUILayout.Space();
		EditorGUILayout.PropertyField(spreadInDegreesProp, new GUIContent("Spread (degrees)", "How wide of an arc the particle can be offset./n/n" +
																		  "A linear path would have 0 spread./n/n+" +
																		  "A particle that can spawn in a full circle/sphere would use 360 spread"));

		CLATREditorTools.MinMaxRangedSlider(new GUIContent("Angle Range (deg)", "What angle to spawn a particle./n/n" +
												  "-90 to 90 would make a full sphere./n/n" +
												  "0 to 90 would make a dome."),
											angleMinProp, angleMaxProp, -90.0f, 90.0f, "F2", " deg");      
              
		EditorGUILayout.LabelField(new GUIContent("Distance", "How far away from the home spawn point to spawn a particle."));
		EditorGUI.indentLevel++;
		EditorGUILayout.PropertyField(distanceMinProp, new GUIContent("Min:", "The minimum offset distance to spawn a particle."));
        EditorGUILayout.PropertyField(distanceMaxProp, new GUIContent("Max:", "The maximum offset distance to spawn a particle."));
        EditorGUILayout.Space();
        EditorGUILayout.PropertyField(resetVelocityProp, new GUIContent("Reset Velocity", "Whether to reset the velocity of a particle to zero when repositioned."));
        EditorGUI.indentLevel--;

		EditorGUI.indentLevel--;
		EditorGUILayout.Space();

		EditorGUILayout.PropertyField(overridePrefabSettingsProp, new GUIContent("Override Prefab Settings",
                                                                         "Enable this to replace existing settings on the Voice Prefab.\n\n" +
                                                                         "Useful when using a generic prefab with specialized samples"));
                                                                                 
        if (EditorGUILayout.BeginFadeGroup(overridePrefabSettingsProp.boolValue ? 1.0f : 0.0f))
        {
            EditorGUI.indentLevel++;

			EditorGUILayout.LabelField("Masters",EditorStyles.boldLabel);
            EditorGUI.indentLevel++;

            

            EditorGUILayout.PropertyField(masterVolumeProp, new GUIContent("Volume",
                                                                          "An override for the main volume of the played sound."));
            EditorGUILayout.PropertyField(masterPitchProp, new GUIContent("Pitch",
                                                                         "An override for the main pitch of the played sound."));
			
            EditorGUI.indentLevel--;
			EditorGUILayout.LabelField("Randomizations",EditorStyles.boldLabel);
            EditorGUI.indentLevel++;

            EditorGUILayout.PropertyField(randomVolumeProp, new GUIContent("Volume (%)",
                                                                           "Random amount of volume scaling that will be applied on each Play."));
            EditorGUILayout.PropertyField(randomPitchProp, new GUIContent("Pitch (%)",
                                                                          "Random amount of pitch scaling that will be applied on each Play."));
            EditorGUILayout.PropertyField(reverseChanceProp, new GUIContent("Reverse (%)",
                                                                            "The percentage chance that playback will be run backwards."));
            CLATREditorTools.MinMaxPercentageSlider(new GUIContent("Start Position",
                                                               "A time range in the audio file that playback can randomly start from. \n\n"
                                                               + "0% is the start of the file, 100% is the end of the file.\n\n"
                                                                  + "0->0 will always play from the beginning. 0->100 will start anywhere in the file"),
                                                minStartPositionProp, maxStartPositionProp);
            EditorGUILayout.LabelField(new GUIContent("Start Delay (sec):", "Amount of time to delay playing the sound. \n\n" +
                              "This is useful for staggering multiple sounds that trigger at once, or providing timing variation."));
            EditorGUI.indentLevel++;

            EditorGUILayout.PropertyField(minStartDelayProp, new GUIContent("Min:", "The shortest possible time to wait before playing the sound."));
            EditorGUILayout.PropertyField(maxStartDelayProp, new GUIContent("Max:", "The longest possible time to wait before playing the sound."));
            EditorGUI.indentLevel--;
        }
        EditorGUILayout.EndFadeGroup();

		EditorGUI.indentLevel = startingIndent;
		EditorGUILayout.Space();      
		serializedObject.ApplyModifiedProperties();
	}
}
