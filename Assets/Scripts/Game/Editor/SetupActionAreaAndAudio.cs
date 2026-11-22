using UnityEngine;
using UnityEngine.UI;
using UnityEditor;
using UnityEditor.SceneManagement;
using TMPro;
using Game;
using UI;

namespace Game.Editor
{
    public static class SetupActionAreaAndAudio
    {
        [MenuItem("Tools/Setup Action Area And Audio In Scene")]
        public static void Execute()
        {
            Debug.Log("[SetupActionAreaAndAudio] ActionArea UI ve AudioManager kurulumu başlatılıyor...");

            var activeScene = EditorSceneManager.OpenScene("Assets/Scenes/Trail.unity", OpenSceneMode.Single);

            // 1. Sprite ve Ses Kaynaklarını Yükle
            Sprite btn01 = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Picture/User interfaces/game play area Ui/btn01.png");
            Sprite btn01Pressed = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Picture/User interfaces/game play area Ui/btn01 pressed.png");
            Sprite btn02 = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Picture/User interfaces/game play area Ui/btn02.png");
            Sprite btn02Pressed = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Picture/User interfaces/game play area Ui/btn02 pressed.png");
            Sprite btn03 = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Picture/User interfaces/game play area Ui/btn03.png");
            Sprite btn03Pressed = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Picture/User interfaces/game play area Ui/btn03 pressed.png");
            Sprite btn04 = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Picture/User interfaces/game play area Ui/btn 04.png");
            Sprite btn04Pressed = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Picture/User interfaces/game play area Ui/btn04 pressed.png");

            Sprite storeIcon = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Picture/User interfaces/game play area Ui/store icon.png");
            Sprite shieldIcon = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Picture/User interfaces/game play area Ui/shield icon.png");
            Sprite binIcon = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Picture/User interfaces/game play area Ui/bin icon.png");
            Sprite gun01Idle = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Picture/Guns/Gun01/Idle/Gun01-Idle_0.png");
            Sprite gridSprite = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Picture/User interfaces/Grid_2.png");

            Sprite soundOn = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Picture/User interfaces/game play area Ui/sound on.png");
            Sprite soundOff = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Picture/User interfaces/game play area Ui/sound off .png");

            AudioClip bgmClip = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Resources/Audio/BGM_Gameplay.wav");
            TMP_FontAsset tmpFont = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>("Assets/TextMesh Pro/Resources/Fonts & Materials/LiberationSans SDF.asset");

            // 2. Sahnedeki root seviyesindeki yetim ActionArea'ları temizle
            foreach (var rootObj in activeScene.GetRootGameObjects())
            {
                if (rootObj.name == "ActionArea")
                {
                    Debug.Log("[SetupActionAreaAndAudio] Root seviyesindeki yetim ActionArea siliniyor: " + rootObj.name);
                    Object.DestroyImmediate(rootObj);
                }
            }

            // BottomArea altındaki doğru ActionArea nesnesini bul veya oluştur
            GameObject bottomArea = GameObject.Find("BottomArea");
            if (bottomArea == null)
            {
                Debug.LogError("[SetupActionAreaAndAudio] BottomArea bulunamadı!");
                return;
            }

            Transform actionAreaTrans = bottomArea.transform.Find("ActionArea");
            GameObject actionArea = actionAreaTrans != null ? actionAreaTrans.gameObject : null;
            if (actionArea == null)
            {
                actionArea = new GameObject("ActionArea", typeof(RectTransform));
                actionArea.transform.SetParent(bottomArea.transform, false);
            }
            actionArea.transform.SetAsLastSibling();

            RectTransform actionAreaRt = actionArea.GetComponent<RectTransform>();
            actionAreaRt.anchorMin = new Vector2(0.02f, 0.02f);
            actionAreaRt.anchorMax = new Vector2(0.98f, 0.25f);
            actionAreaRt.offsetMin = Vector2.zero;
            actionAreaRt.offsetMax = Vector2.zero;
            actionAreaRt.pivot = new Vector2(0.5f, 0.5f);
            actionAreaRt.localScale = Vector3.one;

            // ActionAreaController bileşenini bağla
            ActionAreaController areaController = actionArea.GetComponent<ActionAreaController>() ?? actionArea.AddComponent<ActionAreaController>();

            // 3. ShopBtn (Buton 1 - Turuncu / Store)
            Transform shopTrans = actionArea.transform.Find("ShopBtn");
            GameObject shopObj = shopTrans != null ? shopTrans.gameObject : new GameObject("ShopBtn", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(Button));
            shopObj.transform.SetParent(actionArea.transform, false);
            RectTransform shopRt = shopObj.GetComponent<RectTransform>();
            shopRt.anchorMin = new Vector2(0.02f, 0.06f);
            shopRt.anchorMax = new Vector2(0.20f, 0.94f);
            shopRt.offsetMin = Vector2.zero;
            shopRt.offsetMax = Vector2.zero;
            shopRt.pivot = new Vector2(0.5f, 0.5f);
            shopRt.localScale = Vector3.one;

            RectMask2D shopMask = shopObj.GetComponent<RectMask2D>() ?? shopObj.AddComponent<RectMask2D>();

            Image shopImg = shopObj.GetComponent<Image>() ?? shopObj.AddComponent<Image>();
            shopImg.sprite = btn01;
            shopImg.type = Image.Type.Simple;

            Button shopBtn = shopObj.GetComponent<Button>() ?? shopObj.AddComponent<Button>();
            if (btn01Pressed != null)
            {
                shopBtn.transition = Selectable.Transition.SpriteSwap;
                var ss = shopBtn.spriteState;
                ss.pressedSprite = btn01Pressed;
                shopBtn.spriteState = ss;
            }

            // ShopBtn Icon (Kullanıcı Formülü: X: 0.25 - 0.75, Y: 0.33 - 0.77, offset=0)
            Transform shopIconTrans = shopObj.transform.Find("Icon");
            GameObject shopIconObj = shopIconTrans != null ? shopIconTrans.gameObject : new GameObject("Icon", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            shopIconObj.transform.SetParent(shopObj.transform, false);
            RectTransform shopIconRt = shopIconObj.GetComponent<RectTransform>();
            shopIconRt.anchorMin = new Vector2(0.25f, 0.33f);
            shopIconRt.anchorMax = new Vector2(0.75f, 0.77f);
            shopIconRt.pivot = new Vector2(0.5f, 0.5f);
            shopIconRt.anchoredPosition = Vector2.zero;
            shopIconRt.sizeDelta = Vector2.zero;
            shopIconRt.offsetMin = Vector2.zero;
            shopIconRt.offsetMax = Vector2.zero;
            Image shopIconImg = shopIconObj.GetComponent<Image>() ?? shopIconObj.AddComponent<Image>();
            shopIconImg.sprite = storeIcon;
            shopIconImg.preserveAspect = true;

            // 4. BuyBtn (Buton 2 - Mor / Gun01 + Kalkan Rozeti + 2000)
            Transform buyTrans = actionArea.transform.Find("BuyBtn");
            GameObject buyObj = buyTrans != null ? buyTrans.gameObject : new GameObject("BuyBtn", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(Button));
            buyObj.transform.SetParent(actionArea.transform, false);
            RectTransform buyRt = buyObj.GetComponent<RectTransform>();
            buyRt.anchorMin = new Vector2(0.22f, 0.06f);
            buyRt.anchorMax = new Vector2(0.49f, 0.94f);
            buyRt.offsetMin = Vector2.zero;
            buyRt.offsetMax = Vector2.zero;
            buyRt.pivot = new Vector2(0.5f, 0.5f);
            buyRt.localScale = Vector3.one;

            RectMask2D buyMask = buyObj.GetComponent<RectMask2D>() ?? buyObj.AddComponent<RectMask2D>();

            Image buyImg = buyObj.GetComponent<Image>() ?? buyObj.AddComponent<Image>();
            buyImg.sprite = btn04;
            buyImg.type = Image.Type.Simple;

            Button buyBtn = buyObj.GetComponent<Button>() ?? buyObj.AddComponent<Button>();
            if (btn04Pressed != null)
            {
                buyBtn.transition = Selectable.Transition.SpriteSwap;
                var ss = buyBtn.spriteState;
                ss.pressedSprite = btn04Pressed;
                buyBtn.spriteState = ss;
            }

            // BuyBtn Icon (Kullanıcı Formülü: X: 0.13 - 0.40, Y: 0.33 - 0.83, offset=0)
            Transform buyIconTrans = buyObj.transform.Find("Icon");
            GameObject buyIconObj = buyIconTrans != null ? buyIconTrans.gameObject : new GameObject("Icon", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            buyIconObj.transform.SetParent(buyObj.transform, false);
            RectTransform buyIconRt = buyIconObj.GetComponent<RectTransform>();
            buyIconRt.anchorMin = new Vector2(0.13f, 0.33f);
            buyIconRt.anchorMax = new Vector2(0.40f, 0.83f);
            buyIconRt.pivot = new Vector2(0.5f, 0.5f);
            buyIconRt.anchoredPosition = Vector2.zero;
            buyIconRt.sizeDelta = Vector2.zero;
            buyIconRt.offsetMin = Vector2.zero;
            buyIconRt.offsetMax = Vector2.zero;
            Image buyIconImg = buyIconObj.GetComponent<Image>() ?? buyIconObj.AddComponent<Image>();
            buyIconImg.sprite = gun01Idle;
            buyIconImg.preserveAspect = true;

            // BuyBtn Badge (Kalkan Rozeti: X: 0.60 - 0.90, Y: 0.20 - 0.70, offset=0)
            Transform buyBadgeTrans = buyIconObj.transform.Find("Badge");
            GameObject buyBadgeObj = buyBadgeTrans != null ? buyBadgeTrans.gameObject : new GameObject("Badge", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            buyBadgeObj.transform.SetParent(buyIconObj.transform, false);
            RectTransform buyBadgeRt = buyBadgeObj.GetComponent<RectTransform>();
            buyBadgeRt.anchorMin = new Vector2(0.60f, 0.20f);
            buyBadgeRt.anchorMax = new Vector2(0.90f, 0.70f);
            buyBadgeRt.pivot = new Vector2(0.5f, 0.5f);
            buyBadgeRt.anchoredPosition = Vector2.zero;
            buyBadgeRt.sizeDelta = Vector2.zero;
            buyBadgeRt.offsetMin = Vector2.zero;
            buyBadgeRt.offsetMax = Vector2.zero;
            Image buyBadgeImg = buyBadgeObj.GetComponent<Image>() ?? buyBadgeObj.AddComponent<Image>();
            buyBadgeImg.sprite = shieldIcon;
            buyBadgeImg.preserveAspect = true;

            // BuyBtn Text (2000) (Kullanıcı Formülü: X: 0.42 - 0.85, Y: 0.35 - 0.80, offset=0)
            Transform buyTextTrans = buyObj.transform.Find("Text (TMP)");
            GameObject buyTextObj = buyTextTrans != null ? buyTextTrans.gameObject : new GameObject("Text (TMP)", typeof(RectTransform), typeof(CanvasRenderer), typeof(TextMeshProUGUI));
            buyTextObj.transform.SetParent(buyObj.transform, false);
            RectTransform buyTextRt = buyTextObj.GetComponent<RectTransform>();
            buyTextRt.anchorMin = new Vector2(0.42f, 0.35f);
            buyTextRt.anchorMax = new Vector2(0.85f, 0.80f);
            buyTextRt.pivot = new Vector2(0.5f, 0.5f);
            buyTextRt.anchoredPosition = Vector2.zero;
            buyTextRt.sizeDelta = Vector2.zero;
            buyTextRt.offsetMin = Vector2.zero;
            buyTextRt.offsetMax = Vector2.zero;
            TextMeshProUGUI buyTmp = buyTextObj.GetComponent<TextMeshProUGUI>() ?? buyTextObj.AddComponent<TextMeshProUGUI>();
            if (tmpFont != null) buyTmp.font = tmpFont;
            buyTmp.text = "2000";
            buyTmp.enableAutoSizing = true;
            buyTmp.fontSizeMin = 20;
            buyTmp.fontSizeMax = 44;
            buyTmp.fontStyle = FontStyles.Bold;
            buyTmp.alignment = TextAlignmentOptions.Center;
            buyTmp.color = Color.white;
            buyTmp.textWrappingMode = TextWrappingModes.NoWrap;
            buyTmp.overflowMode = TextOverflowModes.Ellipsis;

            // 5. UpgradeBtn (Buton 3 - Yeşil / Kalkan İkonu + 2300)
            Transform upTrans = actionArea.transform.Find("UpgradeBtn");
            GameObject upObj = upTrans != null ? upTrans.gameObject : new GameObject("UpgradeBtn", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(Button));
            upObj.transform.SetParent(actionArea.transform, false);
            RectTransform upRt = upObj.GetComponent<RectTransform>();
            upRt.anchorMin = new Vector2(0.51f, 0.06f);
            upRt.anchorMax = new Vector2(0.78f, 0.94f);
            upRt.offsetMin = Vector2.zero;
            upRt.offsetMax = Vector2.zero;
            upRt.pivot = new Vector2(0.5f, 0.5f);
            upRt.localScale = Vector3.one;

            RectMask2D upMask = upObj.GetComponent<RectMask2D>() ?? upObj.AddComponent<RectMask2D>();

            Image upImg = upObj.GetComponent<Image>() ?? upObj.AddComponent<Image>();
            upImg.sprite = btn02;
            upImg.type = Image.Type.Simple;

            Button upBtn = upObj.GetComponent<Button>() ?? upObj.AddComponent<Button>();
            upBtn.interactable = false; // Başlangıçta kule seçilmediği için pasif
            if (btn02Pressed != null)
            {
                upBtn.transition = Selectable.Transition.SpriteSwap;
                var ss = upBtn.spriteState;
                ss.pressedSprite = btn02Pressed;
                upBtn.spriteState = ss;
            }

            // UpgradeBtn Icon (Kullanıcı Formülü: X: 0.13 - 0.40, Y: 0.33 - 0.83, offset=0)
            Transform upIconTrans = upObj.transform.Find("Icon");
            GameObject upIconObj = upIconTrans != null ? upIconTrans.gameObject : new GameObject("Icon", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            upIconObj.transform.SetParent(upObj.transform, false);
            RectTransform upIconRt = upIconObj.GetComponent<RectTransform>();
            upIconRt.anchorMin = new Vector2(0.13f, 0.33f);
            upIconRt.anchorMax = new Vector2(0.40f, 0.83f);
            upIconRt.pivot = new Vector2(0.5f, 0.5f);
            upIconRt.anchoredPosition = Vector2.zero;
            upIconRt.sizeDelta = Vector2.zero;
            upIconRt.offsetMin = Vector2.zero;
            upIconRt.offsetMax = Vector2.zero;
            Image upIconImg = upIconObj.GetComponent<Image>() ?? upIconObj.AddComponent<Image>();
            upIconImg.sprite = shieldIcon;
            upIconImg.preserveAspect = true;

            // UpgradeBtn Text (2300) (Kullanıcı Formülü: X: 0.42 - 0.85, Y: 0.35 - 0.80, offset=0)
            Transform upTextTrans = upObj.transform.Find("Text (TMP)");
            GameObject upTextObj = upTextTrans != null ? upTextTrans.gameObject : new GameObject("Text (TMP)", typeof(RectTransform), typeof(CanvasRenderer), typeof(TextMeshProUGUI));
            upTextObj.transform.SetParent(upObj.transform, false);
            RectTransform upTextRt = upTextObj.GetComponent<RectTransform>();
            upTextRt.anchorMin = new Vector2(0.42f, 0.35f);
            upTextRt.anchorMax = new Vector2(0.85f, 0.80f);
            upTextRt.pivot = new Vector2(0.5f, 0.5f);
            upTextRt.anchoredPosition = Vector2.zero;
            upTextRt.sizeDelta = Vector2.zero;
            upTextRt.offsetMin = Vector2.zero;
            upTextRt.offsetMax = Vector2.zero;
            TextMeshProUGUI upTmp = upTextObj.GetComponent<TextMeshProUGUI>() ?? upTextObj.AddComponent<TextMeshProUGUI>();
            if (tmpFont != null) upTmp.font = tmpFont;
            upTmp.text = "2300";
            upTmp.enableAutoSizing = true;
            upTmp.fontSizeMin = 20;
            upTmp.fontSizeMax = 44;
            upTmp.fontStyle = FontStyles.Bold;
            upTmp.alignment = TextAlignmentOptions.Center;
            upTmp.color = Color.white;
            upTmp.textWrappingMode = TextWrappingModes.NoWrap;
            upTmp.overflowMode = TextOverflowModes.Ellipsis;

            // 6. TrashBtn (Buton 4 - Sarı-Turuncu / Çöp Kovası)
            Transform trashTrans = actionArea.transform.Find("TrashBtn");
            GameObject trashObj = trashTrans != null ? trashTrans.gameObject : new GameObject("TrashBtn", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(Button));
            trashObj.transform.SetParent(actionArea.transform, false);
            RectTransform trashRt = trashObj.GetComponent<RectTransform>();
            trashRt.anchorMin = new Vector2(0.80f, 0.06f);
            trashRt.anchorMax = new Vector2(0.98f, 0.94f);
            trashRt.offsetMin = Vector2.zero;
            trashRt.offsetMax = Vector2.zero;
            trashRt.pivot = new Vector2(0.5f, 0.5f);
            trashRt.localScale = Vector3.one;

            RectMask2D trashMask = trashObj.GetComponent<RectMask2D>() ?? trashObj.AddComponent<RectMask2D>();

            Image trashImg = trashObj.GetComponent<Image>() ?? trashObj.AddComponent<Image>();
            trashImg.sprite = btn03;
            trashImg.type = Image.Type.Simple;

            Button trashBtn = trashObj.GetComponent<Button>() ?? trashObj.AddComponent<Button>();
            if (btn03Pressed != null)
            {
                trashBtn.transition = Selectable.Transition.SpriteSwap;
                var ss = trashBtn.spriteState;
                ss.pressedSprite = btn03Pressed;
                trashBtn.spriteState = ss;
            }

            // TrashBtn Icon (Kullanıcı Formülü: X: 0.25 - 0.75, Y: 0.33 - 0.80, offset=0)
            Transform trashIconTrans = trashObj.transform.Find("Icon");
            GameObject trashIconObj = trashIconTrans != null ? trashIconTrans.gameObject : new GameObject("Icon", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            trashIconObj.transform.SetParent(trashObj.transform, false);
            RectTransform trashIconRt = trashIconObj.GetComponent<RectTransform>();
            trashIconRt.anchorMin = new Vector2(0.25f, 0.33f);
            trashIconRt.anchorMax = new Vector2(0.75f, 0.80f);
            trashIconRt.pivot = new Vector2(0.5f, 0.5f);
            trashIconRt.anchoredPosition = Vector2.zero;
            trashIconRt.sizeDelta = Vector2.zero;
            trashIconRt.offsetMin = Vector2.zero;
            trashIconRt.offsetMax = Vector2.zero;
            Image trashIconImg = trashIconObj.GetComponent<Image>() ?? trashIconObj.AddComponent<Image>();
            trashIconImg.sprite = binIcon;
            trashIconImg.preserveAspect = true;

            // 7. ActionAreaController Serialized Field Referanslarını Bağla
            GameObject swObj = GameObject.Find("ShoppingWindow");
            if (swObj == null)
            {
                foreach (var g in Resources.FindObjectsOfTypeAll<GameObject>())
                {
                    if (g.name == "ShoppingWindow" && g.scene == activeScene)
                    {
                        swObj = g;
                        break;
                    }
                }
            }

            if (swObj != null && swObj.GetComponent<ShoppingWindowController>() == null)
            {
                swObj.AddComponent<ShoppingWindowController>();
            }

            SerializedObject soArea = new SerializedObject(areaController);
            soArea.FindProperty("shopBtn").objectReferenceValue = shopBtn;
            soArea.FindProperty("shoppingWindow").objectReferenceValue = swObj;
            soArea.FindProperty("buyTowerBtn").objectReferenceValue = buyBtn;
            soArea.FindProperty("buyTowerPriceText").objectReferenceValue = buyTmp;
            soArea.FindProperty("towerPrice").intValue = 2000;
            soArea.FindProperty("upgradeShieldBtn").objectReferenceValue = upBtn;
            soArea.FindProperty("upgradeShieldPriceText").objectReferenceValue = upTmp;
            soArea.FindProperty("shieldPrice").intValue = 2300;
            soArea.FindProperty("trashBtn").objectReferenceValue = trashBtn;
            soArea.FindProperty("recycleRefundAmount").intValue = 1000;
            soArea.ApplyModifiedProperties();

            // 8. SettingsBtn (Ses İkonu) & AudioManager Kurulumu
            GameObject settingsBtnObj = GameObject.Find("SettingsBtn");
            Button soundBtn = null;
            Image soundImg = null;
            if (settingsBtnObj != null)
            {
                soundBtn = settingsBtnObj.GetComponent<Button>() ?? settingsBtnObj.AddComponent<Button>();
                soundImg = settingsBtnObj.GetComponent<Image>();
                if (soundImg != null && soundOn != null)
                {
                    soundImg.sprite = soundOn;
                    soundImg.preserveAspect = true;
                }
            }

            GameObject gmObj = GameObject.Find("GameManager");
            if (gmObj != null)
            {
                AudioSource aSource = gmObj.GetComponent<AudioSource>();
                if (aSource == null) aSource = gmObj.AddComponent<AudioSource>();
                aSource.loop = true;
                aSource.playOnAwake = false;
                if (bgmClip != null) aSource.clip = bgmClip;

                AudioManager audioMgr = gmObj.GetComponent<AudioManager>();
                if (audioMgr == null) audioMgr = gmObj.AddComponent<AudioManager>();

                SerializedObject soAudio = new SerializedObject(audioMgr);
                soAudio.FindProperty("musicSource").objectReferenceValue = aSource;
                soAudio.FindProperty("gameplayBgmClip").objectReferenceValue = bgmClip;
                soAudio.FindProperty("soundButton").objectReferenceValue = soundBtn;
                soAudio.FindProperty("soundButtonImage").objectReferenceValue = soundImg;
                soAudio.FindProperty("soundOnSprite").objectReferenceValue = soundOn;
                soAudio.FindProperty("soundOffSprite").objectReferenceValue = soundOff;
                soAudio.FindProperty("musicVolume").floatValue = 0.75f;
                soAudio.ApplyModifiedProperties();
            }

            // 9. DefeatPopup'ı editörde kapalı tut
            GameObject defeatPopup = GameObject.Find("DefeatPopup");
            if (defeatPopup != null)
            {
                defeatPopup.SetActive(false);
            }

            // 10. Sahneyi Kaydet
            EditorSceneManager.MarkSceneDirty(activeScene);
            EditorSceneManager.SaveScene(activeScene);

            Debug.Log("[SetupActionAreaAndAudio] ActionArea ve Audio kurulumu başarıyla tamamlandı ve sahne kaydedildi!");
        }
    }
}
