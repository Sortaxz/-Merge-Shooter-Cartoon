#if UNITY_EDITOR
using System.Collections.Generic;
using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using Game.Data;
using UI;

namespace Game.Editor
{
    /// <summary>
    /// Tüm TowerData_01..10, EnemyData_01..10 ve EconomySettings ScriptableObject varlıklarını
    /// Tier bazlı ekonomi dengesine göre yapılandıran editör aracı.
    /// </summary>
    public static class SetupEconomyAssetsEditor
    {
        private struct TowerBalanceRow
        {
            public int tier;
            public int buyCurrency;
            public int unlockLevel;
            public int unlockWave;
            public float poolWeight;
            public int maxUpgradeLevel;
            public int baseUpgradeCurrency;
            public float upgradeCostMult;
            public float dmgMult;
            public float speedMult;
            public float rangeMult;
            public float hpMult;
        }

        private static readonly TowerBalanceRow[] TowerBalanceTable = new TowerBalanceRow[]
        {
            new TowerBalanceRow { tier = 1,  buyCurrency = 50,    unlockLevel = 1,  unlockWave = 1, poolWeight = 1.00f, maxUpgradeLevel = 5, baseUpgradeCurrency = 35,   upgradeCostMult = 1.48f, dmgMult = 1.18f, speedMult = 1.08f, rangeMult = 1.05f, hpMult = 1.15f },
            new TowerBalanceRow { tier = 2,  buyCurrency = 115,   unlockLevel = 1,  unlockWave = 3, poolWeight = 0.75f, maxUpgradeLevel = 5, baseUpgradeCurrency = 65,   upgradeCostMult = 1.50f, dmgMult = 1.18f, speedMult = 1.08f, rangeMult = 1.05f, hpMult = 1.15f },
            new TowerBalanceRow { tier = 3,  buyCurrency = 240,   unlockLevel = 3,  unlockWave = 2, poolWeight = 0.55f, maxUpgradeLevel = 5, baseUpgradeCurrency = 120,  upgradeCostMult = 1.52f, dmgMult = 1.18f, speedMult = 1.08f, rangeMult = 1.05f, hpMult = 1.15f },
            new TowerBalanceRow { tier = 4,  buyCurrency = 480,   unlockLevel = 4,  unlockWave = 2, poolWeight = 0.45f, maxUpgradeLevel = 5, baseUpgradeCurrency = 210,  upgradeCostMult = 1.54f, dmgMult = 1.20f, speedMult = 1.09f, rangeMult = 1.05f, hpMult = 1.16f },
            new TowerBalanceRow { tier = 5,  buyCurrency = 900,   unlockLevel = 5,  unlockWave = 3, poolWeight = 0.38f, maxUpgradeLevel = 5, baseUpgradeCurrency = 360,  upgradeCostMult = 1.55f, dmgMult = 1.20f, speedMult = 1.09f, rangeMult = 1.06f, hpMult = 1.16f },
            new TowerBalanceRow { tier = 6,  buyCurrency = 1650,  unlockLevel = 6,  unlockWave = 3, poolWeight = 0.32f, maxUpgradeLevel = 6, baseUpgradeCurrency = 600,  upgradeCostMult = 1.56f, dmgMult = 1.20f, speedMult = 1.10f, rangeMult = 1.06f, hpMult = 1.16f },
            new TowerBalanceRow { tier = 7,  buyCurrency = 2900,  unlockLevel = 7,  unlockWave = 3, poolWeight = 0.28f, maxUpgradeLevel = 6, baseUpgradeCurrency = 980,  upgradeCostMult = 1.58f, dmgMult = 1.22f, speedMult = 1.10f, rangeMult = 1.06f, hpMult = 1.18f },
            new TowerBalanceRow { tier = 8,  buyCurrency = 5000,  unlockLevel = 8,  unlockWave = 4, poolWeight = 0.22f, maxUpgradeLevel = 6, baseUpgradeCurrency = 1550, upgradeCostMult = 1.60f, dmgMult = 1.22f, speedMult = 1.10f, rangeMult = 1.06f, hpMult = 1.18f },
            new TowerBalanceRow { tier = 9,  buyCurrency = 8500,  unlockLevel = 9,  unlockWave = 4, poolWeight = 0.18f, maxUpgradeLevel = 6, baseUpgradeCurrency = 2400, upgradeCostMult = 1.60f, dmgMult = 1.24f, speedMult = 1.12f, rangeMult = 1.07f, hpMult = 1.20f },
            new TowerBalanceRow { tier = 10, buyCurrency = 14000, unlockLevel = 10, unlockWave = 4, poolWeight = 0.15f, maxUpgradeLevel = 6, baseUpgradeCurrency = 3800, upgradeCostMult = 1.60f, dmgMult = 1.25f, speedMult = 1.12f, rangeMult = 1.08f, hpMult = 1.20f },
        };

