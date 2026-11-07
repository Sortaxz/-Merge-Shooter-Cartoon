#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEditor;
using Game.Data;

namespace Game.Editor
{
    /// <summary>
    /// GameManager için özel Unity Inspector arayüzü.
    /// Editör içerisinde seviye seçimi, tek tıkla seviye yükleme/test etme,
    /// aktif seviyenin kule/düşman verilerini önizleme ve LevelManager entegrasyonu sunar.
    /// </summary>
    [CustomEditor(typeof(GameManager))]
    public class GameManagerEditor : UnityEditor.Editor
    {
        private bool showLevelControl = true;
        private bool showLevelStats = true;
        private bool showDefaultInspector = false;
        private int selectedLevelDropdownIndex = 0;
        private string[] levelOptionNames = new string[0];
        private List<GameplayData> cachedLevels = new List<GameplayData>();

        private void OnEnable()
        {
            RefreshLevelList();
        }

        private void RefreshLevelList()
        {
            cachedLevels.Clear();
            GameManager gm = (GameManager)target;

            LevelDatabaseSO db = null;
            if (gm.LevelManager != null && gm.LevelManager.LevelDatabase != null)
            {
                db = gm.LevelManager.LevelDatabase;
            }
            else
            {
                db = Resources.Load<LevelDatabaseSO>("ScriptableObjects/LevelDatabase");
                if (db == null)
                {
                    db = Resources.Load<LevelDatabaseSO>("ScriptableObjects/Levels/LevelDatabase");
                }
            }

            if (db != null && db.LevelCount > 0)
            {
                levelOptionNames = new string[db.LevelCount];
                for (int i = 0; i < db.LevelCount; i++)
                {
                    GameplayData data = db.GetLevelByIndex(i);
                    cachedLevels.Add(data);
                    if (data != null)
                    {
                        string id = string.IsNullOrEmpty(data.GameplayId) ? data.name : data.GameplayId;
                        levelOptionNames[i] = $"Seviye {i + 1:D02}: {id} (Kule: {data.TowerCount}, Düşman: {data.EnemyCount})";
                    }
                    else
                    {
                        levelOptionNames[i] = $"Seviye {i + 1:D02}: (Boş Data)";
                    }
                }
            }
            else
            {
                // Fallback: Resources/ScriptableObjects/Levels klasörünü tara
                string[] guids = AssetDatabase.FindAssets("t:GameplayData", new[] { "Assets/Resources/ScriptableObjects/Levels" });
                if (guids.Length > 0)
                {
                    levelOptionNames = new string[guids.Length];
                    for (int i = 0; i < guids.Length; i++)
                    {
                        string path = AssetDatabase.GUIDToAssetPath(guids[i]);
                        GameplayData data = AssetDatabase.LoadAssetAtPath<GameplayData>(path);
                        cachedLevels.Add(data);
                        if (data != null)
                        {
                            levelOptionNames[i] = $"{data.name} (Kule: {data.TowerCount}, Düşman: {data.EnemyCount})";
                        }
                    }
                }
                else
                {
                    levelOptionNames = new string[] { "Kayıtlı Seviye Bulunamadı" };
                }
            }

            // Mevcut seviye numarasına göre dropdown indeksini eşle
            if (gm.CurrentLevelNumber > 0 && gm.CurrentLevelNumber <= levelOptionNames.Length)
            {
                selectedLevelDropdownIndex = gm.CurrentLevelNumber - 1;
            }
            else
            {
                selectedLevelDropdownIndex = 0;
            }
        }

        public override void OnInspectorGUI()
        {
            GameManager gm = (GameManager)target;
            serializedObject.Update();

            // Başlık Kartı
            DrawHeaderBanner();

            // 1. Level Yönetimi & Hızlı Seviye Seçimi
            DrawLevelControlSection(gm);

            EditorGUILayout.Space(6);

            // 2. Aktif Seviye Veri Önizlemesi
            DrawLevelPreviewSection(gm);

            EditorGUILayout.Space(6);

            // 3. Veritabanı ve Sistem Araçları
            DrawDatabaseToolsSection(gm);

            EditorGUILayout.Space(10);

            // 4. Standart Inspector (Katlanabilir)
            showDefaultInspector = EditorGUILayout.Foldout(showDefaultInspector, "⚙️ GameManager Temel Ayarları (Standart)", true);
            if (showDefaultInspector)
            {
                EditorGUI.indentLevel++;
                DrawDefaultInspector();
                EditorGUI.indentLevel--;
            }

            serializedObject.ApplyModifiedProperties();
        }

