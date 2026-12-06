using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;
using TMPro;
using UI;

namespace Game.Editor
{
    /// <summary>
    /// Trail.unity sahnesinde oyunun cartoon stiline uygun Pause ikonu PNG'sini üretir,
    /// TopBar'a Pause butonunu yerleştirir ve Hesabı Sil özellikli Pause ekranını kurar.
    /// </summary>
    public static class SetupPauseUIEditor
    {
        private const string PauseIconPath = "Assets/Picture/User interfaces/game play area Ui/pause icon.png";
        private const string PauseIconPressedPath = "Assets/Picture/User interfaces/game play area Ui/pause icon pressed.png";

        [MenuItem("Tools/Setup Pause Button and Screen In Trail Scene")]
        public static void Execute()
        {
            Debug.Log("[SetupPauseUIEditor] Pause ikonu, Pause butonu ve Pause ekranı Trail.unity sahnesinde kuruluyor...");

            // 1. Oyunun cartoon stiline uygun Pause ikonu PNG'lerini üret (yoksa veya yenilemek için)
            Sprite pauseSprite = GenerateCartoonPauseIconSprite(PauseIconPath, pressed: false);
            Sprite pausePressedSprite = GenerateCartoonPauseIconSprite(PauseIconPressedPath, pressed: true);

            // 2. Trail.unity sahnesini aç
            var scene = EditorSceneManager.OpenScene("Assets/Scenes/Trail.unity", OpenSceneMode.Single);

            GameObject gameplayCanvasObj = GameObject.Find("GameplayCanvas");
            Canvas canvas = gameplayCanvasObj != null ? gameplayCanvasObj.GetComponent<Canvas>() : Object.FindAnyObjectByType<Canvas>();
            if (canvas == null)
            {
                Debug.LogError("[SetupPauseUIEditor] Sahnede GameplayCanvas bulunamadı!");
                return;
            }

            // 3. TopBar yerleşimini düzenle ve PauseBtn ekle
            GameObject topBar = GameObject.Find("TopBar");
            if (topBar == null)
            {
                Debug.LogError("[SetupPauseUIEditor] Sahnede TopBar bulunamadı!");
                return;
            }

            AdjustTopBarLayout(topBar);
            Button pauseBtn = CreateOrUpdatePauseButton(topBar, pauseSprite, pausePressedSprite);

            // 4. Popups kökünü bul veya oluştur
            Transform popupsTrans = canvas.transform.Find("Popups");
            GameObject popupsRoot = popupsTrans != null ? popupsTrans.gameObject : new GameObject("Popups", typeof(RectTransform));
            if (popupsTrans == null)
            {
                popupsRoot.transform.SetParent(canvas.transform, false);
                Undo.RegisterCreatedObjectUndo(popupsRoot, "Create Popups Root");
            }
            StretchFull(popupsRoot.GetComponent<RectTransform>());
            popupsRoot.transform.SetAsLastSibling();

            // 5. PauseMenuController bileşenini her zaman aktif bir yöneticiye (Popups kökü) ekle
            PauseMenuController pauseCtrl = popupsRoot.GetComponent<PauseMenuController>() ?? popupsRoot.AddComponent<PauseMenuController>();

            // 6. PauseScreen / PausePanel tasarımını oluştur
            BuildPausePanel(popupsRoot, pauseCtrl, pauseBtn);

            EditorUtility.SetDirty(pauseCtrl);
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            AssetDatabase.SaveAssets();

            Debug.Log("[SetupPauseUIEditor] TAMAMLANDI! Pause ikonu, PauseBtn ve PausePanel Trail.unity içine başarıyla kaydedildi.");
        }

        private static void AdjustTopBarLayout(GameObject topBar)
        {
            SetAnchorsIfFound(topBar.transform, "CoinBG", new Vector2(0.03f, 0.25f), new Vector2(0.30f, 0.75f));
            SetAnchorsIfFound(topBar.transform, "WaveProgressPanel", new Vector2(0.315f, 0.15f), new Vector2(0.595f, 0.85f));
            SetAnchorsIfFound(topBar.transform, "TimerPanel", new Vector2(0.61f, 0.20f), new Vector2(0.76f, 0.80f));

            Transform settingsTrans = topBar.transform.Find("SettingsBtn");
            if (settingsTrans != null)
            {
                RectTransform rt = settingsTrans.GetComponent<RectTransform>();
                rt.anchorMin = new Vector2(0.775f, 0.15f);
                rt.anchorMax = new Vector2(0.875f, 0.85f);
                rt.pivot = new Vector2(0.5f, 0.5f);
                rt.anchoredPosition = Vector2.zero;
                rt.sizeDelta = Vector2.zero;
                rt.offsetMin = Vector2.zero;
                rt.offsetMax = Vector2.zero;
            }
        }

