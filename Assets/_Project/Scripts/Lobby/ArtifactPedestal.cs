using TMPro;
using UnityEngine;

namespace MemoryLobby
{
    /// <summary>로비에서 던전별로 가져온 유물을 보여 주는 받침대</summary>
    public class ArtifactPedestal : MonoBehaviour
    {
        private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");
        private static readonly int EmissionId = Shader.PropertyToID("_EmissionColor");

        [SerializeField, Range(1, 5)] private int dungeonNumber = 1;
        [SerializeField] private Renderer display;
        [SerializeField] private TextMeshPro label;

        private MaterialPropertyBlock block;

        private void OnEnable() => GameEvents.ArtifactChanged += OnArtifact;
        private void OnDisable() => GameEvents.ArtifactChanged -= OnArtifact;
        private void Start() => Refresh();

        private void OnArtifact(int dungeon, ArtifactData artifact)
        {
            if (dungeon == dungeonNumber) Refresh();
        }

        private void Refresh()
        {
            ArtifactData carried = GameSession.GetCarried(dungeonNumber);
            if (display != null)
            {
                display.gameObject.SetActive(carried != null);
                if (carried != null)
                {
                    if (block == null) block = new MaterialPropertyBlock();
                    display.GetPropertyBlock(block);
                    block.SetColor(BaseColorId, carried.Color);
                    block.SetColor(EmissionId, carried.Color * 0.8f);
                    display.SetPropertyBlock(block);
                }
            }
            if (label != null)
                label.text = carried != null ? $"{dungeonNumber}\n<size=70%>{carried.DisplayName}</size>" : $"{dungeonNumber}\n<size=70%>비어 있음</size>";
        }

#if UNITY_EDITOR
        public void EditorSetup(int number, Renderer show, TextMeshPro text)
        {
            dungeonNumber = number;
            display = show;
            label = text;
        }
#endif
    }
}