        private void DrawHeaderBanner()
        {
            EditorGUILayout.BeginVertical(EditorStyles.helpBox);
            GUIStyle titleStyle = new GUIStyle(EditorStyles.boldLabel)
            {
                fontSize = 14,
                alignment = TextAnchor.MiddleCenter
            };
            EditorGUILayout.LabelField("🎮 MERGE SHOOTER - GAME & LEVEL CONTROLLER", titleStyle);
            EditorGUILayout.EndVertical();
            EditorGUILayout.Space(4);
        }

        private void DrawLevelControlSection(GameManager gm)
        {
            showLevelControl = EditorGUILayout.BeginFoldoutHeaderGroup(showLevelControl, "🎯 Seviye Seçimi ve Yükleme");
            if (showLevelControl)
            {
                EditorGUILayout.BeginVertical("box");

                // LevelManager Durumu
                SerializedProperty levelManagerProp = serializedObject.FindProperty("levelManager");
                EditorGUILayout.PropertyField(levelManagerProp, new GUIContent("Level Manager"));

                if (gm.LevelManager == null)
                {
                    EditorGUILayout.HelpBox("Sahnede LevelManager bileşeni atanmamış. Aşağıdaki butona tıklayarak otomatik bağlayabilirsiniz.", MessageType.Warning);
                    if (GUILayout.Button("🔧 LevelManager'ı Otomatik Ata / Ekle", GUILayout.Height(24)))
                    {
                        Undo.RecordObject(gm, "Assign LevelManager");
                        gm.InitializeLevelManager();
                        EditorUtility.SetDirty(gm);
                        RefreshLevelList();
                    }
                }

                EditorGUILayout.Space(4);

                // Seviye Seçim Dropdown
                if (levelOptionNames.Length > 0 && cachedLevels.Count > 0)
                {
                    EditorGUILayout.BeginHorizontal();
                    EditorGUILayout.LabelField("Kayıtlı Seviyeler:", GUILayout.Width(110));
                    int prevIndex = selectedLevelDropdownIndex;
                    selectedLevelDropdownIndex = EditorGUILayout.Popup(selectedLevelDropdownIndex, levelOptionNames);
                    if (selectedLevelDropdownIndex != prevIndex)
                    {
                        // Dropdown değiştiğinde hedef seviye numarasını güncelle
                        SerializedProperty curLvlProp = serializedObject.FindProperty("currentLevelNumber");
                        curLvlProp.intValue = selectedLevelDropdownIndex + 1;
                        if (selectedLevelDropdownIndex < cachedLevels.Count && cachedLevels[selectedLevelDropdownIndex] != null)
                        {
                            SerializedProperty targetNameProp = serializedObject.FindProperty("targetLevelName");
                            targetNameProp.stringValue = cachedLevels[selectedLevelDropdownIndex].GameplayId;
                        }
                    }
                    EditorGUILayout.EndHorizontal();
                }

                // Manuel Seviye Numarası ve İsim Alanları
                SerializedProperty currentLevelProp = serializedObject.FindProperty("currentLevelNumber");
                EditorGUILayout.PropertyField(currentLevelProp, new GUIContent("Seviye Numarası (1-100)"));

                SerializedProperty targetLevelNameProp = serializedObject.FindProperty("targetLevelName");
                EditorGUILayout.PropertyField(targetLevelNameProp, new GUIContent("Hedef Seviye Adı / ID"));

                SerializedProperty loadOnStartProp = serializedObject.FindProperty("loadLevelOnStart");
                EditorGUILayout.PropertyField(loadOnStartProp, new GUIContent("Başlangıçta Yükle"));

                EditorGUILayout.Space(6);

                // Hızlı Yükleme ve Gezinme Butonları
                EditorGUILayout.BeginHorizontal();

                GUI.enabled = currentLevelProp.intValue > 1;
                if (GUILayout.Button("◀ Önceki", GUILayout.Height(28)))
                {
                    ChangeAndApplyLevel(gm, currentLevelProp.intValue - 1);
                }
                GUI.enabled = true;

                GUI.backgroundColor = new Color(0.3f, 0.85f, 0.4f);
                string loadBtnText = Application.isPlaying ? "▶️ Seviyeyi Yükle (Canlı Test)" : "💾 Seviyeyi Editörde Ata";
                if (GUILayout.Button(loadBtnText, GUILayout.Height(28)))
                {
                    ApplySelectedLevel(gm);
                }
                GUI.backgroundColor = Color.white;

                GUI.enabled = currentLevelProp.intValue < cachedLevels.Count;
                if (GUILayout.Button("Sonraki ▶", GUILayout.Height(28)))
                {
                    ChangeAndApplyLevel(gm, currentLevelProp.intValue + 1);
                }
                GUI.enabled = true;

                EditorGUILayout.EndHorizontal();

                EditorGUILayout.EndVertical();
            }
            EditorGUILayout.EndFoldoutHeaderGroup();
        }

