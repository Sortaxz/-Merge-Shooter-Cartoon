using UnityEngine;
using UnityEditor;
using UnityEngine.UI;
using System.IO;
using Game;
using Game.Data;

namespace Game.Editor
{
    public static class DebugTowerSelectionVisual
    {
        [MenuItem("Tools/Debug Tower Selection Render")]
        public static void RenderTestImage()
        {
            Shader chkShader = Shader.Find("Custom/TowerSelectionEffect");
            if (chkShader == null)
            {
                Debug.LogError("[ShaderCheck] Shader.Find('Custom/TowerSelectionEffect') returned null!");
            }
            else
            {
                Debug.Log($"[ShaderCheck] Custom/TowerSelectionEffect found: isSupported={chkShader.isSupported}");
                int count = ShaderUtil.GetShaderMessageCount(chkShader);
                Debug.Log($"[ShaderCheck] Error/Warning count: {count}");
                ShaderMessage[] msgs = ShaderUtil.GetShaderMessages(chkShader);
                if (msgs != null)
                {
                    foreach (var m in msgs)
                    {
                        Debug.LogError($"[ShaderCheck] Line {m.line}: {m.message} ({m.severity})");
                    }
                }
            }
            // 1. Create a Canvas and Camera
            GameObject camObj = new GameObject("TestCam", typeof(Camera));
            Camera cam = camObj.GetComponent<Camera>();
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.2f, 0.3f, 0.4f, 1f); // Blueish background like the game
            cam.orthographic = true;
            cam.orthographicSize = 100f;
            cam.transform.position = new Vector3(0, 0, -10f);

            GameObject canvasObj = new GameObject("TestCanvas", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            Canvas canvas = canvasObj.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceCamera;
            canvas.worldCamera = cam;

            // 2. Load Tower prefab and data
            GameObject prefab = Resources.Load<GameObject>("Prefabs/Towers/Tower1_Prefab");
            TowerDataSO dataSO = Resources.Load<TowerDataSO>("ScriptableObjects/Towers/TowerData_01");

            GameObject towerObj = Object.Instantiate(prefab, canvasObj.transform);
            towerObj.name = "TestTower";
            RectTransform rt = towerObj.GetComponent<RectTransform>();
            rt.anchoredPosition = Vector2.zero;
            rt.sizeDelta = new Vector2(150f, 150f);

            Tower tower = towerObj.GetComponent<Tower>();
            tower.Initialize(dataSO.Data);

            // 3. Select the tower to trigger outline effect
            tower.Select();

            GameObject outline = tower.VisualController.SelectionOutline;
            if (outline != null)
            {
                CanvasGroup cg = outline.GetComponent<CanvasGroup>();
                if (cg != null) cg.alpha = 1f;
                outline.transform.localScale = Vector3.one;
            }
            Image outImg = outline != null ? outline.GetComponent<Image>() : null;
            Debug.Log($"[DebugTowerSelectionVisual] Outline: {outline != null}, Image: {outImg != null}");
            if (outImg != null)
            {
                Debug.Log($"[DebugTowerSelectionVisual] Material: {(outImg.material != null ? outImg.material.name : "null")}, Shader: {(outImg.material != null ? outImg.material.shader.name : "null")}");
                Debug.Log($"[DebugTowerSelectionVisual] Image Color: {outImg.color}, BaseColor: {(outImg.material != null && outImg.material.HasProperty("_BaseColor") ? outImg.material.GetColor("_BaseColor").ToString() : "N/A")}");
                Debug.Log($"[DebugTowerSelectionVisual] Sprite: {(outImg.sprite != null ? outImg.sprite.name : "null")}, MainTex: {(outImg.material != null && outImg.material.HasProperty("_MainTex") ? (outImg.material.GetTexture("_MainTex") != null ? outImg.material.GetTexture("_MainTex").name : "null") : "N/A")}");
            }

            Canvas.ForceUpdateCanvases();

            // 4. Render to RenderTexture (256x256)
            int width = 256;
            int height = 256;
            RenderTexture rtTex = new RenderTexture(width, height, 24);
            cam.targetTexture = rtTex;
            cam.Render();

            RenderTexture.active = rtTex;
            Texture2D tex = new Texture2D(width, height, TextureFormat.RGBA32, false);
            tex.ReadPixels(new Rect(0, 0, width, height), 0, 0);
            tex.Apply();
            RenderTexture.active = null;

            byte[] png = tex.EncodeToPNG();
            string outPath = Path.Combine(Application.dataPath, "../debug_tower_selection.png");
            File.WriteAllBytes(outPath, png);
            Debug.Log($"[DebugTowerSelectionVisual] Saved test render to: {outPath}");

            // Cleanup
            Object.DestroyImmediate(tex);
            Object.DestroyImmediate(rtTex);
            Object.DestroyImmediate(towerObj);
            Object.DestroyImmediate(canvasObj);
            Object.DestroyImmediate(camObj);
        }
    }
}
