#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEditor;
using Game.Data;

namespace Game.Editor
{
    /// <summary>
    /// LevelDatabaseSO için özel Unity Inspector arayüzü.
    /// ScriptableObject içerisinde kayıtlı seviyeleri listeleme,
    /// Resources altındaki seviyeleri otomatik tarayıp ekleme ve istatistik görüntüleme sağlar.
    /// </summary>
    [CustomEditor(typeof(LevelDatabaseSO))]
    public class LevelDatabaseSOEditor : UnityEditor.Editor
    {
        private Vector2 scrollPos;
        private bool showAllLevels = true;

        public override void OnInspectorGUI()
        {
            LevelDatabaseSO db = (LevelDatabaseSO)target;
            serializedObject.Update();

            // Başlık Kartı
            EditorGUILayout.BeginVertical(EditorStyles.helpBox);
            GUIStyle headerStyle = new GUIStyle(EditorStyles.boldLabel)
            {
                fontSize = 13,
                alignment = TextAnchor.MiddleCenter
            };
            EditorGUILayout.LabelField("📦 LEVEL DATABASE SCRIPTABLE OBJECT", headerStyle);
            EditorGUILayout.EndVertical();
            EditorGUILayout.Space(4);

            int totalCount = db.LevelCount;
            EditorGUILayout.HelpBox($"Kayıtlı Toplam Seviye Sayısı: {totalCount}", MessageType.Info);

            EditorGUILayout.Space(4);

            // Araçlar
            EditorGUILayout.BeginVertical("box");
            EditorGUILayout.LabelField("🛠️ Veritabanı Doldurma ve Eşitleme", EditorStyles.boldLabel);

            EditorGUILayout.BeginHorizontal();
            if (GUILayout.Button("📂 Resources'tan Otomatik Tara & Ekle", GUILayout.Height(28)))
            {
                PopulateFromResources(db);
            }

            if (GUILayout.Button("⚡ 100 Seviyeyi İçe Aktar (Importer)", GUILayout.Height(28)))
            {
                LevelDataImporter.ImportAll100Levels();
            }
            EditorGUILayout.EndHorizontal();

            EditorGUILayout.EndVertical();

            EditorGUILayout.Space(6);

            // Seviyeler Listesi (Gelişmiş Görünüm)
            showAllLevels = EditorGUILayout.Foldout(showAllLevels, $"Seviye Listesi ({totalCount})", true);
            if (showAllLevels && totalCount > 0)
            {
                EditorGUILayout.BeginVertical("box");
                scrollPos = EditorGUILayout.BeginScrollView(scrollPos, GUILayout.Height(250));

                for (int i = 0; i < totalCount; i++)
                {
                    GameplayData data = db.GetLevelByIndex(i);
                    EditorGUILayout.BeginHorizontal();

                    string label = data != null
                        ? $"[{i + 1:D02}] {data.GameplayId} (Kule: {data.TowerCount}, Düşman: {data.EnemyCount})"
                        : $"[{i + 1:D02}] (Boş)";

                    EditorGUILayout.LabelField(label);

                    if (data != null && GUILayout.Button("Seç", GUILayout.Width(50)))
                    {
                        Selection.activeObject = data;
                        EditorGUIUtility.PingObject(data);
                    }

                    EditorGUILayout.EndHorizontal();
                }

                EditorGUILayout.EndScrollView();
                EditorGUILayout.EndVertical();
            }

            EditorGUILayout.Space(6);

            // Standart Inspector (Eğer manuel liste düzenleme istenirse)
            SerializedProperty levelsProp = serializedObject.FindProperty("levels");
            EditorGUILayout.PropertyField(levelsProp, new GUIContent("Seviye Listesi (Ham Liste)"), true);

            serializedObject.ApplyModifiedProperties();
        }

        private void PopulateFromResources(LevelDatabaseSO db)
        {
            string[] guids = AssetDatabase.FindAssets("t:GameplayData", new[] { "Assets/Resources/ScriptableObjects/Levels" });
            if (guids.Length == 0)
            {
                EditorUtility.DisplayDialog("Uyarı", "Assets/Resources/ScriptableObjects/Levels klasöründe GameplayData varlığı bulunamadı!", "Tamam");
                return;
            }

            List<GameplayData> foundList = new List<GameplayData>();
            foreach (string guid in guids)
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                GameplayData data = AssetDatabase.LoadAssetAtPath<GameplayData>(path);
                if (data != null)
                {
                    foundList.Add(data);
                }
            }

            // Seviye adına göre sırala (GameplayData_Level01, 02...)
            foundList = foundList.OrderBy(x => x.name).ToList();

            Undo.RecordObject(db, "Populate Levels from Resources");
            db.SetLevels(foundList);
            EditorUtility.SetDirty(db);
            AssetDatabase.SaveAssets();

            EditorUtility.DisplayDialog("Başarılı", $"Toplam {foundList.Count} adet seviye veritabanına eklendi ve sıralandı!", "Tamam");
        }
    }
}
#endif

