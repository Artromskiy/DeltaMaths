using System;
using Delta;
using UnityEditor;
using UnityEditor.UIElements;
using UnityEngine;
using UnityEngine.UIElements;

namespace DeltaMaths.Unity.Editor
{
    [CustomPropertyDrawer(typeof(fix))]
    internal sealed class FixedPointDrawer : PropertyDrawer
    {
        public override VisualElement CreatePropertyGUI(SerializedProperty property)
        {
            var raw = property.FindPropertyRelative(nameof(fix.raw));
            var field = new DoubleField(preferredLabel) { tooltip = property.tooltip };
            field.AddToClassList(DoubleField.alignedFieldUssClassName);
            Refresh(raw);
            field.TrackPropertyValue(raw, Refresh);
            field.RegisterValueChangedCallback(change =>
            {
                raw.serializedObject.UpdateIfRequiredOrScript();
                raw.intValue = ToRaw(change.newValue, raw.intValue);
                raw.serializedObject.ApplyModifiedProperties();
                Refresh(raw);
            });
            return field;

            void Refresh(SerializedProperty value)
            {
                field.showMixedValue = value.hasMultipleDifferentValues;
                field.SetValueWithoutNotify((double)new fix(value.intValue));
            }
        }

        public override void OnGUI(Rect position, SerializedProperty property, GUIContent label)
        {
            using var scope = new EditorGUI.PropertyScope(position, label, property);
            var raw = property.FindPropertyRelative(nameof(fix.raw));
            var previousMixed = EditorGUI.showMixedValue;
            EditorGUI.showMixedValue = raw.hasMultipleDifferentValues;
            EditorGUI.BeginChangeCheck();
            var value = EditorGUI.DoubleField(position, scope.content, (double)new fix(raw.intValue));
            if (EditorGUI.EndChangeCheck())
            {
                raw.intValue = ToRaw(value, raw.intValue);
            }

            EditorGUI.showMixedValue = previousMixed;
        }

        private static int ToRaw(double value, int current)
        {
            if (double.IsNaN(value))
            {
                return current;
            }

            var clamped = Math.Clamp(value, (double)fix.MinValue, (double)fix.MaxValue);
            return ((fix)clamped).raw;
        }
    }
}