        private void DrawLevelPreviewSection(GameManager gm)
        {
            showLevelStats = EditorGUILayout.BeginFoldoutHeaderGroup(showLevelStats, "📊 Aktif Seviye Veri Önizlemesi");
            if (showLevelStats)
            {
                EditorGUILayout.BeginVertical("box");

                SerializedProperty gameplayDataProp = serializedObject.FindProperty("gameplayData");
                EditorGUILayout.PropertyField(gameplayDataProp, new GUIContent("Aktif GameplayData"));

                GameplayData activeData = (GameplayData)gameplayDataProp.objectReferenceValue;

                if (activeData != null)
                {
                    EditorGUILayout.BeginVertical(EditorStyles.helpBox);
                    EditorGUILayout.LabelField($"🆔 Gameplay ID: {activeData.GameplayId}", EditorStyles.boldLabel);
                    EditorGUILayout.LabelField($"🏰 Kule Sayısı: {activeData.TowerCount} | 👾 Düşman Sayısı: {activeData.EnemyCount}");

                    if (activeData.TowerCount == 0 && activeData.EnemyCount == 0)
                    {
                        EditorGUILayout.HelpBox("Bu seviyede TowerCount ve EnemyCount değerleri 0. Oyun başladığında hiç nesne oluşturulmayacaktır.", MessageType.Info);
                    }

                    // Detaylı Kule & Düşman Listesi Özeti
                    if (activeData.TowerCount > 0 && activeData.Towers != null)
                    {
                        string towerSummary = "";
                        for (int i = 0; i < Math.Min(activeData.Towers.Count, 4); i++)
                        {
                            var t = activeData.Towers[i];
                            int tier = t?.DataSO?.Data?.Tier ?? 1;
                            towerSummary += $"[T{tier}] ";
                        }
                        if (activeData.Towers.Count > 4) towerSummary += "...";
                        EditorGUILayout.LabelField($"   └ Kuleler: {towerSummary}");
                    }

                    if (activeData.EnemyCount > 0 && activeData.Enemies != null)
                    {
                        string enemySummary = "";
                        for (int i = 0; i < Math.Min(activeData.Enemies.Count, 4); i++)
                        {
                            var e = activeData.Enemies[i];
                            string enemyId = e?.DataSO?.Data?.Id ?? (e?.DataSO != null ? e.DataSO.name : $"M{i + 1}");
                            enemySummary += $"[{enemyId}] ";
                        }
                        if (activeData.Enemies.Count > 4) enemySummary += "...";
                        EditorGUILayout.LabelField($"   └ Düşmanlar: {enemySummary}");
                    }

                    EditorGUILayout.EndVertical();
                }
                else
                {
                    EditorGUILayout.HelpBox("Henüz atanmış bir GameplayData bulunmuyor. Yukarıdan bir seviye seçip 'Seviyeyi Editörde Ata' butonuna basın.", MessageType.Info);
                }

                EditorGUILayout.EndVertical();
            }
            EditorGUILayout.EndFoldoutHeaderGroup();
        }

