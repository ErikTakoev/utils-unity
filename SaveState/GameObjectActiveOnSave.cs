using UnityEngine;
#if UNITY_EDITOR
using UnityEditor;
#endif

namespace Expecto.Utils.SaveState
{
    [DisallowMultipleComponent]
    public class GameObjectActiveOnSave : MonoBehaviour
    {
#if !UNITY_EDITOR
        private void Awake()
        {
            enabled = false;
        }
#else
        [SerializeField] private bool targetActiveState;

        public bool TargetActiveState
        {
            get => targetActiveState;
            set => targetActiveState = value;
        }

        public void Apply(bool markDirty)
        {
            if (gameObject.activeSelf != targetActiveState)
            {
                gameObject.SetActive(targetActiveState);
                if (markDirty)
                {
                    EditorUtility.SetDirty(gameObject);
                }
            }
        }
#endif
    }
}
