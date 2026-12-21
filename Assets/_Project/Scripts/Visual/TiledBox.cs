using System.Collections.Generic;
using UnityEngine;

namespace MemoryLobby
{
    /// <summary>
    /// 크기가 제각각인 박스(벽, 바닥)에 텍스처가 늘어나지 않게, 실제 크기(m)에 맞춘 UV 를 가진 박스 메시로 바꾼다.
    /// 같은 크기의 박스는 메시를 공유하고, 시작할 때 한 번만 만든다 (Update 비용 없음).
    /// 에디터 씬 뷰에서는 기본 큐브로 보이고, 플레이하면 타일링이 적용된다.
    /// </summary>
    [RequireComponent(typeof(MeshFilter))]
    public class TiledBox : MonoBehaviour
    {
        [Tooltip("텍스처 한 장이 덮는 길이 (m)")]
        [SerializeField, Range(0.25f, 16f)] private float tileSize = 2f;

        private static readonly Dictionary<Vector4, Mesh> Cache = new Dictionary<Vector4, Mesh>();

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() => Cache.Clear();

        private void Awake()
        {
            Vector3 s = transform.lossyScale;
            s = new Vector3(Mathf.Abs(s.x), Mathf.Abs(s.y), Mathf.Abs(s.z));
            // 1cm 단위로 반올림해서 비슷한 크기끼리 메시를 공유
            var key = new Vector4(Mathf.Round(s.x * 100f), Mathf.Round(s.y * 100f), Mathf.Round(s.z * 100f), Mathf.Round(tileSize * 100f));
            if (!Cache.TryGetValue(key, out Mesh mesh) || mesh == null)
            {
                mesh = Build(s, tileSize);
                Cache[key] = mesh;
            }
            GetComponent<MeshFilter>().sharedMesh = mesh;
        }

        /// <summary>크기 1 의 큐브 정점 + 면마다 실제 크기 / tile 만큼의 UV</summary>
        private static Mesh Build(Vector3 size, float tile)
        {
            var v = new Vector3[24];
            var n = new Vector3[24];
            var uv = new Vector2[24];
            var tri = new int[36];
            // 면: 법선, 가로축, 세로축
            Vector3[] normals = { Vector3.forward, Vector3.back, Vector3.up, Vector3.down, Vector3.right, Vector3.left };
            Vector3[] us = { Vector3.left, Vector3.right, Vector3.right, Vector3.right, Vector3.forward, Vector3.back };
            Vector3[] vs = { Vector3.up, Vector3.up, Vector3.forward, Vector3.back, Vector3.up, Vector3.up };

            for (int f = 0; f < 6; f++)
            {
                Vector3 nn = normals[f], uu = us[f], vv = vs[f];
                float w = Mathf.Abs(Vector3.Dot(uu, size)) / tile;
                float h = Mathf.Abs(Vector3.Dot(vv, size)) / tile;
                int b = f * 4;
                Vector3 c = nn * 0.5f;
                v[b + 0] = c - uu * 0.5f - vv * 0.5f;
                v[b + 1] = c + uu * 0.5f - vv * 0.5f;
                v[b + 2] = c + uu * 0.5f + vv * 0.5f;
                v[b + 3] = c - uu * 0.5f + vv * 0.5f;
                uv[b + 0] = new Vector2(0f, 0f);
                uv[b + 1] = new Vector2(w, 0f);
                uv[b + 2] = new Vector2(w, h);
                uv[b + 3] = new Vector2(0f, h);
                for (int k = 0; k < 4; k++) n[b + k] = nn;

                // Unity 앞면 = 바깥에서 볼 때 시계 방향.
                // cross(u, v) 가 법선과 반대면 u, v 가 바깥에서 본 화면의 오른쪽, 위쪽이다.
                bool flip = Vector3.Dot(Vector3.Cross(uu, vv), nn) < 0f;
                int t = f * 6;
                if (flip)
                {
                    tri[t] = b; tri[t + 1] = b + 2; tri[t + 2] = b + 1;
                    tri[t + 3] = b; tri[t + 4] = b + 3; tri[t + 5] = b + 2;
                }
                else
                {
                    tri[t] = b; tri[t + 1] = b + 1; tri[t + 2] = b + 2;
                    tri[t + 3] = b; tri[t + 4] = b + 2; tri[t + 5] = b + 3;
                }
            }

            var mesh = new Mesh { name = $"TiledBox_{size.x:0.##}x{size.y:0.##}x{size.z:0.##}" };
            mesh.vertices = v;
            mesh.normals = n;
            mesh.uv = uv;
            mesh.triangles = tri;
            mesh.RecalculateTangents();
            mesh.RecalculateBounds();
            return mesh;
        }

#if UNITY_EDITOR
        public void EditorSetup(float tile) => tileSize = tile;
#endif
    }
}
