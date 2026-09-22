using UnityEngine;
using UnityEditor;
using System;

namespace TheVayuputra.Core
{
	[AttributeUsage(AttributeTargets.Field, AllowMultiple = false, Inherited = true)]
	public class ResourcePath : PropertyAttribute
	{
		public readonly Type objectType;

		public ResourcePath(Type type)
		{
			objectType = type;
		}
	}

	#if UNITY_EDITOR
	[CustomPropertyDrawer(typeof(ResourcePath))]
	public class ResourcePathSelectDrawer : PropertyDrawer
	{
		public override float GetPropertyHeight(SerializedProperty property, GUIContent label)
		{
			return EditorGUIUtility.singleLineHeight;
		}

		public override void OnGUI(Rect position, SerializedProperty property, GUIContent label)
		{
			// 🔒 Works ONLY on string (list elements are also strings)
			if (property.propertyType != SerializedPropertyType.String)
			{
				EditorGUI.LabelField(
					position,
					label.text,
					"ResourcePath works with string fields only"
				);
				return;
			}

			EditorGUI.BeginProperty(position, label, property);

			Rect contentRect = EditorGUI.PrefixLabel(position, label);
			EditorGUI.indentLevel = 0;

			float totalWidth = contentRect.width;
			float objectFieldWidth = totalWidth * 0.28f;

			Rect objectRect = new Rect(
				contentRect.x,
				contentRect.y,
				objectFieldWidth,
				contentRect.height
			);

			Rect pathRect = new Rect(
				contentRect.x + objectFieldWidth + 4,
				contentRect.y,
				totalWidth - objectFieldWidth - 4,
				contentRect.height
			);

			Type targetType = ((ResourcePath)attribute).objectType;

			UnityEngine.Object currentObj = null;
			if (!string.IsNullOrEmpty(property.stringValue))
			{
				currentObj = Resources.Load(property.stringValue, targetType);
			}

			UnityEngine.Object newObj =
				EditorGUI.ObjectField(objectRect, currentObj, targetType, false);

			if (newObj != currentObj)
			{
				if (newObj == null)
				{
					property.stringValue = string.Empty;
				}
				else
				{
					string assetPath = AssetDatabase.GetAssetPath(newObj);
					int index = assetPath.IndexOf("/Resources/", StringComparison.Ordinal);

					if (index >= 0)
					{
						string relativePath = assetPath.Substring(index + 11);
						property.stringValue =
							System.IO.Path.ChangeExtension(relativePath, null);
					}
					else
					{
						Debug.LogWarning("Selected asset must be inside a Resources folder.");
					}
				}
			}

			// 🔒 Read-only, copyable path
			EditorGUI.BeginDisabledGroup(true);
			EditorGUI.TextField(pathRect, property.stringValue);
			EditorGUI.EndDisabledGroup();

			EditorGUI.EndProperty();
		}
	}
#endif
}