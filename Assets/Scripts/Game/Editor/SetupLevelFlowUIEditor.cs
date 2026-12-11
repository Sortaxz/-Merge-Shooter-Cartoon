using UnityEngine;
using UnityEngine.UI;
using UnityEditor;
using UnityEditor.SceneManagement;
using TMPro;
using Game;
using Game.Data;
using UI;
using UI.Tutorial;

namespace Game.Editor
{
    public static class SetupLevelFlowUIEditor
    {
        [MenuItem("Tools/Reset Tutorial & Local Saves (Fresh Test)")]
        public static void ResetTutorialAndLocalSaves()
        {
            PlayerPrefs.DeleteAll();
            PlayerPrefs.Save();
            MicroTutorialController.ResetTutorialProgressForTesting();

            int deletedFiles = 0;
            try
            {
                string saveDir = Application.persistentDataPath;
                if (System.IO.Directory.Exists(saveDir))
                {
                    foreach (string file in System.IO.Directory.GetFiles(saveDir, "*.save*", System.IO.SearchOption.AllDirectories))
                    {
                        System.IO.File.Delete(file);
                        deletedFiles++;
                    }
                    foreach (string file in System.IO.Directory.GetFiles(saveDir, "*.bak", System.IO.SearchOption.AllDirectories))
                    {
                        System.IO.File.Delete(file);
                        deletedFiles++;
                    }
                }
            }
            catch (System.Exception ex)
            {
                Debug.LogWarning($"[SetupLevelFlowUIEditor] Yerel kayıt dosyaları temizlenirken uyarı: {ex.Message}");
            }

            Debug.Log($"[SetupLevelFlowUIEditor] PlayerPrefs, Mikro-Öğretici ve {deletedFiles} adet yerel kayıt dosyası sıfırlandı. Şimdi Play'e basıp Adım 1 -> 2 -> 3 sırasını test edebilirsiniz.");
        }

        [MenuItem("Tools/Setup Micro-Tutorial & Merge Preview In Trail Scene")]
        public static void SetupMicroTutorialAndMergePreviewInTrail()
        {
            ConfigureCraftPixTutorialSprites();
            GameObject overlayPrefab = CreateOrUpdateMicroTutorialOverlayPrefab();

            var scene = EditorSceneManager.OpenScene("Assets/Scenes/Trail.unity", OpenSceneMode.Single);
            GameObject gameplayCanvasObj = GameObject.Find("GameplayCanvas");
            Canvas canvas = gameplayCanvasObj != null ? gameplayCanvasObj.GetComponent<Canvas>() : Object.FindAnyObjectByType<Canvas>();
            if (canvas == null)
            {
                Debug.LogError("[SetupLevelFlowUIEditor] Trail sahnesinde GameplayCanvas bulunamadı!");
                return;
            }

            EnsureFullStretchSystemObject<MergePreviewController>(canvas.transform, "MergePreviewSystem");
            MicroTutorialController tutCtrl = EnsureFullStretchSystemObject<MicroTutorialController>(canvas.transform, "MicroTutorialSystem");
            WireMicroTutorialInScene(tutCtrl, overlayPrefab);

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            AssetDatabase.SaveAssets();
            Debug.Log("[SetupLevelFlowUIEditor] MergePreviewSystem, MicroTutorialOverlay.prefab ve MicroTutorialSystem Trail.unity içine kaydedildi.");
        }

        [MenuItem("Tools/Configure CraftPix Tutorial Sprites & Overlay Prefab")]
        public static void ConfigureAndBuildTutorialPrefabOnly()
        {
            ConfigureCraftPixTutorialSprites();
            CreateOrUpdateMicroTutorialOverlayPrefab();
            AssetDatabase.SaveAssets();
        }

        public static void ConfigureCraftPixTutorialSprites()
        {
            string[] paths =
            {
                "Assets/Art/UI/Tutorial/CraftPix/Hand1.png",
                "Assets/Art/UI/Tutorial/CraftPix/Hand2.png",
                "Assets/Art/UI/Tutorial/CraftPix/Arrow.png",
                "Assets/Art/UI/Tutorial/CraftPix/Circle.png"
            };
            int[] maxSizes = { 256, 256, 512, 512 };

            for (int i = 0; i < paths.Length; i++)
            {
                TextureImporter ti = AssetImporter.GetAtPath(paths[i]) as TextureImporter;
                if (ti == null)
                {
                    Debug.LogWarning($"[SetupLevelFlowUIEditor] Sprite bulunamadı: {paths[i]}");
                    continue;
                }

                bool dirty = ti.textureType != TextureImporterType.Sprite ||
                             ti.spriteImportMode != SpriteImportMode.Single ||
                             ti.alphaSource != TextureImporterAlphaSource.FromInput ||
                             !ti.alphaIsTransparency ||
                             ti.mipmapEnabled ||
                             ti.isReadable ||
                             ti.wrapMode != TextureWrapMode.Clamp ||
                             ti.filterMode != FilterMode.Bilinear ||
                             ti.maxTextureSize != maxSizes[i];

                if (dirty)
                {
                    ti.textureType = TextureImporterType.Sprite;
                    ti.spriteImportMode = SpriteImportMode.Single;
                    ti.alphaSource = TextureImporterAlphaSource.FromInput;
                    ti.alphaIsTransparency = true;
                    ti.mipmapEnabled = false;
                    ti.isReadable = false;
                    ti.wrapMode = TextureWrapMode.Clamp;
                    ti.filterMode = FilterMode.Bilinear;
                    ti.maxTextureSize = maxSizes[i];
                    ti.SaveAndReimport();
                }
            }
        }

