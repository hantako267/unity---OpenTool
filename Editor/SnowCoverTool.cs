using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;

/// <summary>
/// 给任意模型加积雪的编辑器工具。
/// 原理：在每个 MeshRenderer 下面复制一份网格作为“雪壳”，用只画朝上积雪的透明 Shader 叠在原模型上，
/// 原模型的材质、贴图完全不动；可随时一键移除。
/// </summary>
public class SnowCoverTool : EditorWindow
{
    public const string ShaderName = "Winter/Cover/SnowShellURP";
    public const string MaterialPath = "Assets/Winter Environment/Materials/Architecture/SnowShell_Auto.mat";
    public const string ShellPrefix = "SnowShell_Auto_";

    private float snowAmount = 0.95f;
    private float snowThreshold = 0.25f;
    private float snowSoftness = 0.2f;
    private float noiseScale = 2.0f;
    private float noiseStrength = 0.3f;
    private float shellOffset = 0.01f;
    private bool castShadows = false;

    [MenuItem("Tools/雪覆盖工具 (Snow Cover Tool)")]
    public static void Open()
    {
        SnowCoverTool win = GetWindow<SnowCoverTool>("雪覆盖工具");
        win.minSize = new Vector2(340, 440);
        win.Show();
    }

    private void OnGUI()
    {
        EditorGUILayout.Space(6);
        EditorGUILayout.LabelField("给任意模型加雪", EditorStyles.boldLabel);
        EditorGUILayout.HelpBox(
            "1. 在 Hierarchy 里选中模型（可多选，父子层级会一起处理）。\n" +
            "2. 点「给选中模型加雪」。\n" +
            "3. 工具会在每个网格下复制一层雪壳，只画朝上的积雪，原材质不受影响。\n" +
            "4. 可随时「移除」还原。滑动参数会实时更新所有雪壳。",
            MessageType.Info);

        EditorGUILayout.Space(4);
        EditorGUI.BeginChangeCheck();
        snowAmount = EditorGUILayout.Slider("雪量 Snow Amount", snowAmount, 0f, 1f);
        snowThreshold = EditorGUILayout.Slider("坡度阈值 Snow Threshold", snowThreshold, -0.2f, 0.9f);
        snowSoftness = EditorGUILayout.Slider("边缘柔和 Snow Softness", snowSoftness, 0.01f, 0.6f);
        noiseScale = EditorGUILayout.Slider("噪声密度 Noise Scale", noiseScale, 0.2f, 10f);
        noiseStrength = EditorGUILayout.Slider("噪声强度 Noise Strength", noiseStrength, 0f, 1f);
        shellOffset = EditorGUILayout.Slider("雪层厚度 Shell Offset", shellOffset, 0f, 0.1f);
        castShadows = EditorGUILayout.Toggle("雪壳投射阴影 Cast Shadows", castShadows);
        if (EditorGUI.EndChangeCheck())
        {
            SyncMaterial();
        }

        EditorGUILayout.Space(8);
        if (GUILayout.Button("给选中模型加雪", GUILayout.Height(32)))
        {
            AddSnowToSelection();
        }
        if (GUILayout.Button("移除选中模型的雪", GUILayout.Height(24)))
        {
            RemoveShellsInSelection();
        }
        if (GUILayout.Button("移除整个场景的雪", GUILayout.Height(24)))
        {
            RemoveShellsInScene();
        }

        EditorGUILayout.Space(4);
        EditorGUILayout.HelpBox("提示：坡度阈值越小，雪往侧面盖得越多（0.2 左右=厚雪；0.6 以上=只有顶面薄雪）。", MessageType.None);
    }

    // ------------------------------------------------------------------ static API

    public static Material GetOrCreateMaterial()
    {
        Shader sh = Shader.Find(ShaderName);
        if (sh == null)
        {
            Debug.LogError("[SnowCoverTool] 找不到 Shader \"" + ShaderName + "\"（检查 SnowShellURP.shader 是否已导入）。");
            return null;
        }
        Material mat = AssetDatabase.LoadAssetAtPath<Material>(MaterialPath);
        if (mat == null)
        {
            mat = new Material(sh);
            mat.name = "SnowShell_Auto";
            AssetDatabase.CreateAsset(mat, MaterialPath);
            AssetDatabase.SaveAssets();
        }
        else if (mat.shader != sh)
        {
            mat.shader = sh;
        }
        return mat;
    }

    /// <summary>把窗口当前参数写入共享材质。</summary>
    private void SyncMaterial()
    {
        Material mat = AssetDatabase.LoadAssetAtPath<Material>(MaterialPath);
        if (mat == null) return;
        ApplyValues(mat);
        EditorUtility.SetDirty(mat);
        SceneView.RepaintAll();
    }

    private void ApplyValues(Material mat)
    {
        mat.SetColor("_SnowColor", new Color(0.95f, 0.97f, 1f, 1f));
        mat.SetFloat("_SnowAmount", snowAmount);
        mat.SetFloat("_SnowThreshold", snowThreshold);
        mat.SetFloat("_SnowSoftness", snowSoftness);
        mat.SetFloat("_SnowNoiseScale", noiseScale);
        mat.SetFloat("_SnowNoiseStrength", noiseStrength);
        mat.SetFloat("_ShellOffset", shellOffset);
    }

