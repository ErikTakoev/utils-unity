using System.Collections.Generic;
using UnityEngine;
#if UNITY_EDITOR
using UnityEditor;
#endif

namespace Expecto.Utils.SaveState
{
    [DisallowMultipleComponent]
    public class ComponentsActiveOnSave : MonoBehaviour
    {
#if !UNITY_EDITOR
        private void Awake()
        {
            enabled = false;
        }
#else
        [SerializeField] private List<Component> componentsToEnable = new();
        [SerializeField] private List<Component> componentsToDisable = new();

        public List<Component> ComponentsToEnable => componentsToEnable;
        public List<Component> ComponentsToDisable => componentsToDisable;

        public void Apply(bool markDirty)
        {
            if (componentsToEnable != null)
            {
                foreach (var comp in componentsToEnable)
                {
                    SetComponentEnabled(comp, true, markDirty);
                }
            }

            if (componentsToDisable != null)
            {
                foreach (var comp in componentsToDisable)
                {
                    SetComponentEnabled(comp, false, markDirty);
                }
            }
        }

        public static bool GetComponentEnabled(Component component)
        {
            if (component == null) return false;

            if (component is Behaviour behaviour) return behaviour.enabled;
            if (component is Renderer renderer) return renderer.enabled;
            if (component is Collider collider) return collider.enabled;
            if (component is Cloth cloth) return cloth.enabled;
            if (component is LODGroup lodGroup) return lodGroup.enabled;

            var prop = component.GetType().GetProperty("enabled");
            if (prop != null && prop.CanRead && prop.PropertyType == typeof(bool))
            {
                return (bool)prop.GetValue(component);
            }

            return false;
        }

        public static void SetComponentEnabled(Component component, bool state, bool markDirty = true)
        {
            if (component == null) return;

            if (component is Behaviour behaviour)
            {
                if (behaviour.enabled != state)
                {
                    behaviour.enabled = state;
                    if (markDirty) EditorUtility.SetDirty(behaviour);
                }
            }
            else if (component is Renderer renderer)
            {
                if (renderer.enabled != state)
                {
                    renderer.enabled = state;
                    if (markDirty) EditorUtility.SetDirty(renderer);
                }
            }
            else if (component is Collider collider)
            {
                if (collider.enabled != state)
                {
                    collider.enabled = state;
                    if (markDirty) EditorUtility.SetDirty(collider);
                }
            }
            else if (component is Cloth cloth)
            {
                if (cloth.enabled != state)
                {
                    cloth.enabled = state;
                    if (markDirty) EditorUtility.SetDirty(cloth);
                }
            }
            else if (component is LODGroup lodGroup)
            {
                if (lodGroup.enabled != state)
                {
                    lodGroup.enabled = state;
                    if (markDirty) EditorUtility.SetDirty(lodGroup);
                }
            }
            else
            {
                var prop = component.GetType().GetProperty("enabled");
                if (prop != null && prop.CanWrite && prop.PropertyType == typeof(bool))
                {
                    var current = (bool)prop.GetValue(component);
                    if (current != state)
                    {
                        prop.SetValue(component, state);
                        if (markDirty) EditorUtility.SetDirty(component);
                    }
                }
            }
        }
#endif
    }
}