        private static Button CreateOrUpdatePauseButton(GameObject topBar, Sprite normalSprite, Sprite pressedSprite)
        {
            Transform existing = topBar.transform.Find("PauseBtn");
            GameObject btnObj = existing != null
                ? existing.gameObject
                : new GameObject("PauseBtn", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(Button));

            btnObj.transform.SetParent(topBar.transform, false);
            btnObj.transform.SetAsLastSibling();

            RectTransform rt = btnObj.GetComponent<RectTransform>();
            rt.anchorMin = new Vector2(0.885f, 0.15f);
            rt.anchorMax = new Vector2(0.985f, 0.85f);
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = Vector2.zero;
            rt.sizeDelta = Vector2.zero;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;

            Image img = btnObj.GetComponent<Image>();
            img.sprite = normalSprite;
            img.color = Color.white;
            img.preserveAspect = true;
            img.raycastTarget = true;

            Button btn = btnObj.GetComponent<Button>();
            if (pressedSprite != null)
            {
                btn.transition = Selectable.Transition.SpriteSwap;
                SpriteState ss = btn.spriteState;
                ss.pressedSprite = pressedSprite;
                btn.spriteState = ss;
            }

            return btn;
        }

        private static void BuildPausePanel(GameObject popupsRoot, PauseMenuController ctrl, Button pauseBtn)
        {
            Transform old = popupsRoot.transform.Find("PausePanel");
            if (old != null)
            {
                Object.DestroyImmediate(old.gameObject);
            }

            Sprite darkBgSprite = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Picture/User interfaces/Shopping popup/dark background.png");
            Sprite boxSprite = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Picture/User interfaces/Shopping popup/store box bg.png");
            if (boxSprite == null) boxSprite = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Picture/User interfaces/wave cleared popup/wave cleared box.png");

            Sprite greenBtn = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Picture/User interfaces/game play area Ui/btn 04.png");
            Sprite greenBtnPressed = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Picture/User interfaces/game play area Ui/btn04 pressed.png");
            Sprite yellowBtn = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Picture/User interfaces/game play area Ui/btn02.png");
            Sprite yellowBtnPressed = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Picture/User interfaces/game play area Ui/btn02 pressed.png");
            Sprite redBtn = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Picture/User interfaces/game play area Ui/btn05.png");
            Sprite redBtnPressed = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Picture/User interfaces/game play area Ui/btn05 pressed.png");
            Sprite closeSprite = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Picture/User interfaces/Shopping popup/close btn pressed.png");
            TMP_FontAsset font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>("Assets/TextMesh Pro/Resources/Fonts & Materials/LiberationSans SDF.asset");

            // Root overlay
            GameObject panelObj = new GameObject("PausePanel", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            panelObj.transform.SetParent(popupsRoot.transform, false);
            StretchFull(panelObj.GetComponent<RectTransform>());
            Image overlayImg = panelObj.GetComponent<Image>();
            overlayImg.sprite = darkBgSprite;
            overlayImg.color = new Color(0f, 0f, 0f, 0.72f);
            overlayImg.raycastTarget = true;

            // Main Cartoon Card
            GameObject cardObj = new GameObject("Card", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            cardObj.transform.SetParent(panelObj.transform, false);
            RectTransform cardRt = cardObj.GetComponent<RectTransform>();
            cardRt.anchorMin = new Vector2(0.10f, 0.22f);
            cardRt.anchorMax = new Vector2(0.90f, 0.78f);
            cardRt.offsetMin = Vector2.zero;
            cardRt.offsetMax = Vector2.zero;
            Image cardImg = cardObj.GetComponent<Image>();
            cardImg.sprite = boxSprite;
            cardImg.type = Image.Type.Simple;
            cardImg.color = Color.white;

            // Header Banner / Title
            TextMeshProUGUI titleTmp = CreateTMP("TitleText", cardObj.transform, "OYUN DURAKLATILDI", 42f, Color.white, font);
            SetRectAnchors(titleTmp.rectTransform, new Vector2(0.12f, 0.80f), new Vector2(0.88f, 0.93f));
            titleTmp.outlineWidth = 0.22f;
            titleTmp.outlineColor = new Color32(45, 25, 10, 255);

            // Account Info Label
            TextMeshProUGUI accInfoTmp = CreateTMP("AccountInfoText", cardObj.transform, "Hesap: Yerel Oturum", 24f, new Color(0.25f, 0.18f, 0.10f, 1f), font);
            SetRectAnchors(accInfoTmp.rectTransform, new Vector2(0.12f, 0.71f), new Vector2(0.88f, 0.79f));

            // Close (X) Button
            Button closeBtn = CreateCartoonButton("CloseBtn", cardObj.transform, closeSprite, null, "", 28f, font,
                new Vector2(0.86f, 0.86f), new Vector2(0.98f, 0.98f));
            closeBtn.image.preserveAspect = true;

            // Devam Et (Resume) Button
            Button resumeBtn = CreateCartoonButton("ResumeBtn", cardObj.transform, greenBtn, greenBtnPressed, "DEVAM ET", 34f, font,
                new Vector2(0.16f, 0.50f), new Vector2(0.84f, 0.66f));

            // Yeniden Başlat (Restart) Button
            Button restartBtn = CreateCartoonButton("RestartBtn", cardObj.transform, yellowBtn, yellowBtnPressed, "YENİDEN BAŞLAT", 32f, font,
                new Vector2(0.16f, 0.31f), new Vector2(0.84f, 0.47f));

            // Hesabı Sil (Delete Account) Button
            Button deleteBtn = CreateCartoonButton("DeleteAccountBtn", cardObj.transform, redBtn, redBtnPressed, "HESABI SİL", 30f, font,
                new Vector2(0.16f, 0.11f), new Vector2(0.84f, 0.26f));

            // Confirmation Overlay inside PausePanel
            GameObject confirmObj = new GameObject("ConfirmDeletePanel", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            confirmObj.transform.SetParent(panelObj.transform, false);
            StretchFull(confirmObj.GetComponent<RectTransform>());
            Image confirmOverlay = confirmObj.GetComponent<Image>();
            confirmOverlay.sprite = darkBgSprite;
            confirmOverlay.color = new Color(0f, 0f, 0f, 0.80f);
            confirmOverlay.raycastTarget = true;

            GameObject confirmCard = new GameObject("ConfirmCard", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            confirmCard.transform.SetParent(confirmObj.transform, false);
            RectTransform confirmCardRt = confirmCard.GetComponent<RectTransform>();
            confirmCardRt.anchorMin = new Vector2(0.12f, 0.30f);
            confirmCardRt.anchorMax = new Vector2(0.88f, 0.70f);
            confirmCardRt.offsetMin = Vector2.zero;
            confirmCardRt.offsetMax = Vector2.zero;
            Image confirmCardImg = confirmCard.GetComponent<Image>();
            confirmCardImg.sprite = boxSprite;
            confirmCardImg.color = Color.white;

            TextMeshProUGUI confirmTitle = CreateTMP("ConfirmTitle", confirmCard.transform, "HESABI SİL?", 38f, new Color(0.95f, 0.22f, 0.2f, 1f), font);
            SetRectAnchors(confirmTitle.rectTransform, new Vector2(0.10f, 0.72f), new Vector2(0.90f, 0.90f));
            confirmTitle.outlineWidth = 0.20f;
            confirmTitle.outlineColor = new Color32(35, 15, 15, 255);

            TextMeshProUGUI statusText = CreateTMP("DeleteStatusText", confirmCard.transform,
                "Hesabınız, bulut ve yerel tüm ilerlemeniz kalıcı olarak silinecek. Emin misiniz?",
                24f, new Color(0.22f, 0.16f, 0.12f, 1f), font);
            statusText.textWrappingMode = TextWrappingModes.Normal;
            SetRectAnchors(statusText.rectTransform, new Vector2(0.10f, 0.36f), new Vector2(0.90f, 0.70f));

            Button confirmYesBtn = CreateCartoonButton("ConfirmDeleteYesBtn", confirmCard.transform, redBtn, redBtnPressed, "EVET, SİL", 28f, font,
                new Vector2(0.08f, 0.10f), new Vector2(0.47f, 0.30f));

            Button confirmCancelBtn = CreateCartoonButton("ConfirmDeleteCancelBtn", confirmCard.transform, greenBtn, greenBtnPressed, "VAZGEÇ", 28f, font,
                new Vector2(0.53f, 0.10f), new Vector2(0.92f, 0.30f));

            confirmObj.SetActive(false);
            panelObj.SetActive(false);

            ctrl.SetReferences(
                pauseBtn,
                panelObj,
                resumeBtn,
                closeBtn,
                restartBtn,
                deleteBtn,
                accInfoTmp,
                confirmObj,
                confirmYesBtn,
                confirmCancelBtn,
                statusText);
        }

        private static Sprite GenerateCartoonPauseIconSprite(string assetPath, bool pressed)
        {
            const int size = 158;
            Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            float center = (size - 1) * 0.5f;
            float outerRadius = size * 0.455f;
            float borderThickness = 6.5f;
            float innerRadius = outerRadius - borderThickness;

            Color borderColor = new Color32(78, 42, 22, 255);
            Color topGrad = pressed ? new Color32(232, 148, 38, 255) : new Color32(255, 206, 72, 255);
            Color bottomGrad = pressed ? new Color32(198, 102, 18, 255) : new Color32(244, 142, 32, 255);
            Color highlightColor = new Color32(255, 245, 195, 110);
            Color barColor = new Color32(255, 252, 240, 255);
            Color barOutline = new Color32(82, 42, 18, 255);

            // Pause bar geometri (iki dikey yuvarlatılmış çubuk)
            float barWidth = 18f;
            float barHeight = 56f;
            float barGap = 18f;
            float barRadius = 6f;
            float leftBarCx = center - (barGap * 0.5f + barWidth * 0.5f);
            float rightBarCx = center + (barGap * 0.5f + barWidth * 0.5f);
            float barCy = pressed ? center - 3f : center;

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float dx = x - center;
                    float dy = y - center;
                    float dist = Mathf.Sqrt(dx * dx + dy * dy);

                    if (dist > outerRadius + 1f)
                    {
                        tex.SetPixel(x, y, Color.clear);
                        continue;
                    }

                    float outerAlpha = Mathf.Clamp01(outerRadius + 0.5f - dist);
                    Color pixel;

                    if (dist > innerRadius)
                    {
                        pixel = borderColor;
                    }
                    else
                    {
                        float t = Mathf.Clamp01((y - (center - innerRadius)) / (innerRadius * 2f));
                        pixel = Color.Lerp(bottomGrad, topGrad, t);

                        // Üst yarım ay parlaklığı
                        float highlightDist = Vector2.Distance(new Vector2(x, y), new Vector2(center, center + innerRadius * 0.38f));
                        if (highlightDist < innerRadius * 0.62f && y > center + 6f)
                        {
                            float hStrength = Mathf.Clamp01(1f - highlightDist / (innerRadius * 0.62f)) * 0.45f;
                            pixel = Color.Lerp(pixel, highlightColor, hStrength);
                        }
                    }

                    // Pause çubukları + gölge/kontur
                    float dLeft = SignedDistRoundedBox(x - leftBarCx, y - barCy, barWidth * 0.5f, barHeight * 0.5f, barRadius);
                    float dRight = SignedDistRoundedBox(x - rightBarCx, y - barCy, barWidth * 0.5f, barHeight * 0.5f, barRadius);
                    float dBar = Mathf.Min(dLeft, dRight);

                    float dLeftShadow = SignedDistRoundedBox(x - leftBarCx, y - (barCy - 4f), barWidth * 0.5f, barHeight * 0.5f, barRadius);
                    float dRightShadow = SignedDistRoundedBox(x - rightBarCx, y - (barCy - 4f), barWidth * 0.5f, barHeight * 0.5f, barRadius);
                    float dShadow = Mathf.Min(dLeftShadow, dRightShadow);

                    if (dBar <= 0f)
                    {
                        pixel = barColor;
                    }
                    else if (dBar <= 3.5f || dShadow <= 2.5f)
                    {
                        float edgeBlend = dBar <= 3.5f
                            ? Mathf.Clamp01(1f - dBar / 3.5f)
                            : Mathf.Clamp01(1f - dShadow / 2.5f) * 0.65f;
                        pixel = Color.Lerp(pixel, barOutline, Mathf.Max(edgeBlend, dBar <= 2.2f ? 1f : 0f));
                    }

                    pixel.a *= outerAlpha;
                    tex.SetPixel(x, y, pixel);
                }
            }

            tex.Apply();
            string fullPath = Path.GetFullPath(assetPath);
            string dir = Path.GetDirectoryName(fullPath);
            if (!string.IsNullOrEmpty(dir)) Directory.CreateDirectory(dir);
            File.WriteAllBytes(fullPath, tex.EncodeToPNG());
            Object.DestroyImmediate(tex);

            AssetDatabase.ImportAsset(assetPath, ImportAssetOptions.ForceUpdate);
            TextureImporter importer = AssetImporter.GetAtPath(assetPath) as TextureImporter;
            if (importer != null)
            {
                importer.textureType = TextureImporterType.Sprite;
                importer.spriteImportMode = SpriteImportMode.Single;
                importer.alphaIsTransparency = true;
                importer.SaveAndReimport();
            }

            return AssetDatabase.LoadAssetAtPath<Sprite>(assetPath);
        }

        private static float SignedDistRoundedBox(float px, float py, float halfW, float halfH, float r)
        {
            float qx = Mathf.Abs(px) - (halfW - r);
            float qy = Mathf.Abs(py) - (halfH - r);
            float outside = Mathf.Sqrt(Mathf.Max(qx, 0f) * Mathf.Max(qx, 0f) + Mathf.Max(qy, 0f) * Mathf.Max(qy, 0f));
            float inside = Mathf.Min(Mathf.Max(qx, qy), 0f);
            return outside + inside - r;
        }

        private static Button CreateCartoonButton(
            string name,
            Transform parent,
            Sprite normalSprite,
            Sprite pressedSprite,
            string label,
            float fontSize,
            TMP_FontAsset font,
            Vector2 anchorMin,
            Vector2 anchorMax)
        {
            GameObject obj = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(Button));
            obj.transform.SetParent(parent, false);
            SetRectAnchors(obj.GetComponent<RectTransform>(), anchorMin, anchorMax);

            Image img = obj.GetComponent<Image>();
            img.sprite = normalSprite;
            img.type = Image.Type.Simple;
            img.color = Color.white;

            Button btn = obj.GetComponent<Button>();
            if (pressedSprite != null)
            {
                btn.transition = Selectable.Transition.SpriteSwap;
                SpriteState ss = btn.spriteState;
                ss.pressedSprite = pressedSprite;
                btn.spriteState = ss;
            }

            if (!string.IsNullOrEmpty(label))
            {
                TextMeshProUGUI tmp = CreateTMP("Label", obj.transform, label, fontSize, Color.white, font);
                SetRectAnchors(tmp.rectTransform, new Vector2(0.08f, 0.12f), new Vector2(0.92f, 0.88f));
                tmp.outlineWidth = 0.20f;
                tmp.outlineColor = new Color32(30, 20, 15, 255);
            }

            return btn;
        }

        private static TextMeshProUGUI CreateTMP(string name, Transform parent, string text, float fontSize, Color color, TMP_FontAsset font)
        {
            GameObject obj = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(TextMeshProUGUI));
            obj.transform.SetParent(parent, false);
            TextMeshProUGUI tmp = obj.GetComponent<TextMeshProUGUI>();
            if (font != null) tmp.font = font;
            tmp.text = text;
            tmp.fontSize = fontSize;
            tmp.enableAutoSizing = true;
            tmp.fontSizeMin = 14f;
            tmp.fontSizeMax = fontSize;
            tmp.fontStyle = FontStyles.Bold;
            tmp.alignment = TextAlignmentOptions.Center;
            tmp.color = color;
            tmp.raycastTarget = false;
            return tmp;
        }

        private static void SetAnchorsIfFound(Transform parent, string childName, Vector2 min, Vector2 max)
        {
            Transform child = parent.Find(childName);
            if (child != null && child is RectTransform rt)
            {
                SetRectAnchors(rt, min, max);
            }
        }

        private static void SetRectAnchors(RectTransform rt, Vector2 min, Vector2 max)
        {
            rt.anchorMin = min;
            rt.anchorMax = max;
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = Vector2.zero;
            rt.sizeDelta = Vector2.zero;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;
        }

        private static void StretchFull(RectTransform rt)
        {
            SetRectAnchors(rt, Vector2.zero, Vector2.one);
        }
    }
}
