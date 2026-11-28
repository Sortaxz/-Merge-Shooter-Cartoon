using UnityEngine;
using UnityEngine.UI;
using UnityEditor;
using UnityEditor.SceneManagement;
using TMPro;
using Game;
using UI;

namespace Game.Editor
{
    public static class SetupEconomyUIEditor
    {
        [MenuItem("Tools/Setup Economy UI In Scene")]
        public static void SetupEconomyUI()
        {
            Debug.Log("[SetupEconomyUIEditor] Editör ortamında UI ve Prefab kurulumu başlatılıyor...");

            // 1. Prefab klasörünü oluştur
            string prefabFolder = "Assets/Resources/Prefabs/UI";
            if (!AssetDatabase.IsValidFolder("Assets/Resources"))
            {
                AssetDatabase.CreateFolder("Assets", "Resources");
            }
            if (!AssetDatabase.IsValidFolder("Assets/Resources/Prefabs"))
            {
                AssetDatabase.CreateFolder("Assets/Resources", "Prefabs");
            }
            if (!AssetDatabase.IsValidFolder(prefabFolder))
            {
                AssetDatabase.CreateFolder("Assets/Resources/Prefabs", "UI");
            }

            // 2. Prefab'leri oluştur / kaydet
            GameObject coinPrefab = CreateOrUpdateCoinPrefab($"{prefabFolder}/CoinToken_Prefab.prefab");
            GameObject gemPrefab = CreateOrUpdateGemPrefab($"{prefabFolder}/GemToken_Prefab.prefab");
            GameObject floatTextPrefab = CreateOrUpdateFloatingTextPrefab($"{prefabFolder}/FloatingText_Prefab.prefab");

            // 3. Sahne UI Öğelerini Düzenle
            var activeScene = EditorSceneManager.GetActiveScene();
            Canvas canvas = Object.FindAnyObjectByType<Canvas>();
            if (canvas == null)
            {
                Debug.LogError("[SetupEconomyUIEditor] Sahnede Canvas bulunamadı!");
                return;
            }

            // 3a. RewardVFXContainer
            Transform vfxContainerTransform = canvas.transform.Find("RewardVFXContainer");
            GameObject vfxContainerObj;
            if (vfxContainerTransform == null)
            {
                vfxContainerObj = new GameObject("RewardVFXContainer", typeof(RectTransform));
                vfxContainerObj.transform.SetParent(canvas.transform, false);
                Undo.RegisterCreatedObjectUndo(vfxContainerObj, "Create RewardVFXContainer");
            }
            else
            {
                vfxContainerObj = vfxContainerTransform.gameObject;
            }

            RectTransform vfxRt = vfxContainerObj.GetComponent<RectTransform>();
            vfxRt.anchorMin = Vector2.zero;
            vfxRt.anchorMax = Vector2.one;
            vfxRt.offsetMin = Vector2.zero;
            vfxRt.offsetMax = Vector2.zero;
            vfxContainerObj.transform.SetAsLastSibling();

            // 3b. CoinBG ve GoldAmountText
            GameObject coinBg = GameObject.Find("CoinBG");
            TextMeshProUGUI goldTmp = null;
            if (coinBg != null)
            {
                CurrencyUIController currencyUI = coinBg.GetComponent<CurrencyUIController>();
                if (currencyUI == null)
                {
                    currencyUI = Undo.AddComponent<CurrencyUIController>(coinBg);
                }

                Transform textChild = coinBg.transform.Find("GoldAmountText");
                GameObject textObj;
                if (textChild == null)
                {
                    textObj = new GameObject("GoldAmountText", typeof(RectTransform), typeof(CanvasRenderer));
                    textObj.transform.SetParent(coinBg.transform, false);
                    Undo.RegisterCreatedObjectUndo(textObj, "Create GoldAmountText");
                }
                else
                {
                    textObj = textChild.gameObject;
                }

                RectTransform textRt = textObj.GetComponent<RectTransform>();
                textRt.anchorMin = new Vector2(0.35f, 0f);
                textRt.anchorMax = new Vector2(0.95f, 1f);
                textRt.offsetMin = Vector2.zero;
                textRt.offsetMax = Vector2.zero;

                goldTmp = textObj.GetComponent<TextMeshProUGUI>();
                if (goldTmp == null)
                {
                    goldTmp = textObj.AddComponent<TextMeshProUGUI>();
                }
                goldTmp.text = "0";
                goldTmp.fontSize = 20f;
                goldTmp.alignment = TextAlignmentOptions.MidlineRight;
                goldTmp.color = new Color(1f, 0.92f, 0.4f, 1f);
                goldTmp.fontStyle = FontStyles.Bold;
                goldTmp.textWrappingMode = TextWrappingModes.NoWrap;

                currencyUI.SetReferences(goldTmp, coinBg.GetComponent<RectTransform>());
                EditorUtility.SetDirty(coinBg);
                EditorUtility.SetDirty(currencyUI);
            }

            // 3c. GameManager üzerindeki Manager bileşenleri
            GameManager gm = Object.FindAnyObjectByType<GameManager>();
            if (gm != null)
            {
                CurrencyManager cm = gm.GetComponent<CurrencyManager>();
                if (cm == null)
                {
                    cm = Undo.AddComponent<CurrencyManager>(gm.gameObject);
                }
                EditorUtility.SetDirty(cm);

                RewardVFXManager vfxMgr = gm.GetComponent<RewardVFXManager>();
                if (vfxMgr == null)
                {
                    vfxMgr = Undo.AddComponent<RewardVFXManager>(gm.gameObject);
                }

                vfxMgr.GoldTarget = coinBg != null ? coinBg.GetComponent<RectTransform>() : null;
                vfxMgr.VfxContainer = vfxRt;
                vfxMgr.CoinTokenPrefab = coinPrefab;
                vfxMgr.GemTokenPrefab = gemPrefab;
                vfxMgr.FloatingTextPrefab = floatTextPrefab;

                EditorUtility.SetDirty(vfxMgr);
                EditorUtility.SetDirty(gm.gameObject);
            }

            AssetDatabase.SaveAssets();
            EditorSceneManager.MarkSceneDirty(activeScene);
            EditorSceneManager.SaveScene(activeScene);

            Debug.Log("[SetupEconomyUIEditor] TEBRİKLER! Tüm UI nesneleri ve Prefab'ler sahneye kalıcı olarak yerleştirildi ve kaydedildi.");
        }