        private void DrawDatabaseToolsSection(GameManager gm)
        {
            EditorGUILayout.BeginVertical(EditorStyles.helpBox);
            EditorGUILayout.LabelField("🗄️ LevelDatabase & İçe Aktarma Araçları", EditorStyles.boldLabel);

            EditorGUILayout.BeginHorizontal();
            if (GUILayout.Button("🔄 Seviye Listesini Yenile"))
            {
                RefreshLevelList();
            }

            if (GUILayout.Button("📂 LevelDatabase'i Göster"))
            {
                LevelDatabaseSO db = Resources.Load<LevelDatabaseSO>("ScriptableObjects/LevelDatabase");
                if (db != null)
                {
                    Selection.activeObject = db;
                    EditorGUIUtility.PingObject(db);
                }
                else
                {
                    EditorUtility.DisplayDialog("Uyarı", "Resources/ScriptableObjects/LevelDatabase.asset bulunamadı!", "Tamam");
                }
            }

            if (GUILayout.Button("⚡ 100 Seviyeyi İçe Aktar"))
            {
                LevelDataImporter.ImportAll100Levels();
                RefreshLevelList();
            }
            EditorGUILayout.EndHorizontal();

            EditorGUILayout.EndVertical();
        }

        private void ChangeAndApplyLevel(GameManager gm, int newLevelNumber)
        {
            SerializedProperty currentLevelProp = serializedObject.FindProperty("currentLevelNumber");
            currentLevelProp.intValue = Mathf.Max(1, newLevelNumber);
            serializedObject.ApplyModifiedProperties();

            selectedLevelDropdownIndex = Mathf.Clamp(currentLevelProp.intValue - 1, 0, Mathf.Max(0, cachedLevels.Count - 1));
            ApplySelectedLevel(gm);
        }

        private void ApplySelectedLevel(GameManager gm)
        {
            int targetLvl = gm.CurrentLevelNumber;
            string targetName = gm.TargetLevelName;

            if (Application.isPlaying)
            {
                if (!string.IsNullOrEmpty(targetName))
                {
                    gm.SetLevelByName(targetName);
                }
                else
                {
                    gm.SetLevelByNumber(targetLvl);
                }
            }
            else
            {
                // Editör modunda GameplayData'yı doğrudan bulup atama
                GameplayData data = null;
                if (gm.LevelManager != null && gm.LevelManager.LevelDatabase != null)
                {
                    data = !string.IsNullOrEmpty(targetName) 
                        ? gm.LevelManager.LevelDatabase.GetLevelByName(targetName) 
                        : gm.LevelManager.LevelDatabase.GetLevelByNumber(targetLvl);
                }

                if (data == null)
                {
                    data = Resources.Load<GameplayData>($"ScriptableObjects/Levels/GameplayData_Level{targetLvl:D02}");
                }

                if (data != null)
                {
                    Undo.RecordObject(gm, "Assign GameplayData from Editor");
                    SerializedProperty gpProp = serializedObject.FindProperty("gameplayData");
                    gpProp.objectReferenceValue = data;
                    SerializedProperty nameProp = serializedObject.FindProperty("targetLevelName");
                    nameProp.stringValue = data.GameplayId;
                    serializedObject.ApplyModifiedProperties();
                    EditorUtility.SetDirty(gm);
                    Debug.Log($"[GameManagerEditor] Editör modunda Seviye {targetLvl} ({data.GameplayId}) atandı.");
                }
                else
                {
                    EditorUtility.DisplayDialog("Hata", $"Seviye {targetLvl} verisi veritabanında veya Resources altında bulunamadı!", "Tamam");
                }
            }
        }
    }
}
#endif