    private void AddSnowToSelection()
    {
        if (Selection.gameObjects.Length == 0)
        {
            EditorUtility.DisplayDialog("雪覆盖工具", "请先在 Hierarchy 里选中要加雪的模型。", "好");
            return;
        }
        Material mat = GetOrCreateMaterial();
        if (mat == null) return;
        ApplyValues(mat);
        EditorUtility.SetDirty(mat);

        Undo.IncrementCurrentGroup();
        Undo.SetCurrentGroupName("Add Snow Shells");

        int added = 0;
        HashSet<GameObject> unique = new HashSet<GameObject>();
        foreach (GameObject sel in Selection.gameObjects)
        {
            if (sel == null) continue;
            if (!unique.Add(sel)) continue;
            added += ApplyTo(sel, mat, castShadows);
        }

        if (added > 0)
        {
            EditorSceneManager.MarkSceneDirty(SceneManager.GetActiveScene());
            SceneView.RepaintAll();
        }
        Debug.Log("[SnowCoverTool] 已为 " + added + " 个网格添加雪壳。");
    }

    /// <summary>给 root 及其子物体里的静态网格加雪壳，返回新增数量。</summary>
    public static int ApplyTo(GameObject root, Material mat, bool castShadows)
    {
        if (root == null || mat == null) return 0;
        int added = 0;

        foreach (MeshRenderer mr in root.GetComponentsInChildren<MeshRenderer>(true))
        {
            if (mr == null) continue;
            if (mr.name.StartsWith(ShellPrefix)) continue; // 已经是雪壳
            MeshFilter mf = mr.GetComponent<MeshFilter>();
            if (mf == null || mf.sharedMesh == null) continue;

            string childName = ShellPrefix + mr.name;
            if (mr.transform.Find(childName) != null) continue; // 已有雪壳

            GameObject go = new GameObject(childName);
            Undo.RegisterCreatedObjectUndo(go, "Add Snow Shell");
            go.transform.SetParent(mr.transform, false);
            go.layer = mr.gameObject.layer;
            go.isStatic = mr.gameObject.isStatic;

            MeshFilter nmf = go.AddComponent<MeshFilter>();
            nmf.sharedMesh = mf.sharedMesh;

            MeshRenderer nmr = go.AddComponent<MeshRenderer>();
            int count = Mathf.Max(1, mf.sharedMesh.subMeshCount);
            Material[] mats = new Material[count];
            for (int i = 0; i < count; i++) mats[i] = mat;
            nmr.sharedMaterials = mats;
            nmr.shadowCastingMode = castShadows ? ShadowCastingMode.On : ShadowCastingMode.Off;
            nmr.receiveShadows = true;
            nmr.lightProbeUsage = mr.lightProbeUsage;
            nmr.reflectionProbeUsage = mr.reflectionProbeUsage;
            nmr.motionVectorGenerationMode = MotionVectorGenerationMode.ForceNoMotion;
            added++;
        }

        int skinned = root.GetComponentsInChildren<SkinnedMeshRenderer>(true).Length;
        if (skinned > 0)
        {
            Debug.LogWarning("[SnowCoverTool] 跳过 " + skinned + " 个 SkinnedMeshRenderer（当前仅支持静态网格）：" + root.name);
        }
        return added;
    }

    private void RemoveShellsInSelection()
    {
        int removed = 0;
        foreach (GameObject sel in Selection.gameObjects)
        {
            if (sel == null) continue;
            removed += RemoveShellsUnder(sel.transform);
        }
        if (removed > 0)
        {
            EditorSceneManager.MarkSceneDirty(SceneManager.GetActiveScene());
            SceneView.RepaintAll();
        }
        Debug.Log("[SnowCoverTool] 已移除 " + removed + " 个雪壳。");
    }

    private void RemoveShellsInScene()
    {
        int removed = 0;
        foreach (GameObject root in SceneManager.GetActiveScene().GetRootGameObjects())
        {
            removed += RemoveShellsUnder(root.transform);
        }
        if (removed > 0)
        {
            EditorSceneManager.MarkSceneDirty(SceneManager.GetActiveScene());
            SceneView.RepaintAll();
        }
        Debug.Log("[SnowCoverTool] 已移除 " + removed + " 个雪壳。");
    }

    /// <summary>移除某节点下的所有雪壳，返回移除数量。</summary>
    public static int RemoveShellsUnder(Transform parent)
    {
        List<GameObject> targets = new List<GameObject>();
        foreach (Transform t in parent.GetComponentsInChildren<Transform>(true))
        {
            if (t.name.StartsWith(ShellPrefix)) targets.Add(t.gameObject);
        }
        int removed = 0;
        foreach (GameObject go in targets)
        {
            if (go != null)
            {
                Undo.DestroyObjectImmediate(go);
                removed++;
            }
        }
        return removed;
    }
}