        private static GameObject CreateOrUpdateCoinPrefab(string path)
        {
            GameObject existing = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            if (existing != null) return existing;

            GameObject temp = new GameObject("CoinToken_Prefab", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            RectTransform rt = temp.GetComponent<RectTransform>();
            rt.sizeDelta = new Vector2(38f, 38f);

            Image img = temp.GetComponent<Image>();
            Sprite coinSprite = Resources.Load<Sprite>("Picture/User interfaces/Loot/coin_icon");
            if (coinSprite == null) coinSprite = Resources.Load<Sprite>("Picture/User interfaces/offline earning popup/coin bonus icon");
            img.sprite = coinSprite;
            img.color = Color.white;

            GameObject prefab = PrefabUtility.SaveAsPrefabAsset(temp, path);
            Object.DestroyImmediate(temp);
            return prefab;
        }

        private static GameObject CreateOrUpdateGemPrefab(string path)
        {
            GameObject existing = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            if (existing != null) return existing;

            GameObject temp = new GameObject("GemToken_Prefab", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            RectTransform rt = temp.GetComponent<RectTransform>();
            rt.sizeDelta = new Vector2(46f, 46f);

            Image img = temp.GetComponent<Image>();
            Sprite gemSprite = Resources.Load<Sprite>("Picture/User interfaces/Loot/gem_icon");
            if (gemSprite == null) gemSprite = Resources.Load<Sprite>("Picture/User interfaces/Shopping popup/star on");
            img.sprite = gemSprite;
            img.color = new Color(0.3f, 0.9f, 1f, 1f);

            GameObject prefab = PrefabUtility.SaveAsPrefabAsset(temp, path);
            Object.DestroyImmediate(temp);
            return prefab;
        }

        private static GameObject CreateOrUpdateFloatingTextPrefab(string path)
        {
            GameObject existing = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            if (existing != null) return existing;

            GameObject temp = new GameObject("FloatingText_Prefab", typeof(RectTransform), typeof(CanvasRenderer), typeof(TextMeshProUGUI));
            RectTransform rt = temp.GetComponent<RectTransform>();
            rt.sizeDelta = new Vector2(160f, 50f);

            TextMeshProUGUI tmp = temp.GetComponent<TextMeshProUGUI>();
            tmp.text = "+10";
            tmp.fontSize = 24f;
            tmp.fontStyle = FontStyles.Bold;
            tmp.alignment = TextAlignmentOptions.Center;
            tmp.color = new Color(1f, 0.9f, 0.2f, 1f);
            tmp.textWrappingMode = TextWrappingModes.NoWrap;

            GameObject prefab = PrefabUtility.SaveAsPrefabAsset(temp, path);
            Object.DestroyImmediate(temp);
            return prefab;
        }
    }
}
