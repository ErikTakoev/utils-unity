#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace Expecto.Utils.Editor
{
	[CustomPropertyDrawer(typeof(InterfaceRef<,>), true)]
	public class InterfaceRefDrawer : PropertyDrawer
	{
		public override void OnGUI(Rect position, SerializedProperty property, GUIContent label)
		{
			if (!TryGetRefTypesFromField(out Type interfaceType, out Type objectType))
			{
				interfaceType = typeof(UnityEngine.Object);
				objectType = typeof(UnityEngine.Object);
			}

			SerializedProperty targetProp = property.propertyType == SerializedPropertyType.ObjectReference
				? property
				: property.FindPropertyRelative("_target");

			if (targetProp == null || targetProp.propertyType != SerializedPropertyType.ObjectReference)
			{
				EditorGUI.LabelField(position, label.text, "Invalid use of InterfaceRef");
				return;
			}

			EditorGUI.BeginProperty(position, label, property);

			if (fieldInfo != null && fieldInfo.IsDefined(typeof(InterfacePrefabAttribute), false))
			{
				InterfaceRefEditorGUI.DrawPrefabField(
					position,
					label,
					targetProp.objectReferenceValue as MonoBehaviour,
					interfaceType,
					selected =>
					{
						targetProp.serializedObject.Update();
						targetProp.objectReferenceValue = selected;
						targetProp.serializedObject.ApplyModifiedProperties();
					});
			}
			else
			{
				bool allowSceneObjects = typeof(Component).IsAssignableFrom(objectType)
					|| typeof(GameObject).IsAssignableFrom(objectType)
					|| objectType == typeof(UnityEngine.Object);

				EditorGUI.BeginChangeCheck();

				UnityEngine.Object obj = EditorGUI.ObjectField(
					position,
					label,
					targetProp.objectReferenceValue,
					interfaceType,
					allowSceneObjects);

				if (EditorGUI.EndChangeCheck())
				{
					if (TryResolveTargetObject(obj, interfaceType, objectType, out UnityEngine.Object resolved))
					{
						targetProp.objectReferenceValue = resolved;
					}
				}
			}

			EditorGUI.EndProperty();
		}

		private static bool TryResolveTargetObject(
			UnityEngine.Object candidate,
			Type interfaceType,
			Type objectType,
			out UnityEngine.Object resolved)
		{
			if (candidate == null)
			{
				resolved = null;
				return true;
			}

			if (objectType.IsInstanceOfType(candidate) && interfaceType.IsInstanceOfType(candidate))
			{
				resolved = candidate;
				return true;
			}

			if (typeof(Component).IsAssignableFrom(objectType) && candidate is GameObject go)
			{
				Component comp = go.GetComponent(interfaceType);
				if (comp != null && objectType.IsInstanceOfType(comp))
				{
					resolved = comp;
					return true;
				}
			}

			resolved = null;
			return false;
		}

		private bool TryGetRefTypesFromField(out Type interfaceType, out Type objectType)
		{
			Type type = UnwrapCollectionElementType(fieldInfo?.FieldType);

			while (type != null && type != typeof(object))
			{
				if (type.IsGenericType && type.GetGenericTypeDefinition() == typeof(InterfaceRef<,>))
				{
					Type[] args = type.GetGenericArguments();
					interfaceType = args[0];
					objectType = args[1];
					return true;
				}

				type = type.BaseType;
			}

			interfaceType = null;
			objectType = null;
			return false;
		}

		private static Type UnwrapCollectionElementType(Type type)
		{
			if (type == null)
			{
				return null;
			}

			if (type.IsArray)
			{
				return type.GetElementType();
			}

			if (type.IsGenericType && type.GetGenericTypeDefinition() == typeof(List<>))
			{
				return type.GetGenericArguments()[0];
			}

			return type;
		}

		public override float GetPropertyHeight(SerializedProperty property, GUIContent label)
		{
			return EditorGUIUtility.singleLineHeight;
		}
	}
}
#endif