#if UNITY_EDITOR
using System;
using UnityEngine;
using UnityEditor;
using Game.Data;

namespace Game.Editor
{
    /// <summary>
    /// LevelManager için özel Unity Inspector editörü.
    /// LevelDatabase referansının yönetimi, seviye listesinin incelenmesi,
    /// editör ve oyun esnasında seviye seçimi ve test araçları sunar.
    /// </summary>
    [CustomEditor(typeof(LevelManager))]
    public class LevelManagerEditor : UnityEditor.Editor
    {
        private bool showLevelList = false;
        private Vector2 scrollPos;
        private int testLevelNumber = 1;

        public override void OnInspectorGUI()
        {
            LevelManager lm = (LevelManager)target;
            serializedObject.Update();

            // Başlık Kartı
            EditorGUILayout.BeginVertical(EditorStyles.helpBox);
            GUIStyle headerStyle = new GUIStyle(EditorStyles.boldLabel)
            {
                fontSize = 13,
                alignment = TextAnchor.MiddleCenter
            };
            EditorGUILayout.LabelField("🗺️ LEVEL MANAGER & DATABASE CONTROLLER", headerStyle);
            EditorGUILayout.EndVertical();
            EditorGUILayout.Space(4);

            // Veritabanı Alanı
            SerializedProperty dbProp = serializedObject.FindProperty("levelDatabase");
            EditorGUILayout.PropertyField(dbProp, new GUIContent("Level Database"));

            if (lm.LevelDatabase == null)
            {
                EditorGUILayout.HelpBox("LevelDatabase atanmamış! LevelManager otomatik olarak Resources altından yükleyebilir veya aşağıdaki butona basabilirsiniz.", MessageType.Warning);
                if (GUILayout.Button("🔍 LevelDatabase'i Otomatik Bul & Bağla", GUILayout.Height(26)))
                {
                    Undo.RecordObject(lm, "Auto-find LevelDatabase");
                    lm.EnsureDatabaseLoaded();
                    if (lm.LevelDatabase != null)
                    {
                        EditorUtility.SetDirty(lm);
                    }
                    else
                    {
                        EditorUtility.DisplayDialog("Uyarı", "Resources/ScriptableObjects/LevelDatabase bulunamadı. Önce seviye importunu çalıştırın.", "Tamam");
                    }
                }
            }
            else
            {
                int count = lm.TotalLevelCount;
                EditorGUILayout.HelpBox($"✅ Veritabanı Aktif: {count} adet seviye kayıtlı.", MessageType.Info);
            }

            EditorGUILayout.Space(4);

            // Çalışma Zamanı Ayarları
            SerializedProperty currentIndexProp = serializedObject.FindProperty("currentLevelIndex");
            EditorGUILayout.PropertyField(currentIndexProp, new GUIContent("Aktif Seviye İndeksi (0-tabanlı)"));
            EditorGUILayout.LabelField($"Aktif Seviye Numarası: {lm.CurrentLevelNumber} / {lm.TotalLevelCount}");

            EditorGUILayout.Space(6);

            // Seviye Test & Seçim Paneli
            EditorGUILayout.BeginVertical("box");
            EditorGUILayout.LabelField("🎯 Hızlı Seviye Seçimi & Test", EditorStyles.boldLabel);

            EditorGUILayout.BeginHorizontal();
            testLevelNumber = EditorGUILayout.IntField("Seviye No (1-100):", testLevelNumber);
            testLevelNumber = Mathf.Clamp(testLevelNumber, 1, Mathf.Max(1, lm.TotalLevelCount));

            GUI.backgroundColor = new Color(0.25f, 0.75f, 1f);
            if (GUILayout.Button("Seviyeyi Seç", GUILayout.Width(100)))
            {
                if (Application.isPlaying)
                {
                    lm.SelectLevelByNumber(testLevelNumber);
                }
                else
                {
                    Undo.RecordObject(lm, "Select Level Index");
                    currentIndexProp.intValue = testLevelNumber - 1;
                    serializedObject.ApplyModifiedProperties();
                    EditorUtility.SetDirty(lm);
                }
            }
            GUI.backgroundColor = Color.white;
            EditorGUILayout.EndHorizontal();

            EditorGUILayout.EndVertical();

            EditorGUILayout.Space(6);

            // Seviye Listesi (Foldout)
            if (lm.LevelDatabase != null && lm.TotalLevelCount > 0)
            {
                showLevelList = EditorGUILayout.Foldout(showLevelList, $"📋 Kayıtlı Seviyeler Listesi ({lm.TotalLevelCount} Seviye)", true);
                if (showLevelList)
                {
                    EditorGUILayout.BeginVertical("box");
                    scrollPos = EditorGUILayout.BeginScrollView(scrollPos, GUILayout.Height(180));

                    for (int i = 0; i < lm.TotalLevelCount; i++)
                    {
                        GameplayData data = lm.GetLevelByIndex(i);
                        EditorGUILayout.BeginHorizontal();
                        
                        bool isCurrent = (i == lm.CurrentLevelIndex);
                        GUIStyle rowStyle = isCurrent ? EditorStyles.boldLabel : EditorStyles.label;
                        
                        string prefix = isCurrent ? "▶ " : "   ";
                        string levelLabel = data != null 
                            ? $"{prefix}Level {i + 1:D02} - {data.GameplayId} (Kule: {data.TowerCount}, Düşman: {data.EnemyCount})" 
                            : $"{prefix}Level {i + 1:D02} - (Boş)";

                        EditorGUILayout.LabelField(levelLabel, rowStyle);

                        if (data != null && GUILayout.Button("Göster", GUILayout.Width(60)))
                        {
                            Selection.activeObject = data;
                            EditorGUIUtility.PingObject(data);
                        }

                        EditorGUILayout.EndHorizontal();
                    }

                    EditorGUILayout.EndScrollView();
                    EditorGUILayout.EndVertical();
                }
            }

            EditorGUILayout.Space(8);

            // Araçlar
            EditorGUILayout.BeginVertical(EditorStyles.helpBox);
            EditorGUILayout.LabelField("🛠️ Araçlar", EditorStyles.boldLabel);
            EditorGUILayout.BeginHorizontal();

            if (GUILayout.Button("⚡ 100 Seviyeyi İçe Aktar (Importer)"))
            {
                LevelDataImporter.ImportAll100Levels();
                lm.EnsureDatabaseLoaded();
            }

            if (GUILayout.Button("🔄 Veritabanını Yenile"))
            {
                lm.EnsureDatabaseLoaded();
                Repaint();
            }

            EditorGUILayout.EndHorizontal();
            EditorGUILayout.EndVertical();

            serializedObject.ApplyModifiedProperties();
        }
    }
}
#endif