        [MenuItem("Tools/Merge Shooter/Kule Tier Ekonomi Dengesini Uygula (Apply Tier Balance)")]
        public static void ApplyTowerTierBalanceAndPool()
        {
            List<TowerDataSO> poolList = new List<TowerDataSO>();

            for (int i = 0; i < TowerBalanceTable.Length; i++)
            {
                TowerBalanceRow row = TowerBalanceTable[i];
                string soPath = $"Assets/Resources/ScriptableObjects/Towers/TowerData_{row.tier:D2}.asset";
                TowerDataSO towerSO = AssetDatabase.LoadAssetAtPath<TowerDataSO>(soPath);
                if (towerSO == null || towerSO.Data == null) continue;

                string prefabPath = $"Assets/Resources/Prefabs/Towers/Tower{row.tier}_Prefab.prefab";
                GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(prefabPath);

                string spritePath = $"Assets/Picture/Guns/Gun{row.tier:D2}/Idle/Gun{row.tier:D2}-Idle_0.png";
                Sprite iconSprite = AssetDatabase.LoadAssetAtPath<Sprite>(spritePath);

                TowerData d = towerSO.Data;
                d.Tier = row.tier;
                if (prefab != null) d.TowerPrefab = prefab;
                if (iconSprite != null) d.Icon = iconSprite;
                d.BuyCurrency = row.buyCurrency;
                d.UnlockLevel = row.unlockLevel;
                d.UnlockWave = row.unlockWave;
                d.BuyPoolWeight = row.poolWeight;
                d.MaxUpgradeLevel = row.maxUpgradeLevel;
                d.BaseUpgradeCurrency = row.baseUpgradeCurrency;
                d.UpgradeCostMultiplier = row.upgradeCostMult;
                d.DamageMultiplier = row.dmgMult;
                d.AttackSpeedMultiplier = row.speedMult;
                d.RangeMultiplier = row.rangeMult;
                d.HealthMultiplier = row.hpMult;

                EditorUtility.SetDirty(towerSO);
                poolList.Add(towerSO);

                // Prefab üzerindeki gömülü Tower.data şablonunu da Tier ile senkronize et
                if (prefab != null)
                {
                    GameObject prefabRoot = PrefabUtility.LoadPrefabContents(prefabPath);
                    if (prefabRoot != null)
                    {
                        Tower prefabTower = prefabRoot.GetComponent<Tower>();
                        if (prefabTower != null)
                        {
                            prefabTower.SetDataTemplate(towerSO.GetClonedData());
                        }
                        PrefabUtility.SaveAsPrefabAsset(prefabRoot, prefabPath);
                        PrefabUtility.UnloadPrefabContents(prefabRoot);
                    }
                }
            }

            string econPath = "Assets/Resources/ScriptableObjects/EconomySettings.asset";
            EconomySettingsSO econ = AssetDatabase.LoadAssetAtPath<EconomySettingsSO>(econPath);
            if (econ == null)
            {
                econ = ScriptableObject.CreateInstance<EconomySettingsSO>();
                AssetDatabase.CreateAsset(econ, econPath);
            }

            econ.SetTowerBuyPool(poolList);

            // TierBalanceConfigs listesini SerializedObject üzerinden güncelle
            SerializedObject soEcon = new SerializedObject(econ);
            soEcon.FindProperty("useTierBalancedPricing").boolValue = true;
            soEcon.FindProperty("tierOneBaseBuyPrice").intValue = 50;
            soEcon.FindProperty("tierBuyGrowthMultiplier").floatValue = 1.90f;

            SerializedProperty configsProp = soEcon.FindProperty("tierBalanceConfigs");
            if (configsProp != null)
            {
                configsProp.arraySize = TowerBalanceTable.Length;
                for (int i = 0; i < TowerBalanceTable.Length; i++)
                {
                    TowerBalanceRow row = TowerBalanceTable[i];
                    SerializedProperty elem = configsProp.GetArrayElementAtIndex(i);
                    elem.FindPropertyRelative("tier").intValue = row.tier;
                    elem.FindPropertyRelative("baseBuyPrice").intValue = row.buyCurrency;
                    elem.FindPropertyRelative("tierPriceMultiplier").floatValue = 1.0f;
                    elem.FindPropertyRelative("tierInflationStep").intValue = Mathf.Max(5, Mathf.RoundToInt(row.buyCurrency * 0.08f));
                    elem.FindPropertyRelative("baseUpgradePrice").intValue = row.baseUpgradeCurrency;
                }
            }
            soEcon.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(econ);

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log($"[SetupEconomyAssetsEditor] {poolList.Count} adet kule Tier ekonomi dengesi ve EconomySettings.towerBuyPool başarıyla güncellendi!");
        }

