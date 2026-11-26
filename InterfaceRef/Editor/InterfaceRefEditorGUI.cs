#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.IMGUI.Controls;
using UnityEngine;

namespace Expecto.Utils.Editor
{
	public static class InterfaceRefEditorGUI
	{
		private const float PingButtonWidth = 24f;
		private const float Spacing = 2f;

		private static readonly AdvancedDropdownState s_dropdownState = new();

		public static void DrawLayoutPrefabField(
			string label,
			MonoBehaviour currentTarget,
			Type interfaceType,
			Action<MonoBehaviour> onChanged)
		{
			Rect position = EditorGUILayout.GetControlRect(true, EditorGUIUtility.singleLineHeight);
			DrawPrefabField(position, new GUIContent(label), currentTarget, interfaceType, onChanged);
		}

		public static void DrawPrefabField(
			Rect position,
			GUIContent label,
			MonoBehaviour currentTarget,
			Type interfaceType,
			Action<MonoBehaviour> onChanged)
		{
			Rect contentRect = EditorGUI.PrefixLabel(position, label);
			DrawPrefabDropdownField(contentRect, currentTarget, interfaceType, onChanged);
		}

		private static void DrawPrefabDropdownField(
			Rect contentRect,
			MonoBehaviour currentTarget,
			Type interfaceType,
			Action<MonoBehaviour> onChanged)
		{
			bool hasTarget = currentTarget != null;
			Rect dropdownRect = hasTarget
				? new Rect(
					contentRect.x,
					contentRect.y,
					Mathf.Max(0f, contentRect.width - PingButtonWidth - Spacing),
					contentRect.height)
				: contentRect;

			HandleDragAndDrop(dropdownRect, interfaceType, onChanged);

			string displayTitle = hasTarget ? currentTarget.gameObject.name : "<None>";
			string tooltip = hasTarget
				? $"{AssetDatabase.GetAssetPath(currentTarget.gameObject)}\nClick to select prefab or drag & drop here"
				: "Click to select prefab or drag & drop here";
			GUIContent dropdownContent = new(displayTitle, tooltip);

			if (EditorGUI.DropdownButton(dropdownRect, dropdownContent, FocusType.Keyboard, EditorStyles.popup))
			{
				var dropdown = new InterfacePrefabDropdown(s_dropdownState, interfaceType, onChanged);
				dropdown.Show(dropdownRect);
			}

			if (hasTarget)
			{
				Rect pingRect = new(dropdownRect.xMax + Spacing, contentRect.y, PingButtonWidth, contentRect.height);
				GUIContent pingIcon = EditorGUIUtility.IconContent("Search Icon");
				if (pingIcon == null || pingIcon.image == null)
				{
					pingIcon = new GUIContent(">", "Ping prefab in Project");
				}
				else
				{
					pingIcon = new GUIContent(pingIcon.image, "Ping prefab in Project");
				}

				if (GUI.Button(pingRect, pingIcon, EditorStyles.miniButton))
				{
					EditorGUIUtility.PingObject(currentTarget.gameObject);
				}
			}
		}

		private static void HandleDragAndDrop(
			Rect dropRect,
			Type interfaceType,
			Action<MonoBehaviour> onChanged)
		{
			Event evt = Event.current;
			if (!dropRect.Contains(evt.mousePosition))
			{
				return;
			}

			if (evt.type != EventType.DragUpdated && evt.type != EventType.DragPerform)
			{
				return;
			}

			if (DragAndDrop.objectReferences == null || DragAndDrop.objectReferences.Length != 1)
			{
				return;
			}

			if (!TryExtractMatchingTarget(DragAndDrop.objectReferences[0], interfaceType, out MonoBehaviour matched))
			{
				return;
			}

			DragAndDrop.visualMode = DragAndDropVisualMode.Link;
			if (evt.type == EventType.DragPerform)
			{
				DragAndDrop.AcceptDrag();
				onChanged?.Invoke(matched);
				GUI.changed = true;
			}

			evt.Use();
		}

		private static bool TryExtractMatchingTarget(
			UnityEngine.Object candidate,
			Type interfaceType,
			out MonoBehaviour matched)
		{
			matched = null;
			if (candidate == null || interfaceType == null || !EditorUtility.IsPersistent(candidate))
			{
				return false;
			}

			if (candidate is MonoBehaviour mb)
			{
				if (interfaceType.IsInstanceOfType(mb))
				{
					matched = mb;
					return true;
				}

				if (mb.gameObject.GetComponent(interfaceType) is MonoBehaviour siblingMb)
				{
					matched = siblingMb;
					return true;
				}

				return false;
			}

			if (candidate is GameObject go && go.GetComponent(interfaceType) is MonoBehaviour rootMb)
			{
				matched = rootMb;
				return true;
			}

			return false;
		}

		private class InterfacePrefabDropdown : AdvancedDropdown
		{
			private readonly Type _interfaceType;
			private readonly Action<MonoBehaviour> _onSelected;

			public InterfacePrefabDropdown(
				AdvancedDropdownState state,
				Type interfaceType,
				Action<MonoBehaviour> onSelected) : base(state)
			{
				_interfaceType = interfaceType;
				_onSelected = onSelected;
				minimumSize = new Vector2(260f, 300f);
			}

			protected override AdvancedDropdownItem BuildRoot()
			{
				var root = new AdvancedDropdownItem($"Select {_interfaceType.Name}");
				root.AddChild(new PrefabDropdownItem("<None>", null));

				string[] guids = AssetDatabase.FindAssets("t:Prefab", new[] { "Assets" });
				var entries = new List<(string name, string path, MonoBehaviour component)>();

				foreach (string guid in guids)
				{
					string path = AssetDatabase.GUIDToAssetPath(guid);
					GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
					if (prefab == null)
					{
						continue;
					}

					if (prefab.GetComponent(_interfaceType) is MonoBehaviour comp)
					{
						entries.Add((prefab.name, path, comp));
					}
				}

				entries.Sort((a, b) => string.Compare(a.name, b.name, StringComparison.OrdinalIgnoreCase));

				foreach (var entry in entries)
				{
					root.AddChild(new PrefabDropdownItem($"{entry.name}  ({entry.path})", entry.component));
				}

				return root;
			}

			protected override void ItemSelected(AdvancedDropdownItem item)
			{
				if (item is PrefabDropdownItem prefabItem)
				{
					_onSelected?.Invoke(prefabItem.Target);
				}
			}

			private class PrefabDropdownItem : AdvancedDropdownItem
			{
				public MonoBehaviour Target { get; }

				public PrefabDropdownItem(string name, MonoBehaviour target) : base(name)
				{
					Target = target;
				}
			}
		}
	}
}
#endif
