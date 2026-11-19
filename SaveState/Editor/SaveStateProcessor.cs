#if UNITY_EDITOR
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Expecto.Utils.SaveState.Editor
{
    [InitializeOnLoad]
    public class SaveStateProcessor : IProcessSceneWithReport
    {
        public int callbackOrder => 0;

        private class SaveStateSnapshot
        {
            public readonly List<(GameObjectActiveOnSave controller, bool originalActive)> GameObjectStates = new();
            public readonly List<(ComponentsActiveOnSave controller, List<(Component component, bool originalEnabled)> componentStates)> ComponentStates = new();

            public bool HasData => GameObjectStates.Count > 0 || ComponentStates.Count > 0;

            public void Restore()
            {
                foreach (var (controller, originalActive) in GameObjectStates)
                {
                    if (controller != null && controller.gameObject != null)
                    {
                        if (controller.gameObject.activeSelf != originalActive)
                        {
                            controller.gameObject.SetActive(originalActive);
                        }
                    }
                }
                GameObjectStates.Clear();

                foreach (var (controller, compStates) in ComponentStates)
                {
                    if (controller != null)
                    {
                        foreach (var (comp, originalEnabled) in compStates)
                        {
                            if (comp != null)
                            {
                                ComponentsActiveOnSave.SetComponentEnabled(comp, originalEnabled, markDirty: false);
                            }
                        }
                    }
                }
                ComponentStates.Clear();
            }
        }

        private static readonly Dictionary<ulong, SaveStateSnapshot> sceneSnapshots = new();
        private static readonly Dictionary<EntityId, SaveStateSnapshot> prefabSnapshots = new();

        static SaveStateProcessor()
        {
            EditorSceneManager.sceneSaving -= OnSceneSaving;
            EditorSceneManager.sceneSaving += OnSceneSaving;

            EditorSceneManager.sceneSaved -= OnSceneSaved;
            EditorSceneManager.sceneSaved += OnSceneSaved;

            PrefabStage.prefabSaving -= OnPrefabSaving;
            PrefabStage.prefabSaving += OnPrefabSaving;

            PrefabStage.prefabSaved -= OnPrefabSaved;
            PrefabStage.prefabSaved += OnPrefabSaved;
        }

        private static void OnSceneSaving(Scene scene, string path)
        {
            if (!scene.IsValid() || !scene.isLoaded) return;

            var snapshot = CaptureAndApply(scene.GetRootGameObjects());
            if (snapshot.HasData)
            {
                ulong handle = scene.handle.GetRawData();
                sceneSnapshots[handle] = snapshot;
                EditorApplication.delayCall += () => RestoreSceneSnapshot(handle);
            }
        }

        private static void OnSceneSaved(Scene scene)
        {
            RestoreSceneSnapshot(scene.handle.GetRawData());
        }

        private static void RestoreSceneSnapshot(ulong sceneHandle)
        {
            if (sceneSnapshots.TryGetValue(sceneHandle, out var snapshot))
            {
                sceneSnapshots.Remove(sceneHandle);
                snapshot.Restore();
            }
        }

        private static void OnPrefabSaving(GameObject prefabRoot)
        {
            if (prefabRoot == null) return;

            var snapshot = CaptureAndApply(new[] { prefabRoot });
            if (snapshot.HasData)
            {
                EntityId id = prefabRoot.GetEntityId();
                prefabSnapshots[id] = snapshot;
                EditorApplication.delayCall += () => RestorePrefabSnapshot(id, prefabRoot);
            }
        }

        private static void OnPrefabSaved(GameObject prefabRoot)
        {
            if (prefabRoot == null) return;
            RestorePrefabSnapshot(prefabRoot.GetEntityId(), prefabRoot);
        }

        private static void RestorePrefabSnapshot(EntityId id, GameObject prefabRoot)
        {
            if (prefabSnapshots.TryGetValue(id, out var snapshot))
            {
                prefabSnapshots.Remove(id);
                snapshot.Restore();

                var stage = PrefabStageUtility.GetCurrentPrefabStage();
                if (stage != null)
                {
                    stage.ClearDirtiness();
                }
            }
        }

        private static SaveStateSnapshot CaptureAndApply(IEnumerable<GameObject> roots)
        {
            var snapshot = new SaveStateSnapshot();

            foreach (var root in roots)
            {
                if (root == null) continue;

                var compControllers = root.GetComponentsInChildren<ComponentsActiveOnSave>(true);
                foreach (var controller in compControllers)
                {
                    if (controller != null && controller.enabled)
                    {
                        var compStates = new List<(Component component, bool originalEnabled)>();
                        if (controller.ComponentsToEnable != null)
                        {
                            foreach (var comp in controller.ComponentsToEnable)
                            {
                                if (comp != null)
                                {
                                    compStates.Add((comp, ComponentsActiveOnSave.GetComponentEnabled(comp)));
                                }
                            }
                        }

                        if (controller.ComponentsToDisable != null)
                        {
                            foreach (var comp in controller.ComponentsToDisable)
                            {
                                if (comp != null)
                                {
                                    compStates.Add((comp, ComponentsActiveOnSave.GetComponentEnabled(comp)));
                                }
                            }
                        }

                        snapshot.ComponentStates.Add((controller, compStates));
                        controller.Apply(markDirty: true);
                    }
                }

                var goControllers = root.GetComponentsInChildren<GameObjectActiveOnSave>(true);
                foreach (var controller in goControllers)
                {
                    if (controller != null && controller.enabled)
                    {
                        snapshot.GameObjectStates.Add((controller, controller.gameObject.activeSelf));
                        controller.Apply(markDirty: true);
                    }
                }
            }

            return snapshot;
        }

        public void OnProcessScene(Scene scene, BuildReport report)
        {
            // When building the standalone player, remove these editor helper components completely
            if (BuildPipeline.isBuildingPlayer)
            {
                var roots = scene.GetRootGameObjects();
                foreach (var root in roots)
                {
                    var compControllers = root.GetComponentsInChildren<ComponentsActiveOnSave>(true);
                    for (int i = compControllers.Length - 1; i >= 0; i--)
                    {
                        if (compControllers[i] != null)
                        {
                            Object.DestroyImmediate(compControllers[i]);
                        }
                    }

                    var goControllers = root.GetComponentsInChildren<GameObjectActiveOnSave>(true);
                    for (int i = goControllers.Length - 1; i >= 0; i--)
                    {
                        if (goControllers[i] != null)
                        {
                            Object.DestroyImmediate(goControllers[i]);
                        }
                    }
                }
            }
        }
    }
}
#endif
