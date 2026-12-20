using UnityEngine;

namespace MemoryLobby
{
    /// <summary>
    /// 로비 정면의 기억 조각 큐브. 조각이 모일수록 밝아지고, 방해 유물이 많을수록 붉어진다.
    /// </summary>
    public class MemoryCube : MonoBehaviour
    {
        private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");
        private static readonly int EmissionId = Shader.PropertyToID("_EmissionColor");

        [Header("참조")]
        [SerializeField] private Renderer cubeRenderer;
        [SerializeField] private Light glowLight;

        [Header("움직임")]
        [SerializeField, Range(0f, 90f)] private float spinSpeed = 20f;
        [SerializeField, Range(0f, 1f)] private float bobHeight = 0.15f;
        [SerializeField, Range(0.1f, 3f)] private float bobSpeed = 0.8f;

        [Header("빛")]
        [SerializeField] private Color truthColor = new Color(0.85f, 0.95f, 1f);
        [SerializeField] private Color coverColor = new Color(1f, 0.15f, 0.1f);
        [SerializeField, Range(0f, 10f)] private float maxGlow = 4f;

        private Vector3 basePosition;
        private MaterialPropertyBlock block;

        private void OnEnable()
        {
            GameEvents.DungeonCleared += OnProgress;
            GameEvents.ArtifactChanged += OnArtifact;
        }

        private void OnDisable()
        {
            GameEvents.DungeonCleared -= OnProgress;
            GameEvents.ArtifactChanged -= OnArtifact;
        }

        private void Start()
        {
            basePosition = transform.localPosition;
            Refresh();
        }

        private void Update()
        {
            transform.Rotate(0f, spinSpeed * Time.deltaTime, 0f, Space.World);
            Vector3 p = basePosition;
            p.y += Mathf.Sin(Time.time * bobSpeed) * bobHeight;
            transform.localPosition = p;
        }

        private void OnProgress(int dungeon) => Refresh();
        private void OnArtifact(int dungeon, ArtifactData artifact) => Refresh();

        private void Refresh()
        {
            float fill = GameSession.TotalFragments / 6f;
            int truth = GameSession.CountCarried(ArtifactType.Truth);
            int cover = GameSession.CountCarried(ArtifactType.Cover);
            float redRatio = truth + cover > 0 ? (float)cover / (truth + cover) : 0f;
            Color c = Color.Lerp(truthColor, coverColor, redRatio);

            if (cubeRenderer != null)
            {
                if (block == null) block = new MaterialPropertyBlock();
                cubeRenderer.GetPropertyBlock(block);
                block.SetColor(BaseColorId, Color.Lerp(new Color(0.75f, 0.75f, 0.78f), c, fill));
                block.SetColor(EmissionId, c * (0.2f + fill * maxGlow));
                cubeRenderer.SetPropertyBlock(block);
            }

            if (glowLight != null)
            {
                glowLight.color = c;
                glowLight.intensity = 0.5f + fill * 6f;
            }
        }

#if UNITY_EDITOR
        public void EditorSetup(Renderer cube, Light light)
        {
            cubeRenderer = cube;
            glowLight = light;
        }
#endif
    }
}
