using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace MemoryLobby.EditorTools
{
    /// <summary>
    /// 던전 1 아트 (Art/D1) 가져오기 설정과 재질, 스프라이트 연결.
    /// 원본: 피그마 'LOBBY - 던전 1 아트' + ArtSource/make_d1_art.py (같은 팔레트)
    /// </summary>
    public static partial class ProjectBuilder
    {
        private const string D1Art = Root + "/Art/D1";

        // 9분할 테두리 (픽셀)
        private static readonly (string file, Vector4 border)[] D1SpriteBorders =
        {
            ("UI/UI_D1_Panel.png", new Vector4(32, 32, 32, 32)),
            ("UI/UI_D1_Button.png", new Vector4(20, 20, 20, 20)),
            ("UI/UI_D1_Row.png", new Vector4(16, 16, 16, 16)),
            ("UI/UI_D1_HpFrame.png", new Vector4(20, 20, 20, 20)),
            ("UI/UI_D1_HpFill.png", new Vector4(10, 10, 10, 10)),
            ("UI/UI_D1_Slot.png", new Vector4(20, 20, 20, 20)),
        };

        [MenuItem("LOBBY/2. 던전 1 아트 가져오기 설정", priority = 30)]
        public static void ConfigureD1ArtMenu()
        {
            int n = ConfigureD1Art();
            Debug.Log($"[LOBBY] 던전 1 아트 가져오기 설정 완료 ({n}개 변경)");
        }

        /// <summary>폴더별로 텍스처 가져오기 설정을 맞춘다. 바뀐 개수를 돌려준다.</summary>
        private static int ConfigureD1Art()
        {
            int changed = 0;
            changed += ConfigureFolder(D1Art + "/Textures", TextureImporterType.Default, TextureWrapMode.Repeat, true, 512);
            changed += ConfigureFolder(D1Art + "/Workers", TextureImporterType.Default, TextureWrapMode.Clamp, true, 512);
            changed += ConfigureFolder(D1Art + "/Signs", TextureImporterType.Default, TextureWrapMode.Clamp, true, 1024);
            changed += ConfigureFolder(D1Art + "/Icons", TextureImporterType.Sprite, TextureWrapMode.Clamp, false, 256);
            changed += ConfigureFolder(D1Art + "/UI", TextureImporterType.Sprite, TextureWrapMode.Clamp, false, 512);

            foreach (var (file, border) in D1SpriteBorders)
            {
                var imp = AssetImporter.GetAtPath($"{D1Art}/{file}") as TextureImporter;
                if (imp == null || imp.spriteBorder == border) continue;
                imp.spriteBorder = border;
                imp.SaveAndReimport();
                changed++;
            }
            return changed;
        }

        private static int ConfigureFolder(string folder, TextureImporterType type, TextureWrapMode wrap, bool mips, int maxSize)
        {
            if (!AssetDatabase.IsValidFolder(folder)) return 0;
            int changed = 0;
            foreach (string guid in AssetDatabase.FindAssets("t:Texture2D", new[] { folder }))
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                if (!(AssetImporter.GetAtPath(path) is TextureImporter imp)) continue;
                bool dirty = imp.textureType != type || imp.wrapMode != wrap || imp.mipmapEnabled != mips ||
                             imp.maxTextureSize != maxSize || !imp.alphaIsTransparency;
                if (type == TextureImporterType.Sprite && imp.spriteImportMode != SpriteImportMode.Single) dirty = true;
                if (!dirty) continue;
                imp.textureType = type;
                if (type == TextureImporterType.Sprite) imp.spriteImportMode = SpriteImportMode.Single;
                imp.wrapMode = wrap;
                imp.mipmapEnabled = mips;
                imp.maxTextureSize = maxSize;
                imp.alphaIsTransparency = true;
                imp.SaveAndReimport();
                changed++;
            }
            return changed;
        }

        private static Texture2D D1Tex(string file)
        {
            var t = AssetDatabase.LoadAssetAtPath<Texture2D>($"{D1Art}/{file}");
            if (t == null) Debug.LogWarning($"[LOBBY] 던전 1 아트가 없습니다: {D1Art}/{file} (색만 적용)");
            return t;
        }

        private static Sprite D1Sprite(string file) => AssetDatabase.LoadAssetAtPath<Sprite>($"{D1Art}/{file}");

        /// <summary>URP Lit 재질에 텍스처를 붙인다. 텍스처가 없으면 원래 색을 유지한다.</summary>
        private static Material TexMat(string name, string file, Color fallback, Vector2 tiling, float emission = 0f)
        {
            Texture2D tex = D1Tex(file);
            Material m = MakeMat(name, tex != null ? Color.white : fallback, emission);
            if (tex != null)
            {
                m.SetTexture("_BaseMap", tex);
                m.SetTextureScale("_BaseMap", tiling);
                if (emission > 0f)
                {
                    m.SetTexture("_EmissionMap", tex);
                    m.SetColor("_EmissionColor", Color.white * emission);
                }
                EditorUtility.SetDirty(m);
            }
            return m;
        }

        /// <summary>투명한 부분을 잘라 내는 재질 (알바 스프라이트, 간판)</summary>
        private static Material CutoutMat(string name, string file, bool doubleSided)
        {
            Texture2D tex = D1Tex(file);
            Material m = MakeMat(name, Color.white);
            if (tex != null) m.SetTexture("_BaseMap", tex);
            m.SetFloat("_AlphaClip", 1f);
            m.SetFloat("_Cutoff", 0.5f);
            m.EnableKeyword("_ALPHATEST_ON");
            m.renderQueue = (int)UnityEngine.Rendering.RenderQueue.AlphaTest;
            m.SetFloat("_Cull", doubleSided ? 0f : 2f);
            m.SetFloat("_Smoothness", 0f);
            EditorUtility.SetDirty(m);
            return m;
        }

        /// <summary>텍스처를 붙인 사각 판 (간판, 문패). 콜라이더 없음.</summary>
        private static GameObject Quad(string name, Transform parent, Vector3 worldPos, Quaternion rot, Vector2 size, Material mat)
        {
            GameObject q = GameObject.CreatePrimitive(PrimitiveType.Quad);
            q.name = name;
            Object.DestroyImmediate(q.GetComponent<Collider>());
            if (parent != null) q.transform.SetParent(parent, true);
            q.transform.SetPositionAndRotation(worldPos, rot);
            q.transform.localScale = new Vector3(size.x, size.y, 1f);
            q.GetComponent<Renderer>().sharedMaterial = mat;
            return q;
        }

        /// <summary>
        /// Quad 앞면이 dir 쪽을 보게 하는 회전. Quad 는 -Z 방향을 바라보는 면이 앞면이다.
        /// </summary>
        private static Quaternion FaceToward(Vector3 dir) => Quaternion.LookRotation(-dir);

        /// <summary>씬 안의 큐브 중 지정 재질을 쓰는 것에 TiledBox 를 붙인다.</summary>
        private static int AddTiling(Scene scene, Material mat, float tile)
        {
            int count = 0;
            foreach (GameObject root in scene.GetRootGameObjects())
            {
                foreach (MeshRenderer r in root.GetComponentsInChildren<MeshRenderer>(true))
                {
                    if (r.sharedMaterial != mat) continue;
                    var mf = r.GetComponent<MeshFilter>();
                    if (mf == null || mf.sharedMesh == null || mf.sharedMesh.name != "Cube") continue;
                    if (r.GetComponent<TiledBox>() != null) continue;
                    r.gameObject.AddComponent<TiledBox>().EditorSetup(tile);
                    count++;
                }
            }
            return count;
        }

        /// <summary>9분할 스프라이트 적용 (없으면 그대로)</summary>
        private static void SetSliced(Image img, Sprite sprite, Color tint)
        {
            if (img == null || sprite == null) return;
            img.sprite = sprite;
            img.type = Image.Type.Sliced;
            img.color = tint;
        }

        /// <summary>버튼을 금색 스프라이트 버튼으로 (글자는 어두운 색)</summary>
        private static void StyleD1Button(Button b, Sprite sprite)
        {
            if (b == null || sprite == null) return;
            var img = b.GetComponent<Image>();
            SetSliced(img, sprite, Color.white);
            ColorBlock cb = b.colors;
            cb.normalColor = Color.white;
            cb.highlightedColor = new Color(1f, 0.95f, 0.85f);
            cb.pressedColor = new Color(0.8f, 0.72f, 0.6f);
            cb.selectedColor = Color.white;
            cb.disabledColor = new Color(0.45f, 0.42f, 0.38f, 0.8f);
            b.colors = cb;
            var label = b.GetComponentInChildren<TextMeshProUGUI>();
            if (label != null) label.color = new Color(0.17f, 0.13f, 0.09f);
        }
    }
}
