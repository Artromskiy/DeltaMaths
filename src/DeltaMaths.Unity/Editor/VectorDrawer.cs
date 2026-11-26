using Delta;
using UnityEditor;
using UnityEditor.UIElements;
using UnityEngine;
using UnityEngine.UIElements;

namespace DeltaMaths.Unity.Editor
{
    [CustomPropertyDrawer(typeof(bool2))]
    [CustomPropertyDrawer(typeof(bool3))]
    [CustomPropertyDrawer(typeof(bool4))]
    [CustomPropertyDrawer(typeof(int2))]
    [CustomPropertyDrawer(typeof(int3))]
    [CustomPropertyDrawer(typeof(int4))]
    [CustomPropertyDrawer(typeof(uint2))]
    [CustomPropertyDrawer(typeof(uint3))]
    [CustomPropertyDrawer(typeof(uint4))]
    [CustomPropertyDrawer(typeof(float2))]
    [CustomPropertyDrawer(typeof(float3))]
    [CustomPropertyDrawer(typeof(float4))]
    [CustomPropertyDrawer(typeof(double2))]
    [CustomPropertyDrawer(typeof(double3))]
    [CustomPropertyDrawer(typeof(double4))]
    [CustomPropertyDrawer(typeof(fix2))]
    [CustomPropertyDrawer(typeof(fix3))]
    [CustomPropertyDrawer(typeof(fix4))]
    [CustomPropertyDrawer(typeof(quaternion))]
    internal sealed class VectorDrawer : PropertyDrawer
    {
        private static readonly string[] ComponentNames = { "x", "y", "z", "w" };

        public override VisualElement CreatePropertyGUI(SerializedProperty property)
        {
            var components = new VisualElement();
            components.style.flexDirection = FlexDirection.Row;
            var field = new ComponentsField(preferredLabel, components)
            {
                tooltip = property.tooltip,
            };
            field.AddToClassList(ComponentsField.alignedFieldUssClassName);

            foreach (var name in ComponentNames)
            {
                var component = property.FindPropertyRelative(name);
                if (component == null)
                {
                    break;
                }

                var column = new VisualElement();
                column.style.flexBasis = 0;
                column.style.flexGrow = 1;
                column.style.minWidth = 0;
                column.style.flexDirection = FlexDirection.Row;
                column.Add(new Label(name) { style = { paddingRight = 3 } });
                var input = new PropertyField(component, string.Empty);
                input.style.flexGrow = 1;
                input.style.minWidth = 0;
                column.Add(input);
                components.Add(column);
            }

            return field;
        }

        public override void OnGUI(Rect position, SerializedProperty property, GUIContent label)
        {
            using var scope = new EditorGUI.PropertyScope(position, label, property);
            position = EditorGUI.PrefixLabel(position, scope.content);

            var count = property.FindPropertyRelative("w") != null ? 4
                : property.FindPropertyRelative("z") != null ? 3 : 2;
            const float spacing = 3f;
            var width = (position.width - (count - 1) * spacing) / count;
            var field = new Rect(position.x, position.y, width, position.height);

            using var indent = new EditorGUI.IndentLevelScope(-EditorGUI.indentLevel);
            for (var index = 0; index < count; index++)
            {
                var name = ComponentNames[index];
                var component = property.FindPropertyRelative(name);
                var componentLabel = new Rect(field.x, field.y, 13f, field.height);
                var input = Rect.MinMaxRect(componentLabel.xMax, field.y, field.xMax, field.yMax);
                EditorGUI.LabelField(componentLabel, name);
                EditorGUI.PropertyField(input, component, GUIContent.none);
                field.x += width + spacing;
            }
        }

        private sealed class ComponentsField : BaseField<VisualElement>
        {
            public ComponentsField(string label, VisualElement input) : base(label, input)
            {
            }
        }
    }
}