        public static GameObject CreateOrUpdateMicroTutorialOverlayPrefab()
        {
            const string prefabDir = "Assets/Prefabs/UI/Tutorial";
            const string prefabPath = prefabDir + "/MicroTutorialOverlay.prefab";

            if (!AssetDatabase.IsValidFolder("Assets/Prefabs"))
                AssetDatabase.CreateFolder("Assets", "Prefabs");
            if (!AssetDatabase.IsValidFolder("Assets/Prefabs/UI"))
                AssetDatabase.CreateFolder("Assets/Prefabs", "UI");
            if (!AssetDatabase.IsValidFolder(prefabDir))
                AssetDatabase.CreateFolder("Assets/Prefabs/UI", "Tutorial");

            Sprite hand1Sprite = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Art/UI/Tutorial/CraftPix/Hand1.png");
            Sprite hand2Sprite = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Art/UI/Tutorial/CraftPix/Hand2.png");
            Sprite arrowSprite = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Art/UI/Tutorial/CraftPix/Arrow.png");
            Sprite circleSprite = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Art/UI/Tutorial/CraftPix/Circle.png");

            GameObject root = new GameObject("MicroTutorialOverlay", typeof(RectTransform), typeof(CanvasGroup));
            try
            {
                RectTransform rootRt = root.GetComponent<RectTransform>();
                rootRt.anchorMin = Vector2.zero;
                rootRt.anchorMax = Vector2.one;
                rootRt.offsetMin = Vector2.zero;
                rootRt.offsetMax = Vector2.zero;

                CanvasGroup rootCg = root.GetComponent<CanvasGroup>();
                rootCg.blocksRaycasts = true;
                rootCg.interactable = true;

                // Prompt Banner
                GameObject bannerObj = new GameObject("PromptBanner", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
                bannerObj.transform.SetParent(root.transform, false);
                RectTransform bannerRt = bannerObj.GetComponent<RectTransform>();
                bannerRt.anchorMin = new Vector2(0.08f, 0.79f);
                bannerRt.anchorMax = new Vector2(0.92f, 0.86f);
                bannerRt.offsetMin = Vector2.zero;
                bannerRt.offsetMax = Vector2.zero;

                Image bannerImg = bannerObj.GetComponent<Image>();
                bannerImg.color = new Color(0.08f, 0.14f, 0.24f, 0.90f);
                bannerImg.raycastTarget = false;

                GameObject textObj = new GameObject("PromptText", typeof(RectTransform), typeof(CanvasRenderer));
                textObj.transform.SetParent(bannerObj.transform, false);
                RectTransform textRt = textObj.GetComponent<RectTransform>();
                textRt.anchorMin = Vector2.zero;
                textRt.anchorMax = new Vector2(0.81f, 1f);
                textRt.offsetMin = new Vector2(14f, 6f);
                textRt.offsetMax = new Vector2(-8f, -6f);

                TextMeshProUGUI promptTmp = textObj.AddComponent<TextMeshProUGUI>();
                promptTmp.alignment = TextAlignmentOptions.Center;
                promptTmp.fontSize = 24f;
                promptTmp.fontSizeMin = 14f;
                promptTmp.fontSizeMax = 28f;
                promptTmp.enableAutoSizing = true;
                promptTmp.fontStyle = FontStyles.Bold;
                promptTmp.color = new Color(1f, 0.94f, 0.68f, 1f);
                promptTmp.raycastTarget = false;

                // Skip Button
                GameObject skipObj = new GameObject("SkipTutorialBtn", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(Button));
                skipObj.transform.SetParent(bannerObj.transform, false);
                RectTransform skipRt = skipObj.GetComponent<RectTransform>();
                skipRt.anchorMin = new Vector2(0.82f, 0.14f);
                skipRt.anchorMax = new Vector2(0.98f, 0.86f);
                skipRt.offsetMin = Vector2.zero;
                skipRt.offsetMax = Vector2.zero;

                Image skipImg = skipObj.GetComponent<Image>();
                skipImg.color = new Color(0.82f, 0.28f, 0.24f, 0.95f);

                GameObject skipTextObj = new GameObject("Text", typeof(RectTransform), typeof(CanvasRenderer));
                skipTextObj.transform.SetParent(skipObj.transform, false);
                RectTransform skipTextRt = skipTextObj.GetComponent<RectTransform>();
                skipTextRt.anchorMin = Vector2.zero;
                skipTextRt.anchorMax = Vector2.one;
                skipTextRt.offsetMin = Vector2.zero;
                skipTextRt.offsetMax = Vector2.zero;

                TextMeshProUGUI skipTmp = skipTextObj.AddComponent<TextMeshProUGUI>();
                skipTmp.text = "Atla";
                skipTmp.alignment = TextAlignmentOptions.Center;
                skipTmp.fontSize = 20f;
                skipTmp.fontSizeMin = 13f;
                skipTmp.fontSizeMax = 22f;
                skipTmp.enableAutoSizing = true;
                skipTmp.fontStyle = FontStyles.Bold;
                skipTmp.color = Color.white;
                skipTmp.raycastTarget = false;

                // Pointer Layer (non-blocking)
                GameObject pointerLayerObj = new GameObject("PointerLayer", typeof(RectTransform), typeof(CanvasGroup), typeof(TutorialPointerPresenter));
                pointerLayerObj.transform.SetParent(root.transform, false);
                RectTransform pointerLayerRt = pointerLayerObj.GetComponent<RectTransform>();
                pointerLayerRt.anchorMin = Vector2.zero;
                pointerLayerRt.anchorMax = Vector2.one;
                pointerLayerRt.offsetMin = Vector2.zero;
                pointerLayerRt.offsetMax = Vector2.zero;

                CanvasGroup pointerCg = pointerLayerObj.GetComponent<CanvasGroup>();
                pointerCg.blocksRaycasts = false;
                pointerCg.interactable = false;

                // Circle Ring
                GameObject circleObj = new GameObject("CircleRing", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
                circleObj.transform.SetParent(pointerLayerObj.transform, false);
                RectTransform circleRt = circleObj.GetComponent<RectTransform>();
                circleRt.anchorMin = new Vector2(0.5f, 0.5f);
                circleRt.anchorMax = new Vector2(0.5f, 0.5f);
                circleRt.pivot = new Vector2(0.5f, 0.5f);
                circleRt.sizeDelta = new Vector2(116f, 114f);

                Image circleImg = circleObj.GetComponent<Image>();
                circleImg.sprite = circleSprite;
                circleImg.preserveAspect = true;
                circleImg.raycastTarget = false;
                circleImg.color = new Color(1f, 0.92f, 0.40f, 0.85f);

                // Direction Arrow
                GameObject arrowObj = new GameObject("DirectionArrow", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
                arrowObj.transform.SetParent(pointerLayerObj.transform, false);
                RectTransform arrowRt = arrowObj.GetComponent<RectTransform>();
                arrowRt.anchorMin = new Vector2(0.5f, 0.5f);
                arrowRt.anchorMax = new Vector2(0.5f, 0.5f);
                arrowRt.pivot = new Vector2(0.5f, 0.5f);
                arrowRt.sizeDelta = new Vector2(180f, 67f);

                Image arrowImg = arrowObj.GetComponent<Image>();
                arrowImg.sprite = arrowSprite;
                arrowImg.preserveAspect = true;
                arrowImg.raycastTarget = false;
                arrowImg.color = new Color(1f, 0.96f, 0.62f, 0.92f);

                // Hand Tip Pivot (common fingertip anchor)
                GameObject tipPivotObj = new GameObject("HandTipPivot", typeof(RectTransform));
                tipPivotObj.transform.SetParent(pointerLayerObj.transform, false);
                RectTransform tipPivotRt = tipPivotObj.GetComponent<RectTransform>();
                tipPivotRt.anchorMin = new Vector2(0.5f, 0.5f);
                tipPivotRt.anchorMax = new Vector2(0.5f, 0.5f);
                tipPivotRt.pivot = new Vector2(0.5f, 0.5f);
                tipPivotRt.sizeDelta = Vector2.zero;

                // Hand Normal (Hand1: 165x190, fingertip pivot ~ (0.242, 0.958))
                GameObject handNormalObj = new GameObject("HandNormal", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
                handNormalObj.transform.SetParent(tipPivotObj.transform, false);
                RectTransform handNormalRt = handNormalObj.GetComponent<RectTransform>();
                handNormalRt.anchorMin = new Vector2(0.5f, 0.5f);
                handNormalRt.anchorMax = new Vector2(0.5f, 0.5f);
                handNormalRt.pivot = new Vector2(0.242f, 0.958f);
                handNormalRt.anchoredPosition = Vector2.zero;
                handNormalRt.sizeDelta = new Vector2(92f, 106f);

                Image handNormalImg = handNormalObj.GetComponent<Image>();
                handNormalImg.sprite = hand1Sprite;
                handNormalImg.preserveAspect = true;
                handNormalImg.raycastTarget = false;

                // Hand Pressed (Hand2: 91x147, fingertip pivot ~ (0.407, 0.905))
                GameObject handPressedObj = new GameObject("HandPressed", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
                handPressedObj.transform.SetParent(tipPivotObj.transform, false);
                RectTransform handPressedRt = handPressedObj.GetComponent<RectTransform>();
                handPressedRt.anchorMin = new Vector2(0.5f, 0.5f);
                handPressedRt.anchorMax = new Vector2(0.5f, 0.5f);
                handPressedRt.pivot = new Vector2(0.407f, 0.905f);
                handPressedRt.anchoredPosition = Vector2.zero;
                handPressedRt.sizeDelta = new Vector2(56f, 90f);

                Image handPressedImg = handPressedObj.GetComponent<Image>();
                handPressedImg.sprite = hand2Sprite;
                handPressedImg.preserveAspect = true;
                handPressedImg.raycastTarget = false;
                handPressedObj.SetActive(false);

                TutorialPointerPresenter presenter = pointerLayerObj.GetComponent<TutorialPointerPresenter>();
                presenter.ConfigureReferences(
                    pointerLayerRt,
                    pointerCg,
                    tipPivotRt,
                    handNormalImg,
                    null,
                    arrowRt,
                    arrowImg,
                    circleRt,
                    circleImg);

                GameObject savedPrefab = PrefabUtility.SaveAsPrefabAsset(root, prefabPath);
                Debug.Log($"[SetupLevelFlowUIEditor] MicroTutorialOverlay prefab kaydedildi: {prefabPath}");
                return savedPrefab;
            }
            finally
            {
                Object.DestroyImmediate(root);
            }
        }

        private static void WireMicroTutorialInScene(MicroTutorialController tutCtrl, GameObject overlayPrefab)
        {
            if (tutCtrl == null || overlayPrefab == null) return;

            // Mevcut eski overlay varsa temizle ki idempotent olsun
            for (int i = tutCtrl.transform.childCount - 1; i >= 0; i--)
            {
                Transform child = tutCtrl.transform.GetChild(i);
                if (child.name == "MicroTutorialOverlay" || child.name == overlayPrefab.name)
                {
                    Object.DestroyImmediate(child.gameObject);
                }
            }

            GameObject instance = PrefabUtility.InstantiatePrefab(overlayPrefab, tutCtrl.transform) as GameObject;
            if (instance == null) return;
            instance.name = "MicroTutorialOverlay";
            instance.SetActive(false);

            TutorialPointerPresenter presenter = instance.GetComponentInChildren<TutorialPointerPresenter>(true);
            TextMeshProUGUI promptTmp = instance.transform.Find("PromptBanner/PromptText")?.GetComponent<TextMeshProUGUI>();
            Button skipBtn = instance.transform.Find("PromptBanner/SkipTutorialBtn")?.GetComponent<Button>();

            SerializedObject so = new SerializedObject(tutCtrl);
            so.FindProperty("overlayPrefab").objectReferenceValue = overlayPrefab;
            so.FindProperty("guideRoot").objectReferenceValue = instance;
            so.FindProperty("handPointerRect").objectReferenceValue = null;
            so.FindProperty("promptText").objectReferenceValue = promptTmp;
            so.FindProperty("skipButton").objectReferenceValue = skipBtn;
            so.FindProperty("pointerPresenter").objectReferenceValue = presenter;
            so.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(tutCtrl);
        }

        private static T EnsureFullStretchSystemObject<T>(Transform parent, string objectName) where T : Component
        {
            T existing = Object.FindAnyObjectByType<T>(FindObjectsInactive.Include);
            GameObject go;
            if (existing != null)
            {
                go = existing.gameObject;
                if (go.transform.parent != parent)
                {
                    go.transform.SetParent(parent, false);
                }
            }
            else
            {
                Transform found = parent.Find(objectName);
                go = found != null ? found.gameObject : new GameObject(objectName, typeof(RectTransform));
                go.transform.SetParent(parent, false);
                existing = go.GetComponent<T>() ?? go.AddComponent<T>();
            }

            RectTransform rt = go.GetComponent<RectTransform>() ?? go.AddComponent<RectTransform>();
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;
            go.transform.SetAsLastSibling();
            EditorUtility.SetDirty(go);
            return existing;
        }

        [MenuItem("Tools/Setup Level Flow and Popups In Scene")]
        public static void SetupLevelFlowUI()
        {
            Debug.Log("[SetupLevelFlowUIEditor] Level süresi, düşman hedefi, Defeat & Victory popupları editörde oluşturuluyor...");

            var activeScene = EditorSceneManager.GetActiveScene();
            
            // Öncelikle GameplayCanvas'ı hedefle
            GameObject gameplayCanvasObj = GameObject.Find("GameplayCanvas");
            Canvas canvas = (gameplayCanvasObj != null) ? gameplayCanvasObj.GetComponent<Canvas>() : Object.FindAnyObjectByType<Canvas>();
            if (canvas == null)
            {
                Debug.LogError("[SetupLevelFlowUIEditor] Sahnede Canvas bulunamadı!");
                return;
            }

            // Yanlış canvas altındaki eski Popups varsa temizle
            GameObject oldNavPopups = GameObject.Find("NavigationScreenCanvas/Popups");
            if (oldNavPopups != null)
            {
                Object.DestroyImmediate(oldNavPopups);
            }

            // Sprite Referanslarını Yükle
            Sprite boxSprite = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Picture/User interfaces/wave cleared popup/wave cleared box.png");
            if (boxSprite == null) boxSprite = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Picture/User interfaces/Shopping popup/store box bg.png");

            Sprite darkBgSprite = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Picture/User interfaces/Shopping popup/dark background.png");
            Sprite starOnSprite = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Picture/User interfaces/Shopping popup/star on.png");
            Sprite starOffSprite = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Picture/User interfaces/Shopping popup/star off.png");
            Sprite greenBtnSprite = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Picture/User interfaces/landing Screen/start game btn.png");
            if (greenBtnSprite == null) greenBtnSprite = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Picture/User interfaces/game play area Ui/btn01.png");
            Sprite yellowBtnSprite = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Picture/User interfaces/game play area Ui/btn02.png");
            Sprite redBtnSprite = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Picture/User interfaces/game play area Ui/btn05.png");
            Sprite skullSprite = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Picture/User interfaces/Shopping popup/bin icon.png");
            Sprite clockSprite = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Picture/User interfaces/game play area Ui/shield icon.png");

            // 1. TopBar içindeki WaveProgressPanel & TimerPanel Kurulumu
            GameObject topBar = GameObject.Find("TopBar");
            if (topBar != null)
            {
                SetupTopBarPanels(topBar, skullSprite, clockSprite);
            }

            // 2. Popups Grubu Kurulumu (GameplayCanvas altında)
            Transform popupsRootTrans = canvas.transform.Find("Popups");
            GameObject popupsRoot;
            if (popupsRootTrans == null)
            {
                popupsRoot = new GameObject("Popups", typeof(RectTransform));
                popupsRoot.transform.SetParent(canvas.transform, false);
                Undo.RegisterCreatedObjectUndo(popupsRoot, "Create Popups Root");
            }
            else
            {
                popupsRoot = popupsRootTrans.gameObject;
            }

            RectTransform popupsRt = popupsRoot.GetComponent<RectTransform>();
            popupsRt.anchorMin = Vector2.zero;
            popupsRt.anchorMax = Vector2.one;
            popupsRt.offsetMin = Vector2.zero;
            popupsRt.offsetMax = Vector2.zero;
            popupsRoot.transform.SetAsLastSibling();

            // 3. Defeat Popup Kurulumu
            DefeatPopupController defeatCtrl = SetupDefeatPopup(popupsRoot, boxSprite, darkBgSprite, redBtnSprite, yellowBtnSprite);

            // 4. Victory Popup Kurulumu
            VictoryPopupController victoryCtrl = SetupVictoryPopup(popupsRoot, boxSprite, darkBgSprite, starOnSprite, starOffSprite, greenBtnSprite, yellowBtnSprite);

            // 5. Seviyelerin Süre ve Düşman Hedefi Dengelemesini Güncelle (Level 1-10)
            BalanceLevelDurations();

            // 6. GameManager Hazırlık Süresini 0 Yap ve Popup Referanslarını Bağla
            GameManager gm = Object.FindAnyObjectByType<GameManager>();
            if (gm != null)
            {
                gm.PreparationDuration = 0f;
                gm.SetPopupReferences(defeatCtrl, victoryCtrl);
                EditorUtility.SetDirty(gm);
            }

            AssetDatabase.SaveAssets();
            EditorSceneManager.MarkSceneDirty(activeScene);
            EditorSceneManager.SaveScene(activeScene);

            Debug.Log("[SetupLevelFlowUIEditor] TAMAMLANDI! Tüm TopBar panelleri, süre sayacı, ilerleme barı ve yaratıcı popuplar Unity Editöründe oluşturuldu ve kaydedildi!");
        }

        private static void SetupTopBarPanels(GameObject topBar, Sprite skullSprite, Sprite clockSprite)
        {
            RectTransform topBarRt = topBar.GetComponent<RectTransform>();

            // 1a. WaveProgressPanel (Orta Alan)
            Transform existingWavePanel = topBar.transform.Find("WaveProgressPanel");
            GameObject wavePanelObj;
            if (existingWavePanel == null)
            {
                wavePanelObj = new GameObject("WaveProgressPanel", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
                wavePanelObj.transform.SetParent(topBar.transform, false);
                Undo.RegisterCreatedObjectUndo(wavePanelObj, "Create WaveProgressPanel");
            }
            else
            {
                wavePanelObj = existingWavePanel.gameObject;
            }

            RectTransform waveRt = wavePanelObj.GetComponent<RectTransform>();
            waveRt.anchorMin = new Vector2(0.34f, 0.15f);
            waveRt.anchorMax = new Vector2(0.66f, 0.85f);
            waveRt.offsetMin = Vector2.zero;
            waveRt.offsetMax = Vector2.zero;

            Image waveBg = wavePanelObj.GetComponent<Image>();
            waveBg.color = new Color(0f, 0f, 0f, 0.55f); // Şık yarı şeffaf panel

            WaveProgressUIController progressController = wavePanelObj.GetComponent<WaveProgressUIController>();
            if (progressController == null)
            {
                progressController = Undo.AddComponent<WaveProgressUIController>(wavePanelObj);
            }

            // Doldurma Çubuğu (Fill Bar)
            Transform fillChild = wavePanelObj.transform.Find("FillBar");
            GameObject fillObj = fillChild != null ? fillChild.gameObject : new GameObject("FillBar", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            fillObj.transform.SetParent(wavePanelObj.transform, false);
            RectTransform fillRt = fillObj.GetComponent<RectTransform>();
            fillRt.anchorMin = new Vector2(0.02f, 0.08f);
            fillRt.anchorMax = new Vector2(0.98f, 0.38f);
            fillRt.offsetMin = Vector2.zero;
            fillRt.offsetMax = Vector2.zero;

            Image fillImg = fillObj.GetComponent<Image>();
            fillImg.type = Image.Type.Filled;
            fillImg.fillMethod = Image.FillMethod.Horizontal;
            fillImg.fillOrigin = 0;
            fillImg.color = new Color(0.2f, 0.85f, 0.35f, 1f);

            // Başlık Yazısı ("SEVİYE 1")
            Transform titleChild = wavePanelObj.transform.Find("WaveTitleText");
            GameObject titleObj = titleChild != null ? titleChild.gameObject : new GameObject("WaveTitleText", typeof(RectTransform), typeof(CanvasRenderer), typeof(TextMeshProUGUI));
            titleObj.transform.SetParent(wavePanelObj.transform, false);
            RectTransform titleRt = titleObj.GetComponent<RectTransform>();
            titleRt.anchorMin = new Vector2(0.02f, 0.48f);
            titleRt.anchorMax = new Vector2(0.50f, 0.98f);
            titleRt.offsetMin = Vector2.zero;
            titleRt.offsetMax = Vector2.zero;

            TextMeshProUGUI titleTmp = titleObj.GetComponent<TextMeshProUGUI>();
            titleTmp.text = "SEVİYE 1";
            titleTmp.enableAutoSizing = true;
            titleTmp.fontSizeMin = 8f;
            titleTmp.fontSizeMax = 12f;
            titleTmp.fontSize = 11f;
            titleTmp.fontStyle = FontStyles.Bold;
            titleTmp.alignment = TextAlignmentOptions.MidlineLeft;
            titleTmp.color = Color.white;

            // Düşman Sayaç Yazısı ("DÜŞMAN: 0 / 4")
            Transform countChild = wavePanelObj.transform.Find("EnemyCountText");
            GameObject countObj = countChild != null ? countChild.gameObject : new GameObject("EnemyCountText", typeof(RectTransform), typeof(CanvasRenderer), typeof(TextMeshProUGUI));
            countObj.transform.SetParent(wavePanelObj.transform, false);
            RectTransform countRt = countObj.GetComponent<RectTransform>();
            countRt.anchorMin = new Vector2(0.52f, 0.48f);
            countRt.anchorMax = new Vector2(0.98f, 0.98f);
            countRt.offsetMin = Vector2.zero;
            countRt.offsetMax = Vector2.zero;

            TextMeshProUGUI countTmp = countObj.GetComponent<TextMeshProUGUI>();
            countTmp.text = "DÜŞMAN: 0 / 4";
            countTmp.enableAutoSizing = true;
            countTmp.fontSizeMin = 8f;
            countTmp.fontSizeMax = 12f;
            countTmp.fontSize = 11f;
            countTmp.fontStyle = FontStyles.Bold;
            countTmp.alignment = TextAlignmentOptions.MidlineRight;
            countTmp.color = new Color(1f, 0.85f, 0.25f, 1f);

            progressController.SetReferences(titleTmp, countTmp, fillImg, null, waveRt);
            EditorUtility.SetDirty(progressController);

            // Eski boş WaveText varsa gizle
            Transform oldWaveText = topBar.transform.Find("WaveText");
            if (oldWaveText != null) oldWaveText.gameObject.SetActive(false);

            // 1b. TimerPanel (Sağ Alan, SettingsBtn'in Solunda)
            Transform existingTimer = topBar.transform.Find("TimerPanel");
            GameObject timerObj;
            if (existingTimer == null)
            {
                timerObj = new GameObject("TimerPanel", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
                timerObj.transform.SetParent(topBar.transform, false);
                Undo.RegisterCreatedObjectUndo(timerObj, "Create TimerPanel");
            }
            else
            {
                timerObj = existingTimer.gameObject;
            }

            RectTransform timerRt = timerObj.GetComponent<RectTransform>();
            timerRt.anchorMin = new Vector2(0.68f, 0.20f);
            timerRt.anchorMax = new Vector2(0.85f, 0.80f);
            timerRt.offsetMin = Vector2.zero;
            timerRt.offsetMax = Vector2.zero;

            Image timerBg = timerObj.GetComponent<Image>();
            timerBg.color = new Color(0.12f, 0.12f, 0.16f, 0.75f);

            LevelTimerController timerController = timerObj.GetComponent<LevelTimerController>();
            if (timerController == null)
            {
                timerController = Undo.AddComponent<LevelTimerController>(timerObj);
            }

            Transform timerTextChild = timerObj.transform.Find("TimerText");
            GameObject timerTextObj = timerTextChild != null ? timerTextChild.gameObject : new GameObject("TimerText", typeof(RectTransform), typeof(CanvasRenderer), typeof(TextMeshProUGUI));
            timerTextObj.transform.SetParent(timerObj.transform, false);
            RectTransform timerTextRt = timerTextObj.GetComponent<RectTransform>();
            timerTextRt.anchorMin = Vector2.zero;
            timerTextRt.anchorMax = Vector2.one;
            timerTextRt.offsetMin = Vector2.zero;
            timerTextRt.offsetMax = Vector2.zero;

            TextMeshProUGUI timerTmp = timerTextObj.GetComponent<TextMeshProUGUI>();
            timerTmp.text = "00:45";
            timerTmp.fontSize = 20f;
            timerTmp.fontStyle = FontStyles.Bold;
            timerTmp.alignment = TextAlignmentOptions.Center;
            timerTmp.color = Color.white;

            timerController.SetReferences(timerTmp, null, null, timerRt);
            EditorUtility.SetDirty(timerController);
        }

        private static void ApplyReadableOutline(TextMeshProUGUI tmp, float width, Color32 color)
        {
            if (tmp == null) return;

            Shadow shadow = tmp.GetComponent<Shadow>();
            if (shadow == null) shadow = tmp.gameObject.AddComponent<Shadow>();
            shadow.effectColor = color;
            shadow.effectDistance = new Vector2(1.5f, -1.5f);
        }

        private static DefeatPopupController SetupDefeatPopup(GameObject parent, Sprite boxSprite, Sprite darkOverlaySprite, Sprite redBtn, Sprite yellowBtn)
        {
            Transform existing = parent.transform.Find("DefeatPopup");
            GameObject root = existing != null ? existing.gameObject : new GameObject("DefeatPopup", typeof(RectTransform));
            root.transform.SetParent(parent.transform, false);

            RectTransform rootRt = root.GetComponent<RectTransform>();
            rootRt.anchorMin = Vector2.zero;
            rootRt.anchorMax = Vector2.one;
            rootRt.offsetMin = Vector2.zero;
            rootRt.offsetMax = Vector2.zero;

            // Karartma Arka Planı (Overlay)
            Transform overlayChild = root.transform.Find("DarkOverlay");
            GameObject overlayObj = overlayChild != null ? overlayChild.gameObject : new GameObject("DarkOverlay", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            overlayObj.transform.SetParent(root.transform, false);
            RectTransform overlayRt = overlayObj.GetComponent<RectTransform>();
            overlayRt.anchorMin = Vector2.zero;
            overlayRt.anchorMax = Vector2.one;
            overlayRt.offsetMin = Vector2.zero;
            overlayRt.offsetMax = Vector2.zero;
            Image overlayImg = overlayObj.GetComponent<Image>();
            overlayImg.color = new Color(0f, 0f, 0f, 0.85f);

            // Ana Kart Kutusu
            Transform cardChild = root.transform.Find("CardBox");
            GameObject cardObj = cardChild != null ? cardChild.gameObject : new GameObject("CardBox", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            cardObj.transform.SetParent(root.transform, false);
            RectTransform cardRt = cardObj.GetComponent<RectTransform>();
            cardRt.anchorMin = new Vector2(0.5f, 0.5f);
            cardRt.anchorMax = new Vector2(0.5f, 0.5f);
            cardRt.sizeDelta = new Vector2(660f, 760f);
            cardRt.anchoredPosition = Vector2.zero;
            Image cardImg = cardObj.GetComponent<Image>();
            if (boxSprite != null) cardImg.sprite = boxSprite;
            cardImg.type = Image.Type.Sliced;
            cardImg.color = new Color(1f, 0.95f, 0.95f, 1f);

            // Başlık: "SAVUNMA ÇÖKTÜ!" (Mavi kurdelenin içinde)
            Transform titleChild = cardObj.transform.Find("TitleText");
            GameObject titleObj = titleChild != null ? titleChild.gameObject : new GameObject("TitleText", typeof(RectTransform), typeof(CanvasRenderer), typeof(TextMeshProUGUI));
            titleObj.transform.SetParent(cardObj.transform, false);
            RectTransform titleRt = titleObj.GetComponent<RectTransform>();
            titleRt.anchoredPosition = new Vector2(0f, 232f);
            titleRt.sizeDelta = new Vector2(320f, 52f);
            TextMeshProUGUI titleTmp = titleObj.GetComponent<TextMeshProUGUI>();
            titleTmp.text = "SAVUNMA ÇÖKTÜ!";
            titleTmp.fontSize = 22f;
            titleTmp.enableAutoSizing = true;
            titleTmp.fontSizeMin = 16f;
            titleTmp.fontSizeMax = 24f;
            titleTmp.fontStyle = FontStyles.Bold;
            titleTmp.alignment = TextAlignmentOptions.Center;
            titleTmp.color = Color.white;
            ApplyReadableOutline(titleTmp, 0.22f, new Color32(15, 25, 60, 255));

            // Yenilgi Sebebi: "Tüm koridorlar yok edildi!"
            Transform reasonChild = cardObj.transform.Find("ReasonText");
            GameObject reasonObj = reasonChild != null ? reasonChild.gameObject : new GameObject("ReasonText", typeof(RectTransform), typeof(CanvasRenderer), typeof(TextMeshProUGUI));
            reasonObj.transform.SetParent(cardObj.transform, false);
            RectTransform reasonRt = reasonObj.GetComponent<RectTransform>();
            reasonRt.anchoredPosition = new Vector2(0f, 155f);
            reasonRt.sizeDelta = new Vector2(500f, 70f);
            TextMeshProUGUI reasonTmp = reasonObj.GetComponent<TextMeshProUGUI>();
            reasonTmp.text = "Tüm aktif koridorlar düşmanlar tarafından yok edildi!";
            reasonTmp.fontSize = 21f;
            reasonTmp.fontStyle = FontStyles.Bold;
            reasonTmp.textWrappingMode = TextWrappingModes.Normal;
            reasonTmp.alignment = TextAlignmentOptions.Center;
            reasonTmp.color = new Color(0.55f, 0.12f, 0.12f, 1f);

            // İstatistikler Alanı
            Transform statsChild = cardObj.transform.Find("StatsText");
            GameObject statsObj = statsChild != null ? statsChild.gameObject : new GameObject("StatsText", typeof(RectTransform), typeof(CanvasRenderer), typeof(TextMeshProUGUI));
            statsObj.transform.SetParent(cardObj.transform, false);
            RectTransform statsRt = statsObj.GetComponent<RectTransform>();
            statsRt.anchoredPosition = new Vector2(0f, 50f);
            statsRt.sizeDelta = new Vector2(500f, 110f);
            TextMeshProUGUI statsTmp = statsObj.GetComponent<TextMeshProUGUI>();
            statsTmp.text = "Öldürülen Düşman: 2 / 4\nSavunulan Süre: 00:42";
            statsTmp.fontSize = 23f;
            statsTmp.fontStyle = FontStyles.Bold;
            statsTmp.alignment = TextAlignmentOptions.Center;
            statsTmp.lineSpacing = 14f;
            statsTmp.color = new Color(0.20f, 0.14f, 0.10f, 1f);

            // Buton: "TEKRAR DENE" (Retry)
            Transform retryBtnChild = cardObj.transform.Find("RetryButton");
            GameObject retryBtnObj = retryBtnChild != null ? retryBtnChild.gameObject : new GameObject("RetryButton", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(Button));
            retryBtnObj.transform.SetParent(cardObj.transform, false);
            RectTransform retryRt = retryBtnObj.GetComponent<RectTransform>();
            retryRt.anchoredPosition = new Vector2(0f, -85f);
            retryRt.sizeDelta = new Vector2(340f, 82f);
            Image retryImg = retryBtnObj.GetComponent<Image>();
            if (redBtn != null) retryImg.sprite = redBtn;
            Button retryBtn = retryBtnObj.GetComponent<Button>();

            Transform retryTxtChild = retryBtnObj.transform.Find("Text");
            GameObject retryTxtObj = retryTxtChild != null ? retryTxtChild.gameObject : new GameObject("Text", typeof(RectTransform), typeof(CanvasRenderer), typeof(TextMeshProUGUI));
            retryTxtObj.transform.SetParent(retryBtnObj.transform, false);
            RectTransform retryTxtRt = retryTxtObj.GetComponent<RectTransform>();
            retryTxtRt.anchorMin = Vector2.zero;
            retryTxtRt.anchorMax = Vector2.one;
            retryTxtRt.offsetMin = Vector2.zero;
            retryTxtRt.offsetMax = Vector2.zero;
            TextMeshProUGUI retryTmp = retryTxtObj.GetComponent<TextMeshProUGUI>();
            retryTmp.text = "TEKRAR DENE";
            retryTmp.fontSize = 24f;
            retryTmp.fontStyle = FontStyles.Bold;
            retryTmp.alignment = TextAlignmentOptions.Center;
            retryTmp.color = Color.white;
            ApplyReadableOutline(retryTmp, 0.2f, new Color32(40, 20, 10, 255));

            // Buton: "MENÜ" (Home)
            Transform homeBtnChild = cardObj.transform.Find("HomeButton");
            GameObject homeBtnObj = homeBtnChild != null ? homeBtnChild.gameObject : new GameObject("HomeButton", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(Button));
            homeBtnObj.transform.SetParent(cardObj.transform, false);
            RectTransform homeRt = homeBtnObj.GetComponent<RectTransform>();
            homeRt.anchoredPosition = new Vector2(0f, -185f);
            homeRt.sizeDelta = new Vector2(280f, 68f);
            Image homeImg = homeBtnObj.GetComponent<Image>();
            if (yellowBtn != null) homeImg.sprite = yellowBtn;
            Button homeBtn = homeBtnObj.GetComponent<Button>();

            Transform homeTxtChild = homeBtnObj.transform.Find("Text");
            GameObject homeTxtObj = homeTxtChild != null ? homeTxtChild.gameObject : new GameObject("Text", typeof(RectTransform), typeof(CanvasRenderer), typeof(TextMeshProUGUI));
            homeTxtObj.transform.SetParent(homeBtnObj.transform, false);
            RectTransform homeTxtRt = homeTxtObj.GetComponent<RectTransform>();
            homeTxtRt.anchorMin = Vector2.zero;
            homeTxtRt.anchorMax = Vector2.one;
            homeTxtRt.offsetMin = Vector2.zero;
            homeTxtRt.offsetMax = Vector2.zero;
            TextMeshProUGUI homeTmp = homeTxtObj.GetComponent<TextMeshProUGUI>();
            homeTmp.text = "ANA MENÜ";
            homeTmp.fontSize = 21f;
            homeTmp.fontStyle = FontStyles.Bold;
            homeTmp.alignment = TextAlignmentOptions.Center;
            homeTmp.color = Color.white;
            ApplyReadableOutline(homeTmp, 0.2f, new Color32(20, 50, 10, 255));

            DefeatPopupController controller = root.GetComponent<DefeatPopupController>();
            if (controller == null)
            {
                controller = Undo.AddComponent<DefeatPopupController>(root);
            }

            controller.SetReferences(root, overlayImg, cardRt, titleTmp, reasonTmp, statsTmp, retryBtn, homeBtn);
            EditorUtility.SetDirty(controller);
            root.SetActive(true); // Awake içinde popupRoot.SetActive(false) ile gizlenecek
            return controller;
        }

        private static VictoryPopupController SetupVictoryPopup(GameObject parent, Sprite boxSprite, Sprite darkOverlaySprite, Sprite starOn, Sprite starOff, Sprite greenBtn, Sprite yellowBtn)
        {
            Transform existing = parent.transform.Find("VictoryPopup");
            GameObject root = existing != null ? existing.gameObject : new GameObject("VictoryPopup", typeof(RectTransform));
            root.transform.SetParent(parent.transform, false);

            RectTransform rootRt = root.GetComponent<RectTransform>();
            rootRt.anchorMin = Vector2.zero;
            rootRt.anchorMax = Vector2.one;
            rootRt.offsetMin = Vector2.zero;
            rootRt.offsetMax = Vector2.zero;

            // Overlay
            Transform overlayChild = root.transform.Find("DarkOverlay");
            GameObject overlayObj = overlayChild != null ? overlayChild.gameObject : new GameObject("DarkOverlay", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            overlayObj.transform.SetParent(root.transform, false);
            RectTransform overlayRt = overlayObj.GetComponent<RectTransform>();
            overlayRt.anchorMin = Vector2.zero;
            overlayRt.anchorMax = Vector2.one;
            overlayRt.offsetMin = Vector2.zero;
            overlayRt.offsetMax = Vector2.zero;
            Image overlayImg = overlayObj.GetComponent<Image>();
            overlayImg.color = new Color(0f, 0f, 0f, 0.85f);

            // Ana Kart Kutusu
            Transform cardChild = root.transform.Find("CardBox");
            GameObject cardObj = cardChild != null ? cardChild.gameObject : new GameObject("CardBox", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            cardObj.transform.SetParent(root.transform, false);
            RectTransform cardRt = cardObj.GetComponent<RectTransform>();
            cardRt.anchorMin = new Vector2(0.5f, 0.5f);
            cardRt.anchorMax = new Vector2(0.5f, 0.5f);
            cardRt.sizeDelta = new Vector2(680f, 860f);
            cardRt.anchoredPosition = Vector2.zero;
            Image cardImg = cardObj.GetComponent<Image>();
            if (boxSprite != null) cardImg.sprite = boxSprite;
            cardImg.type = Image.Type.Sliced;
            cardImg.color = new Color(1f, 1f, 0.95f, 1f);

            // Başlık: "SEVİYE 1 TEMİZLENDİ!" (Mavi kurdelenin içinde)
            Transform titleChild = cardObj.transform.Find("TitleText");
            GameObject titleObj = titleChild != null ? titleChild.gameObject : new GameObject("TitleText", typeof(RectTransform), typeof(CanvasRenderer), typeof(TextMeshProUGUI));
            titleObj.transform.SetParent(cardObj.transform, false);
            RectTransform titleRt = titleObj.GetComponent<RectTransform>();
            titleRt.anchoredPosition = new Vector2(0f, 262f);
            titleRt.sizeDelta = new Vector2(330f, 52f);
            TextMeshProUGUI titleTmp = titleObj.GetComponent<TextMeshProUGUI>();
            titleTmp.text = "SEVİYE 1 TEMİZLENDİ!";
            titleTmp.fontSize = 22f;
            titleTmp.enableAutoSizing = true;
            titleTmp.fontSizeMin = 16f;
            titleTmp.fontSizeMax = 24f;
            titleTmp.fontStyle = FontStyles.Bold;
            titleTmp.alignment = TextAlignmentOptions.Center;
            titleTmp.color = new Color(1f, 0.92f, 0.35f, 1f);
            ApplyReadableOutline(titleTmp, 0.22f, new Color32(15, 25, 60, 255));

            // Rütbe: "KUSURSUZ KOMUTAN!" (İç krem panelin üstünde)
            Transform rankChild = cardObj.transform.Find("RankTitleText");
            GameObject rankObj = rankChild != null ? rankChild.gameObject : new GameObject("RankTitleText", typeof(RectTransform), typeof(CanvasRenderer), typeof(TextMeshProUGUI));
            rankObj.transform.SetParent(cardObj.transform, false);
            RectTransform rankRt = rankObj.GetComponent<RectTransform>();
            rankRt.anchoredPosition = new Vector2(0f, 210f);
            rankRt.sizeDelta = new Vector2(500f, 45f);
            TextMeshProUGUI rankTmp = rankObj.GetComponent<TextMeshProUGUI>();
            rankTmp.text = "KUSURSUZ KOMUTAN!";
            rankTmp.fontSize = 24f;
            rankTmp.fontStyle = FontStyles.Bold;
            rankTmp.alignment = TextAlignmentOptions.Center;
            rankTmp.color = new Color(0.10f, 0.38f, 0.72f, 1f);

            // Yıldızlar Konteyneri (3 Yıldız)
            Transform starsChild = cardObj.transform.Find("StarsContainer");
            GameObject starsObj = starsChild != null ? starsChild.gameObject : new GameObject("StarsContainer", typeof(RectTransform));
            starsObj.transform.SetParent(cardObj.transform, false);
            RectTransform starsRt = starsObj.GetComponent<RectTransform>();
            starsRt.anchoredPosition = new Vector2(0f, 130f);
            starsRt.sizeDelta = new Vector2(340f, 95f);

            Image[] starImages = new Image[3];
            float[] starX = new float[] { -100f, 0f, 100f };
            float[] starY = new float[] { 0f, 12f, 0f };

            for (int i = 0; i < 3; i++)
            {
                Transform sChild = starsObj.transform.Find($"Star_{i + 1}");
                GameObject sObj = sChild != null ? sChild.gameObject : new GameObject($"Star_{i + 1}", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
                sObj.transform.SetParent(starsObj.transform, false);
                RectTransform sRt = sObj.GetComponent<RectTransform>();
                sRt.anchoredPosition = new Vector2(starX[i], starY[i]);
                sRt.sizeDelta = new Vector2(80f, 80f);
                Image sImg = sObj.GetComponent<Image>();
                if (starOn != null) sImg.sprite = starOn;
                starImages[i] = sImg;
            }

            // Başarı Yüzdesi: "Başarı Oranı: %95"
            Transform perfChild = cardObj.transform.Find("PerformanceText");
            GameObject perfObj = perfChild != null ? perfChild.gameObject : new GameObject("PerformanceText", typeof(RectTransform), typeof(CanvasRenderer), typeof(TextMeshProUGUI));
            perfObj.transform.SetParent(cardObj.transform, false);
            RectTransform perfRt = perfObj.GetComponent<RectTransform>();
            perfRt.anchoredPosition = new Vector2(0f, 48f);
            perfRt.sizeDelta = new Vector2(500f, 42f);
            TextMeshProUGUI perfTmp = perfObj.GetComponent<TextMeshProUGUI>();
            perfTmp.text = "Başarı Oranı: %95";
            perfTmp.fontSize = 23f;
            perfTmp.fontStyle = FontStyles.Bold;
            perfTmp.alignment = TextAlignmentOptions.Center;
            perfTmp.color = new Color(0.18f, 0.13f, 0.09f, 1f);

            // Detaylar: Koridor & Süre
            Transform lanesChild = cardObj.transform.Find("LanesInfoText");
            GameObject lanesObj = lanesChild != null ? lanesChild.gameObject : new GameObject("LanesInfoText", typeof(RectTransform), typeof(CanvasRenderer), typeof(TextMeshProUGUI));
            lanesObj.transform.SetParent(cardObj.transform, false);
            RectTransform lanesRt = lanesObj.GetComponent<RectTransform>();
            lanesRt.anchoredPosition = new Vector2(0f, 5f);
            lanesRt.sizeDelta = new Vector2(520f, 34f);
            TextMeshProUGUI lanesTmp = lanesObj.GetComponent<TextMeshProUGUI>();
            lanesTmp.text = "Sağlam Koridor: 6 / 6 (+120 Altın)";
            lanesTmp.fontSize = 19f;
            lanesTmp.fontStyle = FontStyles.Bold;
            lanesTmp.alignment = TextAlignmentOptions.Center;
            lanesTmp.color = new Color(0.28f, 0.22f, 0.17f, 1f);

            Transform timeChild = cardObj.transform.Find("TimeInfoText");
            GameObject timeObj = timeChild != null ? timeChild.gameObject : new GameObject("TimeInfoText", typeof(RectTransform), typeof(CanvasRenderer), typeof(TextMeshProUGUI));
            timeObj.transform.SetParent(cardObj.transform, false);
            RectTransform timeRt = timeObj.GetComponent<RectTransform>();
            timeRt.anchoredPosition = new Vector2(0f, -32f);
            timeRt.sizeDelta = new Vector2(520f, 34f);
            TextMeshProUGUI timeTmp = timeObj.GetComponent<TextMeshProUGUI>();
            timeTmp.text = "Kalan Süre: 00:22 (+55 Altın)";
            timeTmp.fontSize = 19f;
            timeTmp.fontStyle = FontStyles.Bold;
            timeTmp.alignment = TextAlignmentOptions.Center;
            timeTmp.color = new Color(0.28f, 0.22f, 0.17f, 1f);

            // Ödül Özeti: "+280 Altın, +1 Elmas"
            Transform rewardsChild = cardObj.transform.Find("RewardSummaryText");
            GameObject rewardsObj = rewardsChild != null ? rewardsChild.gameObject : new GameObject("RewardSummaryText", typeof(RectTransform), typeof(CanvasRenderer), typeof(TextMeshProUGUI));
            rewardsObj.transform.SetParent(cardObj.transform, false);
            RectTransform rewardsRt = rewardsObj.GetComponent<RectTransform>();
            rewardsRt.anchoredPosition = new Vector2(0f, -82f);
            rewardsRt.sizeDelta = new Vector2(520f, 48f);
            TextMeshProUGUI rewardsTmp = rewardsObj.GetComponent<TextMeshProUGUI>();
            rewardsTmp.text = "+280 Altın, +1 Elmas";
            rewardsTmp.fontSize = 25f;
            rewardsTmp.fontStyle = FontStyles.Bold;
            rewardsTmp.alignment = TextAlignmentOptions.Center;
            rewardsTmp.color = new Color(0.72f, 0.36f, 0.0f, 1f);

            // Buton: "SONRAKİ SEVİYE"
            Transform nextBtnChild = cardObj.transform.Find("NextLevelButton");
            GameObject nextBtnObj = nextBtnChild != null ? nextBtnChild.gameObject : new GameObject("NextLevelButton", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(Button));
            nextBtnObj.transform.SetParent(cardObj.transform, false);
            RectTransform nextRt = nextBtnObj.GetComponent<RectTransform>();
            nextRt.anchoredPosition = new Vector2(0f, -165f);
            nextRt.sizeDelta = new Vector2(360f, 84f);
            Image nextImg = nextBtnObj.GetComponent<Image>();
            if (greenBtn != null) nextImg.sprite = greenBtn;
            Button nextBtn = nextBtnObj.GetComponent<Button>();

            Transform nextTxtChild = nextBtnObj.transform.Find("Text");
            GameObject nextTxtObj = nextTxtChild != null ? nextTxtChild.gameObject : new GameObject("Text", typeof(RectTransform), typeof(CanvasRenderer), typeof(TextMeshProUGUI));
            nextTxtObj.transform.SetParent(nextBtnObj.transform, false);
            RectTransform nextTxtRt = nextTxtObj.GetComponent<RectTransform>();
            nextTxtRt.anchorMin = Vector2.zero;
            nextTxtRt.anchorMax = Vector2.one;
            nextTxtRt.offsetMin = Vector2.zero;
            nextTxtRt.offsetMax = Vector2.zero;
            TextMeshProUGUI nextTmp = nextTxtObj.GetComponent<TextMeshProUGUI>();
            nextTmp.text = "SONRAKİ SEVİYE";
            nextTmp.fontSize = 23f;
            nextTmp.fontStyle = FontStyles.Bold;
            nextTmp.alignment = TextAlignmentOptions.Center;
            nextTmp.color = Color.white;
            ApplyReadableOutline(nextTmp, 0.2f, new Color32(40, 20, 10, 255));

            // Buton: "TEKRAR ET"
            Transform retryBtnChild = cardObj.transform.Find("RetryButton");
            GameObject retryBtnObj = retryBtnChild != null ? retryBtnChild.gameObject : new GameObject("RetryButton", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(Button));
            retryBtnObj.transform.SetParent(cardObj.transform, false);
            RectTransform retryRt = retryBtnObj.GetComponent<RectTransform>();
            retryRt.anchoredPosition = new Vector2(0f, -260f);
            retryRt.sizeDelta = new Vector2(260f, 62f);
            Image retryImg = retryBtnObj.GetComponent<Image>();
            if (yellowBtn != null) retryImg.sprite = yellowBtn;
            Button retryBtn = retryBtnObj.GetComponent<Button>();

            Transform retryTxtChild = retryBtnObj.transform.Find("Text");
            GameObject retryTxtObj = retryTxtChild != null ? retryTxtChild.gameObject : new GameObject("Text", typeof(RectTransform), typeof(CanvasRenderer), typeof(TextMeshProUGUI));
            retryTxtObj.transform.SetParent(retryBtnObj.transform, false);
            RectTransform retryTxtRt = retryTxtObj.GetComponent<RectTransform>();
            retryTxtRt.anchorMin = Vector2.zero;
            retryTxtRt.anchorMax = Vector2.one;
            retryTxtRt.offsetMin = Vector2.zero;
            retryTxtRt.offsetMax = Vector2.zero;
            TextMeshProUGUI retryTmp = retryTxtObj.GetComponent<TextMeshProUGUI>();
            retryTmp.text = "TEKRAR ET";
            retryTmp.fontSize = 20f;
            retryTmp.fontStyle = FontStyles.Bold;
            retryTmp.alignment = TextAlignmentOptions.Center;
            retryTmp.color = Color.white;
            ApplyReadableOutline(retryTmp, 0.2f, new Color32(20, 50, 10, 255));

            VictoryPopupController controller = root.GetComponent<VictoryPopupController>();
            if (controller == null)
            {
                controller = Undo.AddComponent<VictoryPopupController>(root);
            }

            controller.SetReferences(
                root, overlayImg, cardRt, titleTmp, rankTmp, starImages,
                starOn, starOff, perfTmp, lanesTmp, timeTmp, rewardsTmp,
                nextBtn, retryBtn
            );

            EditorUtility.SetDirty(controller);
            root.SetActive(true); // Awake içinde popupRoot.SetActive(false) ile gizlenecek
            return controller;
        }

        private static void BalanceLevelDurations()
        {
            float[] balancedTimes = new float[] { 45f, 50f, 55f, 60f, 75f, 65f, 70f, 75f, 80f, 95f };
            int[] balancedEnemies = new int[] { 14, 16, 18, 20, 24, 24, 26, 28, 30, 34 };
            int[] balancedWaves = new int[] { 4, 4, 4, 5, 5, 5, 5, 6, 6, 6 };

            for (int i = 1; i <= 10; i++)
            {
                string path = $"Assets/Resources/ScriptableObjects/Levels/GameplayData_Level{i:D2}.asset";
                GameplayData gd = AssetDatabase.LoadAssetAtPath<GameplayData>(path);
                if (gd != null)
                {
                    gd.TimeLimit = balancedTimes[i - 1];
                    gd.EnemyCount = balancedEnemies[i - 1];
                    gd.WaveCount = balancedWaves[i - 1];
                    EditorUtility.SetDirty(gd);
                    Debug.Log($"[SetupLevelFlowUIEditor] Seviye {i} ({gd.name}) dengelendi: Süre {balancedTimes[i - 1]}s, Düşman {balancedEnemies[i - 1]} adet, Dalga: {balancedWaves[i - 1]} adet.");
                }
            }
        }
    }
}
