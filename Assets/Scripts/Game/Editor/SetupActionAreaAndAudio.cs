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

            // 2. ActionArea Nesnesini Bul
            GameObject actionArea = GameObject.Find("ActionArea");
            if (actionArea == null)
            {
                Debug.LogError("[SetupActionAreaAndAudio] ActionArea bulunamadı!");
                return;
            }

            // ActionAreaController bileşenini bağla
            ActionAreaController areaController = actionArea.GetComponent<ActionAreaController>() ?? actionArea.AddComponent<ActionAreaController>();

            // 3. ShopBtn (Buton 1 - Turuncu / Store)
            Transform shopTrans = actionArea.transform.Find("ShopBtn");
            GameObject shopObj = shopTrans != null ? shopTrans.gameObject : new GameObject("ShopBtn", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(Button));
            shopObj.transform.SetParent(actionArea.transform, false);
            RectTransform shopRt = shopObj.GetComponent<RectTransform>();
            shopRt.anchorMin = new Vector2(0.01f, 0.08f);
            shopRt.anchorMax = new Vector2(0.19f, 0.92f);
            shopRt.offsetMin = Vector2.zero;
            shopRt.offsetMax = Vector2.zero;
            shopRt.localScale = Vector3.one;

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

            // ShopBtn Icon
            Transform shopIconTrans = shopObj.transform.Find("Icon");
            GameObject shopIconObj = shopIconTrans != null ? shopIconTrans.gameObject : new GameObject("Icon", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            shopIconObj.transform.SetParent(shopObj.transform, false);
            RectTransform shopIconRt = shopIconObj.GetComponent<RectTransform>();
            shopIconRt.anchorMin = new Vector2(0.12f, 0.12f);
            shopIconRt.anchorMax = new Vector2(0.88f, 0.88f);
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
            buyRt.anchorMin = new Vector2(0.21f, 0.08f);
            buyRt.anchorMax = new Vector2(0.49f, 0.92f);
            buyRt.offsetMin = Vector2.zero;
            buyRt.offsetMax = Vector2.zero;
            buyRt.localScale = Vector3.one;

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

            // BuyBtn Icon (Kule görseli ve altlık kaide)
            Transform buyIconTrans = buyObj.transform.Find("Icon");
            GameObject buyIconObj = buyIconTrans != null ? buyIconTrans.gameObject : new GameObject("Icon", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            buyIconObj.transform.SetParent(buyObj.transform, false);
            RectTransform buyIconRt = buyIconObj.GetComponent<RectTransform>();
            buyIconRt.anchorMin = new Vector2(0.04f, 0.10f);
            buyIconRt.anchorMax = new Vector2(0.44f, 0.90f);
            buyIconRt.offsetMin = Vector2.zero;
            buyIconRt.offsetMax = Vector2.zero;
            Image buyIconImg = buyIconObj.GetComponent<Image>() ?? buyIconObj.AddComponent<Image>();
            buyIconImg.sprite = gun01Idle;
            buyIconImg.preserveAspect = true;

            // BuyBtn Base (Altındaki Grid Slot kaidesi)
            Transform buyBaseTrans = buyIconObj.transform.Find("Base");
            GameObject buyBaseObj = buyBaseTrans != null ? buyBaseTrans.gameObject : new GameObject("Base", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            buyBaseObj.transform.SetParent(buyIconObj.transform, false);
            buyBaseObj.transform.SetAsFirstSibling();
            RectTransform buyBaseRt = buyBaseObj.GetComponent<RectTransform>();
            buyBaseRt.anchorMin = new Vector2(0.05f, 0.05f);
            buyBaseRt.anchorMax = new Vector2(0.95f, 0.75f);
            buyBaseRt.offsetMin = Vector2.zero;
            buyBaseRt.offsetMax = Vector2.zero;
            Image buyBaseImg = buyBaseObj.GetComponent<Image>() ?? buyBaseObj.AddComponent<Image>();
            if (gridSprite != null) buyBaseImg.sprite = gridSprite;
            buyBaseImg.preserveAspect = true;

            // BuyBtn Badge (Kule üzerindeki küçük kalkan rozeti)
            Transform buyBadgeTrans = buyIconObj.transform.Find("Badge");
            GameObject buyBadgeObj = buyBadgeTrans != null ? buyBadgeTrans.gameObject : new GameObject("Badge", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            buyBadgeObj.transform.SetParent(buyIconObj.transform, false);
            RectTransform buyBadgeRt = buyBadgeObj.GetComponent<RectTransform>();
            buyBadgeRt.anchorMin = new Vector2(0.45f, 0.0f);
            buyBadgeRt.anchorMax = new Vector2(1.0f, 0.55f);
            buyBadgeRt.offsetMin = Vector2.zero;
            buyBadgeRt.offsetMax = Vector2.zero;
            Image buyBadgeImg = buyBadgeObj.GetComponent<Image>() ?? buyBadgeObj.AddComponent<Image>();
            buyBadgeImg.sprite = shieldIcon;
            buyBadgeImg.preserveAspect = true;

            // BuyBtn Text (2000)
            Transform buyTextTrans = buyObj.transform.Find("Text (TMP)");
            GameObject buyTextObj = buyTextTrans != null ? buyTextTrans.gameObject : new GameObject("Text (TMP)", typeof(RectTransform), typeof(CanvasRenderer), typeof(TextMeshProUGUI));
            buyTextObj.transform.SetParent(buyObj.transform, false);
            RectTransform buyTextRt = buyTextObj.GetComponent<RectTransform>();
            buyTextRt.anchorMin = new Vector2(0.44f, 0.08f);
            buyTextRt.anchorMax = new Vector2(0.96f, 0.92f);
            buyTextRt.offsetMin = Vector2.zero;
            buyTextRt.offsetMax = Vector2.zero;
            TextMeshProUGUI buyTmp = buyTextObj.GetComponent<TextMeshProUGUI>() ?? buyTextObj.AddComponent<TextMeshProUGUI>();
            if (tmpFont != null) buyTmp.font = tmpFont;
            buyTmp.text = "2000";
            buyTmp.fontSize = 50;
            buyTmp.fontStyle = FontStyles.Bold;
            buyTmp.alignment = TextAlignmentOptions.Center;
            buyTmp.color = Color.white;
            buyTmp.enableWordWrapping = false;

            // 5. UpgradeBtn (Buton 3 - Yeşil / Kalkan İkonu + 2300)
            Transform upTrans = actionArea.transform.Find("UpgradeBtn");
            GameObject upObj = upTrans != null ? upTrans.gameObject : new GameObject("UpgradeBtn", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(Button));
            upObj.transform.SetParent(actionArea.transform, false);
            RectTransform upRt = upObj.GetComponent<RectTransform>();
            upRt.anchorMin = new Vector2(0.51f, 0.08f);
            upRt.anchorMax = new Vector2(0.79f, 0.92f);
            upRt.offsetMin = Vector2.zero;
            upRt.offsetMax = Vector2.zero;
            upRt.localScale = Vector3.one;

            Image upImg = upObj.GetComponent<Image>() ?? upObj.AddComponent<Image>();
            upImg.sprite = btn02;
            upImg.type = Image.Type.Simple;

            Button upBtn = upObj.GetComponent<Button>() ?? upObj.AddComponent<Button>();
            if (btn02Pressed != null)
            {
                upBtn.transition = Selectable.Transition.SpriteSwap;
                var ss = upBtn.spriteState;
                ss.pressedSprite = btn02Pressed;
                upBtn.spriteState = ss;
            }

            // UpgradeBtn Icon (Kalkan)
            Transform upIconTrans = upObj.transform.Find("Icon");
            GameObject upIconObj = upIconTrans != null ? upIconTrans.gameObject : new GameObject("Icon", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            upIconObj.transform.SetParent(upObj.transform, false);
            RectTransform upIconRt = upIconObj.GetComponent<RectTransform>();
            upIconRt.anchorMin = new Vector2(0.06f, 0.12f);
            upIconRt.anchorMax = new Vector2(0.42f, 0.88f);
            upIconRt.offsetMin = Vector2.zero;
            upIconRt.offsetMax = Vector2.zero;
            Image upIconImg = upIconObj.GetComponent<Image>() ?? upIconObj.AddComponent<Image>();
            upIconImg.sprite = shieldIcon;
            upIconImg.preserveAspect = true;

            // UpgradeBtn Text (2300)
            Transform upTextTrans = upObj.transform.Find("Text (TMP)");
            GameObject upTextObj = upTextTrans != null ? upTextTrans.gameObject : new GameObject("Text (TMP)", typeof(RectTransform), typeof(CanvasRenderer), typeof(TextMeshProUGUI));
            upTextObj.transform.SetParent(upObj.transform, false);
            RectTransform upTextRt = upTextObj.GetComponent<RectTransform>();
            upTextRt.anchorMin = new Vector2(0.42f, 0.08f);
            upTextRt.anchorMax = new Vector2(0.96f, 0.92f);
            upTextRt.offsetMin = Vector2.zero;
            upTextRt.offsetMax = Vector2.zero;
            TextMeshProUGUI upTmp = upTextObj.GetComponent<TextMeshProUGUI>() ?? upTextObj.AddComponent<TextMeshProUGUI>();
            if (tmpFont != null) upTmp.font = tmpFont;
            upTmp.text = "2300";
            upTmp.fontSize = 50;
            upTmp.fontStyle = FontStyles.Bold;
            upTmp.alignment = TextAlignmentOptions.Center;
            upTmp.color = Color.white;
            upTmp.enableWordWrapping = false;

            // 6. TrashBtn (Buton 4 - Sarı-Turuncu / Çöp Kovası)
            Transform trashTrans = actionArea.transform.Find("TrashBtn");
            GameObject trashObj = trashTrans != null ? trashTrans.gameObject : new GameObject("TrashBtn", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(Button));
            trashObj.transform.SetParent(actionArea.transform, false);
            RectTransform trashRt = trashObj.GetComponent<RectTransform>();
            trashRt.anchorMin = new Vector2(0.81f, 0.08f);
            trashRt.anchorMax = new Vector2(0.99f, 0.92f);
            trashRt.offsetMin = Vector2.zero;
            trashRt.offsetMax = Vector2.zero;
            trashRt.localScale = Vector3.one;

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

            // TrashBtn Icon
            Transform trashIconTrans = trashObj.transform.Find("Icon");
            GameObject trashIconObj = trashIconTrans != null ? trashIconTrans.gameObject : new GameObject("Icon", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            trashIconObj.transform.SetParent(trashObj.transform, false);
            RectTransform trashIconRt = trashIconObj.GetComponent<RectTransform>();
            trashIconRt.anchorMin = new Vector2(0.12f, 0.12f);
            trashIconRt.anchorMax = new Vector2(0.88f, 0.88f);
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