        private struct EnemyBalanceRow
        {
            public int tier;
            public bool isBoss;
            public int goldReward;
            public float gemDropChance;
            public int gemReward;
        }

        private static readonly EnemyBalanceRow[] EnemyBalanceTable = new EnemyBalanceRow[]
        {
            new EnemyBalanceRow { tier = 1,  isBoss = false, goldReward = 10,  gemDropChance = 2.0f,  gemReward = 1 },
            new EnemyBalanceRow { tier = 2,  isBoss = false, goldReward = 16,  gemDropChance = 3.0f,  gemReward = 1 },
            new EnemyBalanceRow { tier = 3,  isBoss = false, goldReward = 26,  gemDropChance = 4.0f,  gemReward = 1 },
            new EnemyBalanceRow { tier = 4,  isBoss = false, goldReward = 42,  gemDropChance = 5.0f,  gemReward = 1 },
            new EnemyBalanceRow { tier = 5,  isBoss = true,  goldReward = 80,  gemDropChance = 20.0f, gemReward = 1 },
            new EnemyBalanceRow { tier = 6,  isBoss = false, goldReward = 110, gemDropChance = 7.0f,  gemReward = 1 },
            new EnemyBalanceRow { tier = 7,  isBoss = false, goldReward = 160, gemDropChance = 9.0f,  gemReward = 1 },
            new EnemyBalanceRow { tier = 8,  isBoss = false, goldReward = 240, gemDropChance = 12.0f, gemReward = 1 },
            new EnemyBalanceRow { tier = 9,  isBoss = false, goldReward = 360, gemDropChance = 15.0f, gemReward = 2 },
            new EnemyBalanceRow { tier = 10, isBoss = true,  goldReward = 600, gemDropChance = 50.0f, gemReward = 2 },
        };

        [MenuItem("Tools/Merge Shooter/Tam Ekonomi ve Sahne Kurulumunu Uygula (Apply All Phase 4)")]
        public static void ApplyAllPhase4EconomyAndScene()
        {
            ApplyTowerTierBalanceAndPool();
            ApplyEnemyEconomyBalance();
            SyncSceneEconomyReferences();
        }

        public static void ApplyEnemyEconomyBalance()
        {
            int updatedCount = 0;
            for (int i = 0; i < EnemyBalanceTable.Length; i++)
            {
                EnemyBalanceRow row = EnemyBalanceTable[i];
                string soPath = $"Assets/Resources/ScriptableObjects/Enemies/EnemyData_{row.tier:D2}.asset";
                EnemyDataSO enemySO = AssetDatabase.LoadAssetAtPath<EnemyDataSO>(soPath);
                if (enemySO == null || enemySO.Data == null) continue;

                EnemyData d = enemySO.Data;
                d.Tier = row.tier;
                d.IsBoss = row.isBoss;
                d.GoldReward = row.goldReward;
                d.GemDropChance = row.gemDropChance;
                d.GemReward = row.gemReward;

                EditorUtility.SetDirty(enemySO);
                updatedCount++;
            }

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log($"[SetupEconomyAssetsEditor] {updatedCount} adet düşman ekonomi verisi (EnemyData_01..10) dengelendi ve kaydedildi!");
        }

        public static void SyncSceneEconomyReferences()
        {
            var scene = EditorSceneManager.GetActiveScene();
            if (!scene.IsValid() || scene.path != "Assets/Scenes/Trail.unity")
            {
                scene = EditorSceneManager.OpenScene("Assets/Scenes/Trail.unity", OpenSceneMode.Single);
            }

            EconomySettingsSO econ = AssetDatabase.LoadAssetAtPath<EconomySettingsSO>("Assets/Resources/ScriptableObjects/EconomySettings.asset");

            GameManager gm = Object.FindAnyObjectByType<GameManager>();
            if (gm != null && econ != null)
            {
                gm.EconomySettings = econ;
                EditorUtility.SetDirty(gm);
            }

            CurrencyManager cm = Object.FindAnyObjectByType<CurrencyManager>();
            if (cm != null && econ != null)
            {
                cm.EconomySettings = econ;
                EditorUtility.SetDirty(cm);
            }

            ActionAreaController area = Object.FindAnyObjectByType<ActionAreaController>();
            if (area != null)
            {
                area.EnsureReferences();
                SerializedObject soArea = new SerializedObject(area);
                soArea.FindProperty("towerPrice").intValue = 50;
                soArea.FindProperty("shieldPrice").intValue = 35;
                soArea.FindProperty("recycleRefundAmount").intValue = 25;
                soArea.ApplyModifiedPropertiesWithoutUndo();
                EditorUtility.SetDirty(area);
            }

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            Debug.Log("[SetupEconomyAssetsEditor] Trail.unity sahne ekonomi ve ActionArea referansları güncellendi ve kaydedildi!");
        }
    }
}
#endif
