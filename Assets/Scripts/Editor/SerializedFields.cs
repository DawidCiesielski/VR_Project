using System;
using System.Collections.Generic;
using UnityEditor;
using Object = UnityEngine.Object;

namespace EndlessRunner.EditorTools
{
    /// <summary>Assigns private [SerializeField] fields, failing loudly when a field is renamed.</summary>
    public static class SerializedFields
    {
        public static void Set(Object target, string fieldName, Object value) =>
            Apply(target, fieldName, property => property.objectReferenceValue = value);

        public static void Set(Object target, string fieldName, float value) =>
            Apply(target, fieldName, property => property.floatValue = value);

        public static void Set(Object target, string fieldName, UnityEngine.Vector3 value) =>
            Apply(target, fieldName, property => property.vector3Value = value);

        public static void SetArray(Object target, string fieldName, IReadOnlyList<Object> values) =>
            Apply(target, fieldName, property =>
            {
                property.arraySize = values.Count;
                for (int i = 0; i < values.Count; i++)
                    property.GetArrayElementAtIndex(i).objectReferenceValue = values[i];
            });

        public static void Apply(Object target, string fieldName, Action<SerializedProperty> assign)
        {
            var serialized = new SerializedObject(target);
            SerializedProperty property = serialized.FindProperty(fieldName)
                ?? throw new ArgumentException($"{target.GetType().Name} has no serialized field '{fieldName}'.");
            assign(property);
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }
    }
}
