using TMPro;
using UnityEngine;

namespace MemoryLobby
{
    /// <summary>던전에 놓인 유물. 주우면 숨고, 다른 유물을 주우면 제자리로 돌아온다.</summary>
    public class ArtifactPickup : MonoBehaviour, IInteractable
    {
        private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");
        private static readonly int EmissionId = Shader.PropertyToID("_EmissionColor");

        [SerializeField] private ArtifactData data;
        [SerializeField] private DungeonManager manager;
        [SerializeField] private Renderer visual;
        [SerializeField] private Collider pickCollider;
        [SerializeField] private TextMeshPro label;

        public ArtifactData Data => data;

        public string Prompt => data != null ? $"E - 유물 줍기: {data.DisplayName}" : "";
        public bool CanInteract => data != null && manager != null;

        private void Start()
        {
            if (visual != null && data != null)
            {
                var block = new MaterialPropertyBlock();
                visual.GetPropertyBlock(block);
                block.SetColor(BaseColorId, data.Color);
                block.SetColor(EmissionId, data.Color * 1.2f);
                visual.SetPropertyBlock(block);
            }
            if (label != null && data != null) label.text = data.DisplayName;
        }

        public void Interact(PlayerInteractor interactor)
        {
            manager.Pick(this);
            interactor.ForgetTarget();
        }

        public void HideAsPicked() => SetVisible(false);
        public void Restore() => SetVisible(true);

        private void SetVisible(bool visible)
        {
            if (visual != null) visual.enabled = visible;
            if (pickCollider != null) pickCollider.enabled = visible;
            if (label != null) label.enabled = visible;
        }

#if UNITY_EDITOR
        public void EditorSetup(ArtifactData artifact, DungeonManager owner, Renderer show, Collider col, TextMeshPro text)
        {
            data = artifact;
            manager = owner;
            visual = show;
            pickCollider = col;
            label = text;
        }
#endif
    }
}
