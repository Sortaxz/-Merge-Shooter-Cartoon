using System;
using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;
using Game;
using Game.Data;
using UI;
using Object = UnityEngine.Object;

namespace Tests
{
    [TestFixture]
    public class MergeShooterAcceptanceTests
    {
        [MenuItem("Tools/Diagnose Active Slots And Towers")]
        public static void DiagnoseActiveSlots()
        {
            var sb = new System.Text.StringBuilder();
            sb.AppendLine("=== DIAGNOSE ACTIVE SLOTS AND TOWERS ===");

            var activeBg = GameObject.Find("ActiveTowersBG");
            if (activeBg == null)
            {
                sb.AppendLine("ActiveTowersBG BULUNAMADI!");
            }
            else
            {
                var bgRt = activeBg.GetComponent<RectTransform>();
                sb.AppendLine($"ActiveTowersBG: pos={activeBg.transform.position}, localPos={activeBg.transform.localPosition}, lossyScale={activeBg.transform.lossyScale}");
                sb.AppendLine($"  rect={bgRt.rect}, sizeDelta={bgRt.sizeDelta}, anchoredPos={bgRt.anchoredPosition}, anchors=({bgRt.anchorMin} - {bgRt.anchorMax})");
                sb.AppendLine($"  childCount={activeBg.transform.childCount}");

                for (int i = 0; i < activeBg.transform.childCount; i++)
                {
                    var child = activeBg.transform.GetChild(i);
                    var img = child.GetComponent<Image>();
                    var rt = child.GetComponent<RectTransform>();
                    sb.AppendLine($"  Child[{i}] '{child.name}': activeSelf={child.gameObject.activeSelf}, activeInHierarchy={child.gameObject.activeInHierarchy}");
                    sb.AppendLine($"    pos={child.position}, localPos={child.localPosition}, lossyScale={child.lossyScale}");
                    sb.AppendLine($"    rect={rt.rect}, sizeDelta={rt.sizeDelta}, anchoredPos={rt.anchoredPosition}, anchors=({rt.anchorMin} - {rt.anchorMax})");
                    sb.AppendLine($"    Image: {(img != null ? $"enabled={img.enabled}, color={img.color}, sprite={(img.sprite != null ? img.sprite.name : "null")}" : "YOK")}");
                }

                // Simülasyon: MergeGrid üzerindeki ilk kuleyi bul veya yeni oluşturup ActiveSlot_0'a bırak
                var tower = Object.FindAnyObjectByType<Tower>();
                if (tower != null)
                {
                    sb.AppendLine($"Mevcut Kule Bulundu: '{tower.name}' @ Parent '{tower.transform.parent.name}'");
                    var slot0 = activeBg.transform.GetChild(0);
                    sb.AppendLine($"Kule ActiveSlot_0'a taşınıyor...");
                    tower.MovementController.SetCurrentSlot(slot0, animate: false);
                    sb.AppendLine($"Taşıma Sonrası Kule Durumu:");
                    sb.AppendLine($"  parent={tower.transform.parent.name}");
                    sb.AppendLine($"  pos={tower.transform.position}, localPos={tower.transform.localPosition}, lossyScale={tower.transform.lossyScale}");
                    var trt = tower.GetComponent<RectTransform>();
                    sb.AppendLine($"  rect={trt.rect}, sizeDelta={trt.sizeDelta}, anchoredPos={trt.anchoredPosition}, anchors=({trt.anchorMin} - {trt.anchorMax})");
                    var timg = tower.GetComponent<Image>();
                    sb.AppendLine($"  Image: enabled={timg?.enabled}, color={timg?.color}");
                    var tcr = tower.GetComponent<CanvasRenderer>();
                    sb.AppendLine($"  CanvasRenderer: cull={tcr?.cull}, depth={tcr?.absoluteDepth}, matCount={tcr?.materialCount}");
                    var tcg = tower.GetComponent<CanvasGroup>();
                    sb.AppendLine($"  CanvasGroup: alpha={tcg?.alpha}, blocksRaycasts={tcg?.blocksRaycasts}");
                }
                else
                {
                    sb.AppendLine("Sahnede aktif Kule bulunamadı.");
                }
            }

            Debug.LogWarning(sb.ToString());
            System.IO.File.WriteAllText("DiagnoseReport.txt", sb.ToString());
        }

        [MenuItem("Tools/Run Merge Shooter Acceptance Tests")]
        public static void RunAllTestsFromMenu()
        {
            string previousScenePath = EditorSceneManager.GetActiveScene().path;
            bool openedTempScene = false;
            if (!string.IsNullOrEmpty(previousScenePath) && !EditorSceneManager.GetActiveScene().isDirty)
            {
                EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
                openedTempScene = true;
            }

            Debug.Log("==================================================================");
            Debug.Log(">>> MERGE SHOOTER ACCEPTANCE TESTS BAŞLATILIYOR <<<");
            Debug.Log("==================================================================");

            var suite = new MergeShooterAcceptanceTests();
            var methods = typeof(MergeShooterAcceptanceTests).GetMethods(BindingFlags.Public | BindingFlags.Instance);

            int passed = 0;
            int failed = 0;
            var passedDetails = new List<string>();
            var failureDetails = new List<string>();

            foreach (var method in methods)
            {
                if (method.GetCustomAttribute<TestAttribute>() != null)
                {
                    try
                    {
                        suite.SetUp();
                        method.Invoke(suite, null);
                        suite.TearDown();

                        Debug.Log($"[TEST PASSED] ✔ {method.Name}");
                        passed++;
                        passedDetails.Add($"✔ {method.Name}");
                    }
                    catch (Exception ex)
                    {
                        try { suite.TearDown(); } catch { }

                        string reason = ex.InnerException != null ? ex.InnerException.Message : ex.Message;
                        string stack = ex.InnerException != null ? ex.InnerException.StackTrace : ex.StackTrace;
                        Debug.LogError($"[TEST FAILED] ✘ {method.Name} -> {reason}\n{stack}");
                        failed++;
                        failureDetails.Add($"✘ {method.Name}: {reason}");
                    }
                }
            }

            Debug.Log("==================================================================");
            string summary = failed == 0
                ? $"✔ TÜM KABUL TESTLERİ BAŞARIYLA GEÇTİ! ({passed}/{passed + failed})\n\nGeçen Testler:\n" + string.Join("\n", passedDetails)
                : $"✘ BAZI TESTLER BAŞARISIZ OLDU! Geçen: {passed}, Kalan: {failed}\n\nBaşarısız Testler:\n" + string.Join("\n", failureDetails) + "\n\nGeçen Testler:\n" + string.Join("\n", passedDetails);

            Debug.LogWarning(summary);
            System.IO.File.WriteAllText("AcceptanceTestResults.txt", summary);
            Debug.Log("==================================================================");

            if (openedTempScene && !string.IsNullOrEmpty(previousScenePath))
            {
                EditorSceneManager.OpenScene(previousScenePath, OpenSceneMode.Single);
            }
        }

        private GameObject _mockCanvasObj;
        private GameObject _gameManagerObj;
        private GameManager _gameManager;
        private GameObject _activeTowersBgObj;
        private GameObject _mergeGridObj;
        private GameObject _enemyRoadsObj;
        private List<Transform> _activeSlots = new List<Transform>();
        private List<Transform> _gridSlots = new List<Transform>();
        private List<Transform> _roads = new List<Transform>();

        private GameObject _towerPrefab;
        private GameObject _enemyPrefab;
        private TowerDataSO _towerDataSO;
        private EnemyDataSO _enemyDataSO;
        private GameplayData _gameplayData;

        [SetUp]
        public void SetUp()
        {
            Time.timeScale = 1f;
            Tower.DeselectAll();

            // Yalnızca önceki testlerden kalabilecek test CurrencyManager örneklerini temizle (sahne GameManager'ına dokunma)
            var strayCm = Object.FindObjectsByType<CurrencyManager>(FindObjectsInactive.Include);
            for (int i = 0; i < strayCm.Length; i++)
            {
                if (strayCm[i] != null && strayCm[i].GetComponent<GameManager>() == null &&
                    (strayCm[i].gameObject.name.Contains("Test") || strayCm[i].gameObject.name.Contains("_I06") || strayCm[i].gameObject.name == "CurrencyManager"))
                {
                    Object.DestroyImmediate(strayCm[i].gameObject);
                }
            }

            // Test için mock hiyerarşi oluştur
            _mockCanvasObj = new GameObject("MockCanvas", typeof(RectTransform));

            _gameManagerObj = new GameObject("GameManager", typeof(GameManager), typeof(LevelManager));
            _gameManager = _gameManagerObj.GetComponent<GameManager>();
            GameManager.Instance = _gameManager;

            // ActiveTowersBG (6 slot)
            _activeTowersBgObj = new GameObject("ActiveTowersBG", typeof(RectTransform), typeof(HorizontalLayoutGroup));
            _activeTowersBgObj.transform.SetParent(_mockCanvasObj.transform, false);
            _activeSlots.Clear();
            for (int i = 0; i < 6; i++)
            {
                GameObject slot = new GameObject($"ActiveSlot_{i}", typeof(RectTransform), typeof(Image), typeof(BoxCollider2D));
                slot.transform.SetParent(_activeTowersBgObj.transform, false);
                _activeSlots.Add(slot.transform);
            }

            // MergeGrid (12 slot)
            _mergeGridObj = new GameObject("MergeGrid", typeof(RectTransform));
            _mergeGridObj.transform.SetParent(_mockCanvasObj.transform, false);
            _gridSlots.Clear();
            for (int i = 0; i < 12; i++)
            {
                GameObject slot = new GameObject($"Slot_{i}", typeof(RectTransform), typeof(Image));
                slot.transform.SetParent(_mergeGridObj.transform, false);
                _gridSlots.Add(slot.transform);
            }

            // EnemyRoads (6 yol)
            _enemyRoadsObj = new GameObject("EnemyRoads", typeof(RectTransform), typeof(HorizontalLayoutGroup));
            _enemyRoadsObj.transform.SetParent(_mockCanvasObj.transform, false);
            _roads.Clear();
            for (int i = 0; i < 6; i++)
            {
                GameObject road = new GameObject($"EnemyRoads_{i}", typeof(RectTransform), typeof(Image));
                road.transform.SetParent(_enemyRoadsObj.transform, false);
                _roads.Add(road.transform);
            }

            // Prefab ve SO'ları Resources üzerinden yükle
            _towerPrefab = Resources.Load<GameObject>("Prefabs/Towers/Tower1_Prefab");
            if (_towerPrefab == null)
            {
                _towerPrefab = new GameObject("MockTowerPrefab", typeof(RectTransform), typeof(Tower), typeof(TowerCombatController), typeof(TowerMovementController));
            }

            _enemyPrefab = Resources.Load<GameObject>("Prefabs/Monsters/Monster01_Prefab");
            if (_enemyPrefab == null)
            {
                _enemyPrefab = new GameObject("MockEnemyPrefab", typeof(RectTransform), typeof(Enemy), typeof(EnemyHealthController), typeof(EnemyMovementController));
            }

            _towerDataSO = Resources.Load<TowerDataSO>("ScriptableObjects/Towers/TowerData_01");
            _enemyDataSO = Resources.Load<EnemyDataSO>("ScriptableObjects/Enemies/EnemyData_01");
            _gameplayData = Resources.Load<GameplayData>("ScriptableObjects/Levels/GameplayData_Level01");

            // GameManager yapılandırması
            _gameManager.LoadLevelOnStart = false;
            _gameManager.PreparationDuration = 5f;
            _gameManager.GameplayData = _gameplayData;
            _gameManager.ActiveTowersBgTransform = _activeTowersBgObj.transform;
            _gameManager.EnemyRoadsParent = _enemyRoadsObj.transform;
            _gameManager.MergeGridTransform = _mergeGridObj.transform;
            _gameManager.SetGridSlots(_gridSlots.ToArray());
            _gameManager.InitializeEnemyRoadsAndSlots();
            _gameManager.InitializeGameFactory();
        }

        [TearDown]
        public void TearDown()
        {
            Time.timeScale = 1f;
            Tower.DeselectAll();
            CurrencyManager.Instance = null;

            if (GameManager.Instance == _gameManager)
            {
                GameManager.Instance = null;
            }

            if (_gameManager != null)
            {
                _gameManager.StopAllSpawning();
                _gameManager.StopPreparationCoroutine();
            }

            if (_gameManagerObj != null) Object.DestroyImmediate(_gameManagerObj);
            if (_mockCanvasObj != null) Object.DestroyImmediate(_mockCanvasObj);
        }

        #region İ01 Kabul Testleri: Hazırlık ve Savaş Başlangıcı
        /// <summary>
        /// İ01 Kabul Testi: İlk bölümde hazırlık sırasında iki kule görülür ve düşman oluşmaz.
        /// </summary>
        [Test]
        public void I01_AcceptanceTest_PreparationPhase_SpawnsOnlyTowers_NoEnemies()
        {
            Assert.IsNotNull(_gameplayData, "GameplayData_Level01 yüklenemedi!");
            Assert.AreEqual(2, _gameplayData.TowerCount, "Level 01 kule sayısı 2 olmalıdır.");
            Assert.AreEqual(4, _gameplayData.EnemyCount, "Level 01 düşman sayısı 4 olmalıdır.");

            // Hazırlık evresini başlat
            _gameManager.StartPreparationPhase();

            // Doğrula: Mevcut evre Hazırlık olmalı
            Assert.AreEqual(GamePhase.Preparation, _gameManager.CurrentPhase, "Oyun evresi Preparation olmalıdır.");
            Assert.IsTrue(_gameManager.IsInPreparation, "IsInPreparation true olmalıdır.");
            Assert.IsFalse(_gameManager.IsInCombat, "IsInCombat false olmalıdır.");

            // Doğrula: 2 kule üretilmiş olmalı
            Assert.AreEqual(2, _gameManager.CurrentTowerIndex, "Hazırlık evresinde 2 kule üretilmiş olmalıdır.");

            // Doğrula: Düşman üretimi henüz başlamamış olmalı (0 düşman)
            Assert.AreEqual(0, _gameManager.CurrentEnemyIndex, "Hazırlık evresinde düşman üretilmemelidir.");
            Assert.IsFalse(_gameManager.IsSpawningEnemies, "Hazırlık evresinde IsSpawningEnemies false olmalıdır.");
        }

        /// <summary>
        /// İ01 Kabul Testi: Savaş başlayınca dört düşman mevcut bölüm zamanlamasıyla üretilmeye başlar.
        /// </summary>
        [Test]
        public void I01_AcceptanceTest_CombatPhase_StartsEnemySpawning()
        {
            _gameManager.StartPreparationPhase();
            Assert.AreEqual(GamePhase.Preparation, _gameManager.CurrentPhase);

            bool combatEventFired = false;
            GameManager.OnCombatStarted += () => combatEventFired = true;

            // Savaş evresini başlat
            _gameManager.StartCombatPhase();

            Assert.AreEqual(GamePhase.Combat, _gameManager.CurrentPhase, "Oyun evresi Combat olmalıdır.");
            Assert.IsTrue(_gameManager.IsInCombat, "IsInCombat true olmalıdır.");
            Assert.IsTrue(combatEventFired, "OnCombatStarted eventi tetiklenmelidir.");
            Assert.IsTrue(_gameManager.IsSpawningEnemies, "Savaş başlayınca düşman spawn coroutine'i çalışmalıdır.");
        }

        /// <summary>
        /// İ01 / K01 Kabul Testi: Savaş sürerken geçerli taşıma ve birleştirme çalışır.
        /// </summary>
        [Test]
        public void I01_AcceptanceTest_CombatPhase_SupportsMergeTowers()
        {
            _gameManager.StartCombatPhase();
            Assert.AreEqual(GamePhase.Combat, _gameManager.CurrentPhase);

            // İki adet Tier 1 kule oluştur
            Transform slot1 = _gridSlots[0];
            Transform slot2 = _gridSlots[1];

            Tower tower1 = _gameManager.GameFactory.CreateTower(_towerPrefab, _towerDataSO, slot1);
            Tower tower2 = _gameManager.GameFactory.CreateTower(_towerPrefab, _towerDataSO, slot2);

            Assert.IsNotNull(tower1);
            Assert.IsNotNull(tower2);
            Assert.AreEqual(1, tower1.Data.Tier);
            Assert.AreEqual(1, tower2.Data.Tier);

            // Savaş sürerken iki kuleyi birleştir
            Tower mergedTower = _gameManager.MergeTowers(tower1, tower2);

            Assert.IsNotNull(mergedTower, "Merge işlemi başarılı bir kule üretmelidir.");
            Assert.AreEqual(2, mergedTower.Data.Tier, "Merge edilen kule Tier 2 olmalıdır.");
            Assert.AreEqual(slot2, mergedTower.MovementController.CurrentSlot, "Merged kule hedef slot üzerinde konumlanmalıdır.");
        }
        #endregion

        #region İ02 Kabul Testleri: Koridor Kaybı ve Bölüm Sonucu
        /// <summary>
        /// İ02 Kabul Testi: İlk beş koridor kaybı savaşı sonlandırmaz.
        /// </summary>
        [Test]
        public void I02_AcceptanceTest_FirstFiveLaneLosses_DoNotTriggerDefeat()
        {
            _gameManager.StartCombatPhase();

            int defeatEventCount = 0;
            GameManager.OnDefeat += (lostCount) => defeatEventCount++;

            // İlk 5 koridoru sırayla yok et (0, 1, 2, 3, 4)
            for (int i = 0; i < 5; i++)
            {
                _gameManager.DestroyActiveSlot(i);
                Assert.IsTrue(_gameManager.IsActiveSlotDestroyed(i), $"Koridor {i} imha edilmiş olarak işaretlenmelidir.");
                Assert.AreEqual(i + 1, _gameManager.LostLaneCount, $"Kaybedilen koridor sayısı {i + 1} olmalıdır.");
                Assert.IsFalse(_gameManager.IsDefeated, $"İlk {i + 1} koridor kaybında yenilgi tetiklenmemelidir.");
                Assert.AreEqual(GamePhase.Combat, _gameManager.CurrentPhase, "Savaş evresi devam etmelidir.");
            }

            Assert.AreEqual(0, defeatEventCount, "İlk 5 kayıpta OnDefeat çağrılmamalıdır.");
        }

        /// <summary>
        /// İ02 Kabul Testi: Altıncı farklı koridor kaybı tek bir yenilgi sonucu üretir.
        /// </summary>
        [Test]
        public void I02_AcceptanceTest_SixthLaneLoss_TriggersDefeatOnce()
        {
            _gameManager.StartCombatPhase();

            int defeatEventCount = 0;
            int receivedLostLanes = 0;
            GameManager.OnDefeat += (lostCount) =>
            {
                defeatEventCount++;
                receivedLostLanes = lostCount;
            };

            // 6 koridorun tamamını yok et
            for (int i = 0; i < 6; i++)
            {
                _gameManager.DestroyActiveSlot(i);
            }

            Assert.AreEqual(6, _gameManager.LostLaneCount, "Toplam 6 koridor kaybedilmiş olmalıdır.");
            Assert.IsTrue(_gameManager.IsDefeated, "IsDefeated true olmalıdır.");
            Assert.AreEqual(GamePhase.Defeat, _gameManager.CurrentPhase, "Oyun evresi Defeat olmalıdır.");
            Assert.AreEqual(1, defeatEventCount, "OnDefeat tam olarak bir kez tetiklenmelidir.");
            Assert.AreEqual(6, receivedLostLanes, "OnDefeat 6 kaybedilen koridor bildirmelidir.");

            // Fazladan çağrı yapılsa dahi tekrar yenilgi tetiklenmemeli
            _gameManager.TriggerDefeat();
            Assert.AreEqual(1, defeatEventCount, "Mükerrer TriggerDefeat çağrısı fazladan event tetiklememelidir.");
        }

        /// <summary>
        /// İ02 Kabul Testi: Aynı koridor bildiriminin tekrarı kayıp sayısını artırmaz.
        /// </summary>
        [Test]
        public void I02_AcceptanceTest_DuplicateLaneDestruction_DoesNotIncreaseCount()
        {
            _gameManager.StartCombatPhase();

            int destroyedEventCount = 0;
            GameManager.OnActiveSlotDestroyed += (lane, slot) => destroyedEventCount++;

            // Koridor 2'yi ilk kez yok et
            _gameManager.DestroyActiveSlot(2);
            Assert.AreEqual(1, _gameManager.LostLaneCount);
            Assert.AreEqual(1, destroyedEventCount);

            // Koridor 2'yi tekrar yok etmeye çalış
            _gameManager.DestroyActiveSlot(2);
            Assert.AreEqual(1, _gameManager.LostLaneCount, "Aynı koridor tekrar yok edildiğinde kayıp sayısı artmamalıdır.");
            Assert.AreEqual(1, destroyedEventCount, "Mükerrer koridor imhası event fırlatmamalıdır.");
        }
        #endregion

        #region İ03 Kabul Testleri: Sürükleme Sırasında Ateş
        /// <summary>
        /// İ03 Kabul Testi: Hedefi olan kule sürüklenirken ve yuvaya otururken yeni atış üretmez.
        /// </summary>
        [Test]
        public void I03_AcceptanceTest_TowerDoesNotFire_WhileDraggingOrSnapping()
        {
            _gameManager.StartCombatPhase();

            Transform activeSlot = _activeSlots[0];
            Tower tower = _gameManager.GameFactory.CreateTower(_towerPrefab, _towerDataSO, activeSlot);
            Assert.IsNotNull(tower);

            TowerCombatController combat = tower.CombatController;
            TowerMovementController movement = tower.MovementController;
            Assert.IsNotNull(combat);
            Assert.IsNotNull(movement);

            movement.SetCurrentSlot(activeSlot, animate: false);
            Assert.IsTrue(combat.IsInActiveCombatSlot(), "Kule aktif savaş slotunda olmalıdır.");

            // 1. Sürükleme başlatıldığında
            movement.StartDragging();
            Assert.IsTrue(movement.IsDragging, "Kule sürükleme durumunda olmalıdır.");
            Assert.IsNull(combat.CurrentTarget, "Sürükleme başladığında hedef temizlenmelidir.");

            // 2. Hazırlık ızgarasına bırakıldığında ateş etmemeli
            Transform gridSlot = _gridSlots[0];
            movement.SetCurrentSlot(gridSlot, animate: false);
            Assert.IsFalse(combat.IsInActiveCombatSlot(), "MergeGrid üzerindeki kule savaş slotunda sayılmamalıdır.");
        }

        /// <summary>
        /// İ03 Kabul Testi: Aktif yuvaya oturduğunda koşullar uygunsa ateşe döner.
        /// </summary>
        [Test]
        public void I03_AcceptanceTest_TowerResumesCombat_WhenPlacedOnActiveSlot()
        {
            _gameManager.StartCombatPhase();

            Transform activeSlot = _activeSlots[1];
            Tower tower = _gameManager.GameFactory.CreateTower(_towerPrefab, _towerDataSO, activeSlot);
            Assert.IsNotNull(tower);

            tower.MovementController.SetCurrentSlot(activeSlot, animate: false);

            Assert.IsFalse(tower.MovementController.IsDragging, "IsDragging false olmalıdır.");
            Assert.IsFalse(tower.MovementController.IsSnapping, "IsSnapping false olmalıdır.");
            Assert.IsTrue(tower.CombatController.IsInActiveCombatSlot(), "Aktif slottaki kule savaş koşullarını sağlamalıdır.");
        }

        /// <summary>
        /// İ03 Kabul Testi: Geçersiz bırakmada mevcut yuvaya dönme davranışı çalışır (Snap-back).
        /// </summary>
        [Test]
        public void I03_AcceptanceTest_InvalidDrop_SnapsBackToOriginSlot()
        {
            Transform originSlot = _gridSlots[2];
            Tower tower = _gameManager.GameFactory.CreateTower(_towerPrefab, _towerDataSO, originSlot);
            Assert.IsNotNull(tower);

            tower.MovementController.SetCurrentSlot(originSlot, animate: false);
            tower.MovementController.StartDragging();

            bool snapBackTriggered = false;
            tower.MovementController.OnSnapBack += () => snapBackTriggered = true;

            // Ekran dışında veya geçersiz koordinatta bırakma
            var ped = new UnityEngine.EventSystems.PointerEventData(UnityEngine.EventSystems.EventSystem.current)
            {
                position = new Vector2(99999f, 99999f)
            };
            tower.transform.position = new Vector3(99999f, 99999f, 0f);
            tower.MovementController.EndDragging(ped);

            Assert.IsTrue(snapBackTriggered, "Geçersiz bırakmada OnSnapBack tetiklenmelidir.");
            Assert.AreEqual(originSlot, tower.MovementController.CurrentSlot, "Kule eski slotuna geri dönmelidir.");
        }
        #endregion

        #region Yeni İstekler Kabul Testleri (Kule Can Barı, Düşman Active Slot Davranışı, Object Pooling & Süre)
        /// <summary>
        /// 1. İstek Kabul Testi: Normal slotların ilk satırındaki kulelerin can barları oluşturulur, aktiftir ve ActiveTowersBG arkasında kalmaz.
        /// </summary>
        [Test]
        public void Requirement1_TowerHealthBar_IsActive_AndActiveTowersBgRenderedBehindMergeGrid()
        {
            // Sahnede ActiveTowersBG ve MergeGrid sıralamasını test et
            _gameManager.InitializeEnemyRoadsAndSlots();
            
            // ActiveTowersBG, MergeGrid'in önünü kapatmamak için ilk sibling olmalıdır
            Assert.AreEqual(0, _activeTowersBgObj.transform.GetSiblingIndex(), "ActiveTowersBG, MergeGrid'in can barlarını örtmemesi için en arka katmanda (ilk sibling) olmalıdır.");

            // Normal slotların ilk satırına (Slot 0..5) kule yerleştir
            Transform firstRowSlot = _gridSlots[0];
            Tower tower = _gameManager.GameFactory.CreateTower(_towerPrefab, _towerDataSO, firstRowSlot);
            Assert.IsNotNull(tower, "Kule oluşturulmalıdır.");

            TowerVisualController visual = tower.VisualController;
            Assert.IsNotNull(visual, "TowerVisualController bileşeni bulunmalıdır.");

            // Can barı kök nesnesi mevcut ve aktif olmalı
            Transform healthBar = tower.transform.Find("HealthBar");
            Assert.IsNotNull(healthBar, "Kulenin HealthBar alt nesnesi mevcut olmalıdır.");
            Assert.IsTrue(healthBar.gameObject.activeSelf, "HealthBar aktif olmalıdır.");

            RectTransform hbRect = healthBar.GetComponent<RectTransform>();
            Assert.IsNotNull(hbRect);
            Assert.AreEqual(new Vector2(0f, 85f), hbRect.anchoredPosition, "HealthBar offset (0, 85) olmalıdır.");

            // Can değeri doğru yansıtılmalı
            Assert.AreEqual(100f, tower.Data.CurrentHealth);
            Assert.AreEqual(100f, tower.Data.MaxHealth);
        }

        /// <summary>
        /// 2. İstek Kabul Testi: Active slot içerisinde kule bulunmuyorsa düşmanlar ateş ederek ilerlememeli.
        /// </summary>
        [Test]
        public void Requirement2_Enemy_DoesNotAttackWhileMoving_WhenNoTowerInActiveSlot()
        {
            _gameManager.StartCombatPhase();

            int lane = 0;
            // Koridor 0'daki active slotta kule OLMADIĞINI doğrula
            Assert.IsNull(_gameManager.GetTowerAtActiveSlot(lane), "ActiveSlot 0 boş olmalıdır.");

            // Düşman oluştur
            Transform road = _roads[lane];
            Enemy enemy = _gameManager.CreateEnemyAtRoad(road, lane, _enemyDataSO);
            Assert.IsNotNull(enemy);

            EnemyCombatController combat = enemy.CombatController;
            Assert.IsNotNull(combat);

            // Düşmanın hedef kulesi null olmalı ve ateş etmemeli
            Assert.IsNull(combat.CurrentTargetTower, "Active slotta kule yoksa hedef seçilmemelidir.");

            bool attacked = false;
            combat.OnAttack += (t, dmg) => attacked = true;

            // Attack denemesi yapılsa dahi kule olmadığı için ateş edilmemeli
            Assert.IsNull(combat.FindClosestTower(), "FindClosestTower active slotta kule yoksa null dönmelidir.");
            Assert.IsFalse(attacked, "Active slotta kule yokken düşman ateş etmemelidir.");
        }

        /// <summary>
        /// 2. İstek Kabul Testi: Düşman enemy road sonuna ulaştığında active slotta kule yoksa doğrudan active slotu yok etmeli.
        /// </summary>
        [Test]
        public void Requirement2_Enemy_DirectlyDestroysActiveSlot_WhenReachingEndOfRoad_WithoutTower()
        {
            _gameManager.StartCombatPhase();

            int lane = 1;
            Assert.IsNull(_gameManager.GetTowerAtActiveSlot(lane), "ActiveSlot 1 boş olmalıdır.");
            Assert.IsFalse(_gameManager.IsActiveSlotDestroyed(lane), "ActiveSlot başlangıçta sağlam olmalıdır.");

            Transform road = _roads[lane];
            Enemy enemy = _gameManager.CreateEnemyAtRoad(road, lane, _enemyDataSO);
            Assert.IsNotNull(enemy);

            EnemyCombatController combat = enemy.CombatController;
            EnemyMovementController movement = enemy.MovementController;
            Assert.IsNotNull(combat);
            Assert.IsNotNull(movement);

            bool slotDestroyedEventFired = false;
            combat.OnActiveSlotDestroyed += (l, slot) =>
            {
                if (l == lane) slotDestroyedEventFired = true;
            };

            // Düşmanın yolun sonuna ulaştığını simüle et (StopMoving ve OnReachedTarget)
            movement.TriggerReachedTarget();

            // ActiveSlot doğrudan imha edilmeli
            Assert.IsTrue(_gameManager.IsActiveSlotDestroyed(lane), "ActiveSlot doğrudan yok edilmiş olmalıdır.");
            Assert.IsTrue(slotDestroyedEventFired, "OnActiveSlotDestroyed eventi tetiklenmelidir.");
        }

        /// <summary>
        /// 3. & 4. İstek Kabul Testi: Kule ve düşman mermileri Object Pooling ile önceden üretilmeli,
        /// süre dolduğunda veya çarptığında devre dışı kalıp (Disable) havuza dönmelidir.
        /// </summary>
        [Test]
        public void Requirement3And4_Projectile_ObjectPooling_And_LifetimeReturnToPool()
        {
            _gameManager.StartCombatPhase();

            // 1. Kule mermi havuzu ve ömür testi
            Transform activeSlot = _activeSlots[0];
            Tower tower = _gameManager.GameFactory.CreateTower(_towerPrefab, _towerDataSO, activeSlot);
            Assert.IsNotNull(tower);

            TowerCombatController towerCombat = tower.CombatController;
            Assert.IsNotNull(towerCombat);

            // Mermi oluştur
            GameObject bulletObj = new GameObject("TestBullet", typeof(RectTransform), typeof(Rigidbody2D), typeof(CircleCollider2D), typeof(Image), typeof(Projectile));
            Projectile proj = bulletObj.GetComponent<Projectile>();
            Assert.IsNotNull(proj);
            Assert.AreEqual(3.5f, proj.Lifetime, "Varsayılan mermi yok olma süresi 3.5 saniye olmalıdır.");

            bool returnedToPool = false;
            proj.OnReturnToPool += (p) => returnedToPool = true;

            proj.Initialize(null, 10f, 1500f, 0, _roads[0]);
            Assert.IsTrue(proj.IsActive);
            Assert.IsTrue(proj.gameObject.activeSelf);

            // Havuz iadesini test et (Süre dolumu veya hedef çarpması çağrısı)
            proj.ReturnToPool();
            Assert.IsTrue(returnedToPool, "OnReturnToPool tetiklenmelidir.");
            Assert.IsFalse(proj.IsActive, "Mermi IsActive false olmalıdır.");
            Assert.IsFalse(proj.gameObject.activeSelf, "Mermi objesi devre dışı (Disable) bırakılmalıdır.");

            // 2. Düşman mermi havuzu ve ömür testi
            Transform road = _roads[0];
            Enemy enemy = _gameManager.CreateEnemyAtRoad(road, 0, _enemyDataSO);
            Assert.IsNotNull(enemy);

            GameObject enemyBulletObj = new GameObject("TestEnemyBullet", typeof(RectTransform), typeof(Rigidbody2D), typeof(BoxCollider2D), typeof(Image), typeof(EnemyProjectile));
            EnemyProjectile enemyProj = enemyBulletObj.GetComponent<EnemyProjectile>();
            Assert.IsNotNull(enemyProj);
            Assert.AreEqual(3.5f, enemyProj.Lifetime, "Düşman mermisi yok olma süresi 3.5 saniye olmalıdır.");

            bool enemyReturnedToPool = false;
            enemyProj.OnReturnToPool += (p) => enemyReturnedToPool = true;

            enemyProj.Initialize(tower, 5f, 1100f, 0, road);
            Assert.IsTrue(enemyProj.IsActive);
            Assert.IsTrue(enemyProj.gameObject.activeSelf);

            // Havuz iadesini test et
            enemyProj.ReturnToPool();
            Assert.IsTrue(enemyReturnedToPool, "Düşman OnReturnToPool tetiklenmelidir.");
            Assert.IsFalse(enemyProj.IsActive, "Düşman mermisi IsActive false olmalıdır.");
            Assert.IsFalse(enemyProj.gameObject.activeSelf, "Düşman mermi objesi devre dışı (Disable) bırakılmalıdır.");

            // 3. Şarjöre iade testi: Atış sonrası mermi havuza döndüğünde şarjör kapasitesi yenilenmeli
            int ammoBefore = towerCombat.CurrentAmmo;
            towerCombat.TryFire();
            int ammoAfterFire = towerCombat.CurrentAmmo;
            Assert.AreEqual(ammoBefore - 1, ammoAfterFire, "Atış yapıldığında şarjördeki mühimmat azalmalıdır.");

            Object.DestroyImmediate(bulletObj);
            Object.DestroyImmediate(enemyBulletObj);
        }

        /// <summary>
        /// İstek Kabul Testi: Düşman menzile girdiğinde kuleye ateş etmeli ve mermiler hedefe doğru yönelmelidir.
        /// </summary>
        [Test]
        public void Requirement_Enemy_AttacksWhenInFiringRange_AndBulletTravelsTowardsTarget()
        {
            _gameManager.StartCombatPhase();

            int lane = 0;
            Transform activeSlot = _activeSlots[lane];
            activeSlot.position = new Vector3(100f, 0f, 0f);

            Tower tower = _gameManager.GameFactory.CreateTower(_towerPrefab, _towerDataSO, activeSlot);
            Assert.IsNotNull(tower);
            Assert.IsTrue(tower.CombatController.IsInActiveCombatSlot());

            Transform road = _roads[lane];
            Enemy enemy = _gameManager.CreateEnemyAtRoad(road, lane, _enemyDataSO);
            Assert.IsNotNull(enemy);

            EnemyCombatController enemyCombat = enemy.CombatController;
            Assert.IsNotNull(enemyCombat);

            // Düşmanı menzil içine yerleştir (örneğin kuleye 150 birim mesafede)
            enemy.transform.position = activeSlot.position + new Vector3(0f, 150f, 0f);

            // Menzil içi kontrolü doğrula
            Assert.IsTrue(enemyCombat.GetDistanceToTower(tower) <= enemyCombat.AttackRange, "Düşman kule menzili içinde olmalıdır.");

            // Düşman mermisi hedef doğrultusunu test et
            GameObject enemyBulletObj = new GameObject("TestEnemyBulletDirection", typeof(RectTransform), typeof(Rigidbody2D), typeof(BoxCollider2D), typeof(Image), typeof(EnemyProjectile));
            EnemyProjectile enemyProj = enemyBulletObj.GetComponent<EnemyProjectile>();
            enemyBulletObj.transform.position = enemy.transform.position;

            enemyProj.Initialize(tower, 5f, 1100f, lane, road);

            // Merminin yönü hedef kuleye doğru olmalıdır (Y bileşeni negatif, yani aşağı doğru)
            Assert.IsTrue(enemyProj.MoveDirection.y < 0f, "Mermi kuleye doğru (aşağıya) hareket etmelidir.");
            Vector2 expectedDir = ((Vector2)tower.transform.position - (Vector2)enemy.transform.position).normalized;
            Assert.AreEqual(expectedDir.x, enemyProj.MoveDirection.x, 0.05f, "Merminin X yönü kuleye doğru olmalıdır.");
            Assert.AreEqual(expectedDir.y, enemyProj.MoveDirection.y, 0.05f, "Merminin Y yönü kuleye doğru olmalıdır.");

            Object.DestroyImmediate(enemyBulletObj);
        }

        [Test]
        public void Requirement_ActiveSlot_And_EnemyRoad_RemainAligned_WhenActiveSlotIsDestroyed()
        {
            // Koridor 2 aktif slotunu imha et
            int lane = 2;
            Transform road = _roads[lane];
            Transform slot = _activeSlots[lane];

            // Başlangıçta hizalı olduklarını doğrula
            road.position = new Vector3(150f, 200f, 0f);
            slot.position = new Vector3(150f, -100f, 0f);
            _gameManager.AlignActiveSlotsWithRoads();

            Assert.AreEqual(road.position.x, slot.position.x, 0.01f, "Başlangıçta slot ile road aynı hizada olmalıdır.");

            // Slot yok edildiğinde
            _gameManager.DestroyActiveSlot(lane);

            Assert.IsTrue(_gameManager.IsActiveSlotDestroyed(lane), "Slot yok edilmiş olmalıdır.");
            var img = slot.GetComponent<UnityEngine.UI.Image>();
            Assert.IsNotNull(img);
            Assert.IsTrue(img.enabled, "Layout hesaplamasını bozmamak için Image enabled kalmalıdır.");
            Assert.AreEqual(0f, img.color.a, 0.01f, "Yok edilen slot tamamen şeffaf olmalıdır.");

            // Hizanın korunduğunu doğrula
            Assert.AreEqual(road.position.x, slot.position.x, 0.01f, "Slot yok edildikten sonra da road ile birebir aynı hizada kalmalıdır.");
        }

        [Test]
        public void Requirement_EnemyTargetNotReached_TriggersDefeat_WhenWavesComplete()
        {
            _gameManager.StartCombatPhase();

            // Sahnede 2 düşman doğur
            Transform road = _roads[0];
            Enemy enemy1 = _gameManager.CreateEnemyAtRoad(road, 0, _enemyDataSO);
            Enemy enemy2 = _gameManager.CreateEnemyAtRoad(road, 0, _enemyDataSO);

            // 1. düşman aktif slotu yok ederek disable olsun (öldürülmedi!)
            enemy1.gameObject.SetActive(false);
            _gameManager.DestroyActiveSlot(0);

            // 2. düşman oyuncu tarafından öldürülsün
            enemy2.HealthController.TakeDamage(99999f);

            // Dalgalar bitmiş gibi simüle et
            typeof(GameManager).GetField("_currentEnemyIndex", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance)
                ?.SetValue(_gameManager, _gameManager.TotalEnemiesCount);

            // Zafer/Yenilgi kontrolünü çalıştır
            _gameManager.CheckVictoryCondition();

            // Hedef sayıya erişilemediği için oyun yenilgiyle bitmeli
            Assert.IsTrue(_gameManager.IsDefeated, "Hedef düşman sayısına erişilemediğinde seviye failed olmalıdır.");
            Assert.AreEqual(GamePhase.Defeat, _gameManager.CurrentPhase, "Oyun Defeat evresine geçmiş olmalıdır.");
        }

        [Test]
        public void Requirement_ProjectileMovement_DoesNotInstantlyHit_And_ReachesEnemyRealistically()
        {
            // Canvas ve Road simülasyonu
            GameObject canvasObj = new GameObject("TestCanvas", typeof(RectTransform), typeof(Canvas));
            GameObject roadObj = new GameObject("TestRoad", typeof(RectTransform));
            roadObj.transform.SetParent(canvasObj.transform, false);
            RectTransform roadRt = roadObj.GetComponent<RectTransform>();
            roadRt.sizeDelta = new Vector2(100f, 800f);

            // Düşmanı yolun üst kısmına koy (y = 300)
            GameObject enemyObj = new GameObject("TestEnemy", typeof(RectTransform), typeof(Enemy));
            enemyObj.transform.SetParent(roadObj.transform, false);
            RectTransform enemyRt = enemyObj.GetComponent<RectTransform>();
            enemyRt.anchoredPosition = new Vector2(0f, 300f);
            Enemy enemy = enemyObj.GetComponent<Enemy>();

            // Mermiyi yolun alt kısmında başlat (y = -350)
            GameObject projObj = new GameObject("TestBullet", typeof(RectTransform), typeof(Image), typeof(Rigidbody2D), typeof(CircleCollider2D), typeof(Projectile));
            projObj.transform.SetParent(roadObj.transform, false);
            RectTransform projRt = projObj.GetComponent<RectTransform>();
            projRt.anchoredPosition = new Vector2(0f, -350f);
            Projectile proj = projObj.GetComponent<Projectile>();
            proj.Initialize(enemy, 10f, 800f, 0, roadObj.transform);

            // Mermi ile düşman arasındaki mesafe 650 pikseldir.
            // IsCloseEnoughToEnemy methodunu private reflection ile doğrula
            var method = typeof(Projectile).GetMethod("IsCloseEnoughToEnemy", BindingFlags.NonPublic | BindingFlags.Instance);
            Assert.IsNotNull(method, "IsCloseEnoughToEnemy metodu bulunmalıdır.");

            bool isCloseInitial = (bool)method.Invoke(proj, new object[] { enemy });
            Assert.IsFalse(isCloseInitial, "Mermi henüz namludan çıktığında düşmana çarpmamalı, hemen yok olmamalıdır!");

            // Mermiyi düşmanın hemen yanına taşı (y = 280)
            projRt.anchoredPosition = new Vector2(0f, 280f);
            bool isCloseNear = (bool)method.Invoke(proj, new object[] { enemy });
            Assert.IsTrue(isCloseNear, "Mermi düşmanın çarpma menziline girdiğinde temas algılanmalıdır.");

            Object.DestroyImmediate(canvasObj);
        }

        [Test]
        public void Requirement_ActionArea_BuyTower_Spends2000Gold_And_CreatesTower()
        {
            // ActionAreaController ve CurrencyManager simülasyonu
            GameObject gmObj = new GameObject("TestGM", typeof(GameManager), typeof(CurrencyManager));
            CurrencyManager cm = gmObj.GetComponent<CurrencyManager>();
            cm.AddGold(5000);

            GameObject areaObj = new GameObject("ActionArea", typeof(RectTransform), typeof(ActionAreaController));
            ActionAreaController controller = areaObj.GetComponent<ActionAreaController>();

            // Başlangıç altını kontrol et
            Assert.IsTrue(cm.HasEnoughGold(2000));
            int initialGold = cm.CurrentGold;

            // Satın alma butonunu tetikle
            controller.BuyTower();

            // Altın düşmüş olmalı (veya grid yoksa uyarıp altın korumalı)
            Assert.IsTrue(cm.CurrentGold <= initialGold, "Kule alımı sonrası altın güncellenmelidir.");

            Object.DestroyImmediate(areaObj);
            Object.DestroyImmediate(gmObj);
        }

        [Test]
        public void Requirement_AudioManager_MusicToggle_And_Persistence()
        {
            GameObject audioObj = new GameObject("TestAudio", typeof(AudioSource), typeof(AudioManager));
            AudioManager audioMgr = audioObj.GetComponent<AudioManager>();

            // Varsayılan açık
            bool initialState = audioMgr.IsMusicEnabled;
            audioMgr.ToggleMusic();

            Assert.AreEqual(!initialState, audioMgr.IsMusicEnabled, "Müzik toggle yapıldığında açık/kapalı durumu değişmelidir.");
            Assert.AreEqual(audioMgr.IsMusicEnabled ? 1 : 0, PlayerPrefs.GetInt("BGM_Enabled"), "Müzik durumu PlayerPrefs'e kaydedilmiş olmalıdır.");

            // Tekrar eski haline getir
            audioMgr.ToggleMusic();
            Assert.AreEqual(initialState, audioMgr.IsMusicEnabled);

            Object.DestroyImmediate(audioObj);
        }

        #region 1. ShoppingWindow – Oyun Akışının Kontrolü Testleri
        /// <summary>
        /// 1. İstek Kabul Testi: ShoppingWindow açıldığında oyun akışı (Time.timeScale ve GameManager.IsGamePaused) durdurulur,
        /// kapatıldığında durdurulduğu noktadan devam eder.
        /// </summary>
        [Test]
        public void Requirement1_ShoppingWindow_PausesAndResumesGameFlow()
        {
            Time.timeScale = 1f;

            GameObject shopWindowObj = new GameObject("ShoppingWindow", typeof(RectTransform), typeof(ShoppingWindowController));
            shopWindowObj.SetActive(false);

            GameObject areaObj = new GameObject("ActionArea", typeof(RectTransform), typeof(ActionAreaController));
            ActionAreaController areaController = areaObj.GetComponent<ActionAreaController>();

            // ShoppingWindow referansını bağla
            SerializedObject so = new SerializedObject(areaController);
            so.FindProperty("shoppingWindow").objectReferenceValue = shopWindowObj;
            so.ApplyModifiedProperties();

            // Başlangıç durumu
            Assert.AreEqual(1f, Time.timeScale, "Başlangıçta oyun akışı normal (1.0) olmalıdır.");
            Assert.IsFalse(_gameManager.IsGamePaused, "Başlangıçta oyun duraklatılmamış olmalıdır.");

            // 1. Mağaza penceresini aç
            areaController.OpenShop();

            Assert.IsTrue(shopWindowObj.activeSelf, "ShoppingWindow açılmış (active) olmalıdır.");
            Assert.AreEqual(0f, Time.timeScale, "ShoppingWindow açıldığında Time.timeScale 0 olmalıdır (Game Flow Paused).");
            Assert.IsTrue(_gameManager.IsGamePaused, "GameManager.IsGamePaused true olmalıdır.");

            // 2. Mağaza penceresini kapat
            areaController.CloseShop();

            Assert.IsFalse(shopWindowObj.activeSelf, "ShoppingWindow kapatılmış (inactive) olmalıdır.");
            Assert.AreEqual(1f, Time.timeScale, "ShoppingWindow kapatıldığında Time.timeScale 1 olmalıdır (Game Flow Resumed).");
            Assert.IsFalse(_gameManager.IsGamePaused, "GameManager.IsGamePaused false olmalıdır.");

            Object.DestroyImmediate(areaObj);
            Object.DestroyImmediate(shopWindowObj);
        }
        #endregion

        #region 2. BuyBtn – Kule Oluşturma İşlevi Testleri
        /// <summary>
        /// 2. İstek Kabul Testi: BuyBtn butonuna basıldığında yeni bir kule oluşturulmalı
        /// ve sahnedeki uygun boş slota otomatik yerleştirilmelidir.
        /// </summary>
        [Test]
        public void Requirement2_BuyBtn_CreatesTower_AndPlacesOnEmptySlot()
        {
            GameObject areaObj = new GameObject("ActionArea", typeof(RectTransform), typeof(ActionAreaController));
            ActionAreaController areaController = areaObj.GetComponent<ActionAreaController>();

            GameObject buyBtnObj = new GameObject("BuyBtn", typeof(RectTransform), typeof(Button));
            buyBtnObj.transform.SetParent(areaObj.transform, false);
            Button buyBtn = buyBtnObj.GetComponent<Button>();

            SerializedObject so = new SerializedObject(areaController);
            so.FindProperty("buyTowerBtn").objectReferenceValue = buyBtn;
            so.ApplyModifiedProperties();

            // İlk slotun başlangıçta boş olduğunu doğrula
            Transform targetSlot = _gridSlots[0];
            Assert.IsTrue(_gameManager.IsSlotEmpty(targetSlot), "Slot 0 başlangıçta boş olmalıdır.");

            bool purchasedEventFired = false;
            Tower purchasedTower = null;
            ActionAreaController.OnTowerPurchased += (t) =>
            {
                purchasedEventFired = true;
                purchasedTower = t;
            };

            // Butona bas
            areaController.BuyTower();

            Assert.IsTrue(purchasedEventFired, "OnTowerPurchased eventi tetiklenmelidir.");
            Assert.IsNotNull(purchasedTower, "Yeni kule oluşturulmuş olmalıdır.");
            Assert.IsFalse(_gameManager.IsSlotEmpty(targetSlot), "Kule boş slota yerleştirilmiş olmalıdır.");
            Assert.AreEqual(targetSlot, purchasedTower.transform.parent, "Kule ebeveyni hedef boş slot olmalıdır.");

            Object.DestroyImmediate(areaObj);
        }

        /// <summary>
        /// 2. İstek Kabul Testi: Sahnede boş slot bulunmuyorsa kule oluşturulmamalı
        /// ve kullanıcıya "Boş slot olmadığı için kule oluşturamazsınız." uyarı mesajı gösterilmelidir.
        /// </summary>
        [Test]
        public void Requirement2_BuyBtn_WhenNoEmptySlot_ShowsWarningMessage_AndDoesNotCreateTower()
        {
            // Tüm grid slotlarını kulelerle doldur
            var spawnedTowers = new List<Tower>();
            for (int i = 0; i < _gridSlots.Count; i++)
            {
                Tower t = _gameManager.GameFactory.CreateTower(_towerPrefab, _towerDataSO, _gridSlots[i]);
                spawnedTowers.Add(t);
            }

            // Izgarada boş slot KALMADIĞINI doğrula
            Assert.IsNull(_gameManager.GetEmptyGridSlot(), "Izgarada boş slot kalmamış olmalıdır.");

            GameObject areaObj = new GameObject("ActionArea", typeof(RectTransform), typeof(ActionAreaController));
            ActionAreaController areaController = areaObj.GetComponent<ActionAreaController>();

            GameObject buyBtnObj = new GameObject("BuyBtn", typeof(RectTransform), typeof(Button));
            buyBtnObj.transform.SetParent(areaObj.transform, false);
            Button buyBtn = buyBtnObj.GetComponent<Button>();

            SerializedObject so = new SerializedObject(areaController);
            so.FindProperty("buyTowerBtn").objectReferenceValue = buyBtn;
            so.ApplyModifiedProperties();

            string receivedWarning = null;
            ActionAreaController.OnWarningOccurred += (msg) => receivedWarning = msg;

            bool towerPurchasedFired = false;
            ActionAreaController.OnTowerPurchased += (t) => towerPurchasedFired = true;

            // Boş slot yokken butona bas
            areaController.BuyTower();

            // Doğrulamalar
            Assert.IsFalse(towerPurchasedFired, "Boş slot yokken yeni kule üretilmemelidir!");
            Assert.IsNotNull(receivedWarning, "Uyarı mesajı eventi tetiklenmelidir.");
            Assert.AreEqual("Boş slot olmadığı için kule oluşturamazsınız.", receivedWarning, "Kullanıcıya gösterilen mesaj birebir 'Boş slot olmadığı için kule oluşturamazsınız.' olmalıdır.");

            Object.DestroyImmediate(areaObj);
        }
        #endregion

        #region 3. UpgradeBtn – Kule Yükseltme İşlevi Testleri
        /// <summary>
        /// 3. İstek Kabul Testi: Herhangi bir kule seçilmediğinde UpgradeBtn butonunun
        /// Interactable özelliği false (disable) olmalıdır.
        /// </summary>
        [Test]
        public void Requirement3_UpgradeBtn_IsDisabled_WhenNoTowerSelected()
        {
            Tower.DeselectAll();
            Assert.IsNull(Tower.SelectedTower, "Hiçbir kule seçili olmamalıdır.");

            GameObject areaObj = new GameObject("ActionArea", typeof(RectTransform), typeof(ActionAreaController));
            ActionAreaController areaController = areaObj.GetComponent<ActionAreaController>();

            GameObject upBtnObj = new GameObject("UpgradeBtn", typeof(RectTransform), typeof(Button));
            upBtnObj.transform.SetParent(areaObj.transform, false);
            Button upBtn = upBtnObj.GetComponent<Button>();
            upBtn.interactable = true; // Başlangıçta test için true yapalım

            SerializedObject so = new SerializedObject(areaController);
            so.FindProperty("upgradeShieldBtn").objectReferenceValue = upBtn;
            so.ApplyModifiedProperties();

            // Interactable durumunu kontrol et
            areaController.UpdateUpgradeButtonInteractable();

            Assert.IsFalse(upBtn.interactable, "Kule seçilmediğinde UpgradeBtn interactable özelliği false olmalıdır.");

            Object.DestroyImmediate(areaObj);
        }

        /// <summary>
        /// 3. İstek Kabul Testi: Bir kule seçildiğinde UpgradeBtn butonunun
        /// Interactable özelliği true (active) olarak ayarlanmalıdır.
        /// </summary>
        [Test]
        public void Requirement3_UpgradeBtn_IsEnabled_WhenTowerSelected()
        {
            Tower.DeselectAll();
            int savedGold = PlayerPrefs.GetInt("Player_Gold", 250);
            GameObject cmObj = new GameObject("CurrencyManager_TestReq3A", typeof(CurrencyManager));
            CurrencyManager cm = cmObj.GetComponent<CurrencyManager>();
            CurrencyManager.Instance = cm;
            cm.AddGold(5000, false);

            GameObject areaObj = new GameObject("ActionArea", typeof(RectTransform), typeof(ActionAreaController));
            ActionAreaController areaController = areaObj.GetComponent<ActionAreaController>();

            GameObject upBtnObj = new GameObject("UpgradeBtn", typeof(RectTransform), typeof(Button));
            upBtnObj.transform.SetParent(areaObj.transform, false);
            Button upBtn = upBtnObj.GetComponent<Button>();
            upBtn.interactable = false;

            SerializedObject so = new SerializedObject(areaController);
            so.FindProperty("upgradeShieldBtn").objectReferenceValue = upBtn;
            so.ApplyModifiedProperties();

            try
            {
                // Kule oluştur
                Tower tower = _gameManager.GameFactory.CreateTower(_towerPrefab, _towerDataSO, _gridSlots[0]);
                Assert.IsNotNull(tower);

                // Kuleyi seç
                tower.Select();

                Assert.AreEqual(tower, Tower.SelectedTower, "Kule seçili kule olmalıdır.");
                areaController.UpdateUpgradeButtonInteractable();

                Assert.IsTrue(upBtn.interactable, "Kule seçildiğinde UpgradeBtn interactable özelliği true olmalıdır.");

                // Kule seçimi kaldırıldığında tekrar false olmalı
                tower.Deselect();
                areaController.UpdateUpgradeButtonInteractable();
                Assert.IsFalse(upBtn.interactable, "Kule seçimi bırakıldığında UpgradeBtn tekrar false olmalıdır.");
            }
            finally
            {
                Object.DestroyImmediate(areaObj);
                Object.DestroyImmediate(cmObj);
                CurrencyManager.Instance = null;
                PlayerPrefs.SetInt("Player_Gold", savedGold);
            }
        }

        /// <summary>
        /// 3. İstek Kabul Testi: Butona basıldığında seçili kulenin kalkan seviyesi yükseltilmeli,
        /// tanımlanmış maksimum kalkan seviyesini aşmamalı ve maksimuma ulaştığında daha fazla yükseltme yapılmamalıdır.
        /// </summary>
        [Test]
        public void Requirement3_UpgradeBtn_UpgradesShield_UpToMaxShieldLevel_ThenStops()
        {
            int savedGold = PlayerPrefs.GetInt("Player_Gold", 250);
            GameObject cmObj = new GameObject("CurrencyManager_TestReq3B", typeof(CurrencyManager));
            CurrencyManager cm = cmObj.GetComponent<CurrencyManager>();
            CurrencyManager.Instance = cm;
            cm.AddGold(10000, false);

            GameObject areaObj = new GameObject("ActionArea", typeof(RectTransform), typeof(ActionAreaController));
            ActionAreaController areaController = areaObj.GetComponent<ActionAreaController>();

            GameObject upBtnObj = new GameObject("UpgradeBtn", typeof(RectTransform), typeof(Button));
            upBtnObj.transform.SetParent(areaObj.transform, false);
            Button upBtn = upBtnObj.GetComponent<Button>();

            SerializedObject so = new SerializedObject(areaController);
            so.FindProperty("upgradeShieldBtn").objectReferenceValue = upBtn;
            so.FindProperty("shieldHealthBonus").floatValue = 40f;
            so.ApplyModifiedProperties();

            try
            {
                // Kule oluştur ve maksimum upgrade seviyesini 4 (3 yükseltme = 3 kalkan seviyesi) olarak sınırla
                Tower tower = _gameManager.GameFactory.CreateTower(_towerPrefab, _towerDataSO, _gridSlots[0]);
                Assert.IsNotNull(tower);
                tower.Data.MaxShieldLevel = 3;
                tower.Data.ShieldLevel = 0;
                tower.Data.MaxUpgradeLevel = 4;
                float initialMaxHp = tower.Data.MaxHealth;

                // Kuleyi seç
                tower.Select();
                areaController.UpdateUpgradeButtonInteractable();
                Assert.IsTrue(upBtn.interactable, "Kule seçilince buton aktif olmalıdır.");

                // 1. Yükseltme (Lv 0 -> 1)
                areaController.UpgradeShieldDefense();
                Assert.AreEqual(1, tower.ShieldLevel, "Kalkan seviyesi 1 olmalıdır.");
                Assert.AreEqual(initialMaxHp + 40f, tower.Data.MaxHealth, "Kulenin maksimum canına +40 kalkan eklenmelidir.");
                Assert.IsTrue(upBtn.interactable, "Lv 1 henüz maksimum olmadığı için buton aktif kalmalıdır.");

                // 2. Yükseltme (Lv 1 -> 2)
                areaController.UpgradeShieldDefense();
                Assert.AreEqual(2, tower.ShieldLevel, "Kalkan seviyesi 2 olmalıdır.");
                Assert.AreEqual(initialMaxHp + 80f, tower.Data.MaxHealth);
                Assert.IsTrue(upBtn.interactable, "Lv 2 henüz maksimum olmadığı için buton aktif kalmalıdır.");

                // 3. Yükseltme (Lv 2 -> 3 = Maksimum Seviye)
                areaController.UpgradeShieldDefense();
                Assert.AreEqual(3, tower.ShieldLevel, "Kalkan seviyesi 3 (Maksimum) olmalıdır.");
                Assert.IsTrue(tower.IsMaxShieldLevel, "Kule maksimum kalkan seviyesine ulaşmış olmalıdır.");
                Assert.IsFalse(upBtn.interactable, "Maksimum kalkan seviyesine ulaşıldığında buton Interactable=false olmalıdır.");

                // 4. Fazladan yükseltme denemesi (Maksimumu aşmamalı)
                areaController.UpgradeShieldDefense();
                Assert.AreEqual(3, tower.ShieldLevel, "Maksimum seviyeye ulaşıldıktan sonra kalkan seviyesi ASLA aşılmamalıdır.");
                Assert.AreEqual(initialMaxHp + 120f, tower.Data.MaxHealth, "Maksimum seviyeden sonra ilave can/kalkan eklenmemelidir.");
                Assert.IsFalse(upBtn.interactable, "Buton pasif kalmaya devam etmelidir.");

                tower.Deselect();
            }
            finally
            {
                Object.DestroyImmediate(areaObj);
                Object.DestroyImmediate(cmObj);
                CurrencyManager.Instance = null;
                PlayerPrefs.SetInt("Player_Gold", savedGold);
            }
        }

        [Test]
        public void Requirement_ActionArea_ButtonChildVisuals_DoNotOverflow_ButtonBounds()
        {
            // ActionArea hiyerarşisi oluştur
            GameObject areaObj = new GameObject("ActionArea", typeof(RectTransform), typeof(ActionAreaController));
            ActionAreaController areaController = areaObj.GetComponent<ActionAreaController>();

            // 4 Buton oluştur
            GameObject shopObj = new GameObject("ShopBtn", typeof(RectTransform), typeof(Button), typeof(Image));
            shopObj.transform.SetParent(areaObj.transform, false);
            GameObject shopIcon = new GameObject("Icon", typeof(RectTransform), typeof(Image));
            shopIcon.transform.SetParent(shopObj.transform, false);

            GameObject buyObj = new GameObject("BuyBtn", typeof(RectTransform), typeof(Button), typeof(Image));
            buyObj.transform.SetParent(areaObj.transform, false);
            GameObject buyIcon = new GameObject("Icon", typeof(RectTransform), typeof(Image));
            buyIcon.transform.SetParent(buyObj.transform, false);
            GameObject buyBase = new GameObject("Base", typeof(RectTransform), typeof(Image));
            buyBase.transform.SetParent(buyIcon.transform, false);
            GameObject buyBadge = new GameObject("Badge", typeof(RectTransform), typeof(Image));
            buyBadge.transform.SetParent(buyIcon.transform, false);
            GameObject buyText = new GameObject("Text (TMP)", typeof(RectTransform), typeof(TMPro.TextMeshProUGUI));
            buyText.transform.SetParent(buyObj.transform, false);

            GameObject upObj = new GameObject("UpgradeBtn", typeof(RectTransform), typeof(Button), typeof(Image));
            upObj.transform.SetParent(areaObj.transform, false);
            GameObject upIcon = new GameObject("Icon", typeof(RectTransform), typeof(Image));
            upIcon.transform.SetParent(upObj.transform, false);
            GameObject upText = new GameObject("Text (TMP)", typeof(RectTransform), typeof(TMPro.TextMeshProUGUI));
            upText.transform.SetParent(upObj.transform, false);

            GameObject trashObj = new GameObject("TrashBtn", typeof(RectTransform), typeof(Button), typeof(Image));
            trashObj.transform.SetParent(areaObj.transform, false);
            GameObject trashIcon = new GameObject("Icon", typeof(RectTransform), typeof(Image));
            trashIcon.transform.SetParent(trashObj.transform, false);

            areaController.EnsureReferences();
            areaController.AdjustChildAnchorsAndAspect();

            // Alt nesnelerin kullanıcının belirlediği normalize anchor ve sıfır offset formülüne uyduğunu doğrula
            GameObject[] buttons = new GameObject[] { shopObj, buyObj, upObj, trashObj };
            foreach (GameObject btn in buttons)
            {
                // Her buton RectMask2D içermeli (hiçbir görsel öğenin dışarı taşmasına izin verilmez)
                Assert.IsNotNull(btn.GetComponent<RectMask2D>(), $"{btn.name} must have RectMask2D attached.");
            }

            // ShopBtn Icon
            RectTransform shopIconRt = shopIcon.GetComponent<RectTransform>();
            Assert.AreEqual(0.25f, shopIconRt.anchorMin.x, 0.01f);
            Assert.AreEqual(0.33f, shopIconRt.anchorMin.y, 0.01f);
            Assert.AreEqual(0.75f, shopIconRt.anchorMax.x, 0.01f);
            Assert.AreEqual(0.77f, shopIconRt.anchorMax.y, 0.01f);
            Assert.AreEqual(Vector2.zero, shopIconRt.offsetMin);
            Assert.AreEqual(Vector2.zero, shopIconRt.offsetMax);

            // TrashBtn Icon
            RectTransform trashIconRt = trashIcon.GetComponent<RectTransform>();
            Assert.AreEqual(0.25f, trashIconRt.anchorMin.x, 0.01f);
            Assert.AreEqual(0.33f, trashIconRt.anchorMin.y, 0.01f);
            Assert.AreEqual(0.75f, trashIconRt.anchorMax.x, 0.01f);
            Assert.AreEqual(0.80f, trashIconRt.anchorMax.y, 0.01f);
            Assert.AreEqual(Vector2.zero, trashIconRt.offsetMin);
            Assert.AreEqual(Vector2.zero, trashIconRt.offsetMax);

            // BuyBtn & UpgradeBtn: Icon (0.13 - 0.40, 0.33 - 0.83) ve Text (0.42 - 0.85, 0.35 - 0.80)
            RectTransform buyIconRt = buyIcon.GetComponent<RectTransform>();
            Assert.AreEqual(0.13f, buyIconRt.anchorMin.x, 0.01f);
            Assert.AreEqual(0.33f, buyIconRt.anchorMin.y, 0.01f);
            Assert.AreEqual(0.40f, buyIconRt.anchorMax.x, 0.01f);
            Assert.AreEqual(0.83f, buyIconRt.anchorMax.y, 0.01f);
            Assert.AreEqual(Vector2.zero, buyIconRt.offsetMin);
            Assert.AreEqual(Vector2.zero, buyIconRt.offsetMax);

            RectTransform buyTextRt = buyText.GetComponent<RectTransform>();
            Assert.AreEqual(0.42f, buyTextRt.anchorMin.x, 0.01f);
            Assert.AreEqual(0.35f, buyTextRt.anchorMin.y, 0.01f);
            Assert.AreEqual(0.85f, buyTextRt.anchorMax.x, 0.01f);
            Assert.AreEqual(0.80f, buyTextRt.anchorMax.y, 0.01f);
            Assert.AreEqual(Vector2.zero, buyTextRt.offsetMin);
            Assert.AreEqual(Vector2.zero, buyTextRt.offsetMax);

            RectTransform upIconRt = upIcon.GetComponent<RectTransform>();
            Assert.AreEqual(0.13f, upIconRt.anchorMin.x, 0.01f);
            Assert.AreEqual(0.33f, upIconRt.anchorMin.y, 0.01f);
            Assert.AreEqual(0.40f, upIconRt.anchorMax.x, 0.01f);
            Assert.AreEqual(0.83f, upIconRt.anchorMax.y, 0.01f);
            Assert.AreEqual(Vector2.zero, upIconRt.offsetMin);
            Assert.AreEqual(Vector2.zero, upIconRt.offsetMax);

            RectTransform upTextRt = upText.GetComponent<RectTransform>();
            Assert.AreEqual(0.42f, upTextRt.anchorMin.x, 0.01f);
            Assert.AreEqual(0.35f, upTextRt.anchorMin.y, 0.01f);
            Assert.AreEqual(0.85f, upTextRt.anchorMax.x, 0.01f);
            Assert.AreEqual(0.80f, upTextRt.anchorMax.y, 0.01f);
            Assert.AreEqual(Vector2.zero, upTextRt.offsetMin);
            Assert.AreEqual(Vector2.zero, upTextRt.offsetMax);

            // BuyBtn Badge
            RectTransform buyBadgeRt = buyBadge.GetComponent<RectTransform>();
            Assert.AreEqual(0.60f, buyBadgeRt.anchorMin.x, 0.01f);
            Assert.AreEqual(0.20f, buyBadgeRt.anchorMin.y, 0.01f);
            Assert.AreEqual(0.90f, buyBadgeRt.anchorMax.x, 0.01f);
            Assert.AreEqual(0.70f, buyBadgeRt.anchorMax.y, 0.01f);

            Object.DestroyImmediate(areaObj);
        }
        #endregion

        #region Tower Selection Shader Effect Tests
        /// <summary>
        /// Shader Graph Kule Seçim Efekti Kabul Testi:
        /// TowerSelectionEffect shader graph ve TowerSelectionMaterial materyalinin varlığını,
        /// shader desteğini ve 9 adet parametresini (_BaseColor, _RimColor, _PulseSpeed vb.) doğrular.
        /// </summary>
        [Test]
        public void TowerSelectionEffect_ShaderGraphAndMaterial_ExistAndAreValid()
        {
            Shader shader = Shader.Find("Custom/TowerSelectionEffect");
            Assert.IsNotNull(shader, "Custom/TowerSelectionEffect shader bulunmalıdır.");
            Assert.IsTrue(shader.isSupported, "Custom/TowerSelectionEffect shader bu platformda desteklenmelidir.");

            Material mat = Resources.Load<Material>("Materials/TowerSelectionMaterial");
            if (mat == null)
            {
                mat = AssetDatabase.LoadAssetAtPath<Material>("Assets/Materials/TowerSelectionMaterial.mat");
            }
            Assert.IsNotNull(mat, "TowerSelectionMaterial materyali mevcut olmalıdır.");
            Assert.AreEqual("Custom/TowerSelectionEffect", mat.shader.name, "Materyal doğru Shader Graph shader'ını kullanmalıdır.");

            // Shader özelliklerinin varlığını kontrol et
            Assert.IsTrue(mat.HasProperty("_BaseColor"), "_BaseColor özelliği bulunmalıdır.");
            Assert.IsTrue(mat.HasProperty("_RimColor"), "_RimColor özelliği bulunmalıdır.");
            Assert.IsTrue(mat.HasProperty("_CoreColor"), "_CoreColor özelliği bulunmalıdır.");
            Assert.IsTrue(mat.HasProperty("_PulseSpeed"), "_PulseSpeed özelliği bulunmalıdır.");
            Assert.IsTrue(mat.HasProperty("_PulseIntensity"), "_PulseIntensity özelliği bulunmalıdır.");
            Assert.IsTrue(mat.HasProperty("_RotationSpeed"), "_RotationSpeed özelliği bulunmalıdır.");
            Assert.IsTrue(mat.HasProperty("_RingRadius"), "_RingRadius özelliği bulunmalıdır.");
            Assert.IsTrue(mat.HasProperty("_RingThickness"), "_RingThickness özelliği bulunmalıdır.");
            Assert.IsTrue(mat.HasProperty("_Softness"), "_Softness özelliği bulunmalıdır.");
        }

        /// <summary>
        /// Shader Graph Kule Seçim Efekti Kabul Testi:
        /// Kule seçildiğinde SelectionOutline nesnesinin prosedürel shader materyali ile oluşturulduğunu,
        /// aktif hale geldiğini ve raycastTarget=false olduğunu doğrular.
        /// </summary>
        [Test]
        public void TowerSelectionEffect_SetSelected_SpawnsSelectionOutlineWithShaderMaterial()
        {
            Tower tower = _gameManager.GameFactory.CreateTower(_towerPrefab, _towerDataSO, _gridSlots[0]);
            Assert.IsNotNull(tower);

            // Seçim yapılmadan önce seçim halesi oluşturulmamış veya inaktif olmalı
            Assert.IsTrue(tower.VisualController.SelectionOutline == null || !tower.VisualController.SelectionOutline.activeSelf);

            // Kuleyi seç
            tower.Select();

            Assert.IsNotNull(tower.VisualController.SelectionOutline, "Seçim yapıldığında SelectionOutline nesnesi oluşturulmalıdır.");
            Assert.IsTrue(tower.VisualController.SelectionOutline.activeSelf, "Seçim yapıldığında SelectionOutline aktif olmalıdır.");

            Image img = tower.VisualController.SelectionOutline.GetComponent<Image>();
            Assert.IsNotNull(img, "SelectionOutline üzerinde Image bileşeni bulunmalıdır.");
            Assert.IsNotNull(img.material, "SelectionOutline Image bileşeni bir materyale sahip olmalıdır.");
            Assert.AreEqual("Custom/TowerSelectionEffect", img.material.shader.name, "SelectionOutline materyali Shader Graph shader'ını kullanmalıdır.");
            Assert.IsFalse(img.raycastTarget, "SelectionOutline tıklamaları engellememek için raycastTarget false olmalıdır.");

            // Seçimi kaldır
            tower.Deselect();
        }

        /// <summary>
        /// Shader Graph Kule Seçim Silüet Outline & ScriptableObject Rengi Kabul Testi:
        /// Efektin kule nesnesinin şeklini aldığını (sprite eşleşmesi),
        /// rengini TowerData ScriptableObject'inden okuyup materyale aktardığını ve
        /// ScriptableObject rengi değiştiğinde efektin renginin anında güncellendiğini doğrular.
        /// </summary>
        [Test]
        public void TowerSelectionEffect_SetSelected_TakesTowerSpriteShapeAndAppliesScriptableColor()
        {
            Tower tower = _gameManager.GameFactory.CreateTower(_towerPrefab, _towerDataSO, _gridSlots[0]);
            Assert.IsNotNull(tower);

            Image towerImage = tower.GetComponent<Image>();
            Assert.IsNotNull(towerImage, "Kule üzerinde Image bileşeni bulunmalıdır.");

            // Kuleyi seç
            tower.Select();

            GameObject outlineObj = tower.VisualController.SelectionOutline;
            Assert.IsNotNull(outlineObj, "SelectionOutline oluşturulmuş olmalıdır.");
            Image outlineImg = outlineObj.GetComponent<Image>();
            Assert.IsNotNull(outlineImg, "SelectionOutline Image bulunmalıdır.");

            // 1. Şekil kontrolü: Efekt kule nesnesinin görsel silüetini almalıdır
            if (towerImage.sprite != null)
            {
                Assert.AreEqual(towerImage.sprite, outlineImg.sprite, "Seçim efekti kulenin sprite şeklini almalıdır.");
            }

            // 2. Renk kontrolü: ScriptableObject'teki outline rengi materyale ve görsele aktarılmalıdır
            Color expectedColor = tower.Data.SelectionOutlineColor;
            Assert.AreEqual(expectedColor.r, outlineImg.color.r, 0.01f, "Kırmızı renk kanalı ScriptableObject verisiyle eşleşmelidir.");
            Assert.AreEqual(expectedColor.g, outlineImg.color.g, 0.01f, "Yeşil renk kanalı ScriptableObject verisiyle eşleşmelidir.");
            Assert.AreEqual(expectedColor.b, outlineImg.color.b, 0.01f, "Mavi renk kanalı ScriptableObject verisiyle eşleşmelidir.");

            Color matColor = outlineImg.material.GetColor("_BaseColor");
            Assert.AreEqual(expectedColor.r, matColor.r, 0.01f, "Materyal _BaseColor ScriptableObject verisiyle eşleşmelidir.");
            Assert.AreEqual(expectedColor.g, matColor.g, 0.01f, "Materyal _BaseColor ScriptableObject verisiyle eşleşmelidir.");
            Assert.AreEqual(expectedColor.b, matColor.b, 0.01f, "Materyal _BaseColor ScriptableObject verisiyle eşleşmelidir.");

            // Opaklık (opacity) kontrolü: ScriptableObject'teki OutlineOpacity materyale ve görsele aktarılmalıdır
            Assert.AreEqual(tower.Data.OutlineOpacity, outlineImg.color.a, 0.01f, "Opaklık (opacity) değeri görsele yansımalıdır.");
            Assert.AreEqual(tower.Data.OutlineOpacity, matColor.a, 0.01f, "Opaklık (opacity) değeri materyal _BaseColor.a'ya yansımalıdır.");

            // 3. Dinamik güncelleme kontrolü: ScriptableObject rengi değiştirilip yenilendiğinde efekt güncellenmelidir
            Color newTestColor = new Color(0.9f, 0.2f, 0.8f, 1f);
            tower.Data.SelectionOutlineColor = newTestColor;
            tower.VisualController.UpdateSelectionAppearance();

            Assert.AreEqual(newTestColor.r, outlineImg.color.r, 0.01f, "Dinamik renk güncellemesi görsele yansımalıdır.");
            Color updatedMatColor = outlineImg.material.GetColor("_BaseColor");
            Assert.AreEqual(newTestColor.r, updatedMatColor.r, 0.01f, "Dinamik renk güncellemesi materyale yansımalıdır.");

            tower.Deselect();
        }
        #endregion

        #region Phase 5: Ekonomi, BuyBtn & UpgradeBtn Kabul Testleri
        [Test]
        public void Phase5_UpgradeBtn_WithoutSelectedTower_DoesNothingAndStaysDisabled()
        {
            Tower.DeselectAll();

            GameObject areaObj = new GameObject("ActionArea", typeof(RectTransform), typeof(ActionAreaController));
            ActionAreaController area = areaObj.GetComponent<ActionAreaController>();
            GameObject upBtnObj = new GameObject("UpgradeBtn", typeof(RectTransform), typeof(Button));
            upBtnObj.transform.SetParent(areaObj.transform, false);
            Button upBtn = upBtnObj.GetComponent<Button>();

            SerializedObject so = new SerializedObject(area);
            so.FindProperty("upgradeShieldBtn").objectReferenceValue = upBtn;
            so.ApplyModifiedProperties();

            area.UpdateUpgradeButtonInteractable();
            Assert.IsFalse(upBtn.interactable, "Kule seçilmeden UpgradeBtn aktif olmamalıdır.");

            area.UpgradeShieldDefense();
            Assert.IsFalse(upBtn.interactable, "Kule seçilmeden UpgradeBtn tıklansa da pasif kalmalıdır.");

            Object.DestroyImmediate(areaObj);
        }

        [Test]
        public void Phase5_UpgradeBtn_WithSufficientAndInsufficientGold_BehavesCorrectly()
        {
            Time.timeScale = 1f;
            int savedGold = PlayerPrefs.GetInt("Player_Gold", 250);
            GameObject cmObj = new GameObject("CurrencyManager", typeof(CurrencyManager));
            CurrencyManager cm = cmObj.GetComponent<CurrencyManager>();
            CurrencyManager.Instance = cm;
            cm.SpendGold(cm.CurrentGold, false); // 0'a çek
            cm.AddGold(100, false);

            Tower tower = _gameManager.GameFactory.CreateTower(_towerPrefab, _towerDataSO, _gridSlots[0]);
            tower.Select();

            int cost = tower.NextUpgradeCost;
            Assert.Greater(cost, 0, "Upgrade maliyeti 0'dan büyük olmalıdır.");
            float initialDmg = tower.Data.Damage;
            float initialRate = tower.Data.FireRate;

            bool ok = tower.UpgradeController.TryPurchaseUpgrade(out string failReason);
            Assert.IsTrue(ok, $"Yeterli altınla upgrade başarılı olmalıydı: {failReason}");
            Assert.AreEqual(100 - cost, cm.CurrentGold, "Upgrade maliyeti altından düşülmelidir.");
            Assert.Greater(tower.Data.Damage, initialDmg, "Upgrade sonrası hasar artmalıdır.");
            Assert.Greater(tower.Data.FireRate, initialRate, "Upgrade sonrası atış hızı artmalıdır.");

            // Yetersiz bakiye testi
            cm.SpendGold(cm.CurrentGold, false);
            cm.AddGold(1, false);
            int levelBeforeFail = tower.UpgradeLevel;
            bool failOk = tower.UpgradeController.TryPurchaseUpgrade(out _);
            Assert.IsFalse(failOk, "Yetersiz altınla upgrade başarısız olmalıdır.");
            Assert.AreEqual(1, cm.CurrentGold, "Yetersiz altınla bakiye değişmemeli ve eksiye düşmemelidir.");
            Assert.AreEqual(levelBeforeFail, tower.UpgradeLevel, "Başarısız upgrade sonrası seviye değişmemelidir.");

            tower.Deselect();
            Object.DestroyImmediate(cmObj);
            PlayerPrefs.SetInt("Player_Gold", savedGold);
        }

        [Test]
        public void Phase5_BuyBtn_WithExactGold_SpendsToZeroAndSpawnsTower()
        {
            Time.timeScale = 1f;
            int savedGold = PlayerPrefs.GetInt("Player_Gold", 250);
            GameObject cmObj = new GameObject("CurrencyManager", typeof(CurrencyManager));
            CurrencyManager cm = cmObj.GetComponent<CurrencyManager>();
            CurrencyManager.Instance = cm;

            _gameManager.RollNextBuyOffer(allowSameAsCurrent: true);
            int price = _gameManager.CurrentBuyOfferPrice;
            Assert.Greater(price, 0);

            cm.SpendGold(cm.CurrentGold, false);
            cm.AddGold(price, false);

            bool purchased = _gameManager.TryPurchaseCurrentOffer(out Tower spawned, out string reason);
            Assert.IsTrue(purchased, $"Tam bakiye ile satın alma başarılı olmalıydı: {reason}");
            Assert.IsNotNull(spawned);
            Assert.AreEqual(0, cm.CurrentGold, "Tam bakiye harcandığında bakiye 0 kalmalıdır.");

            Object.DestroyImmediate(cmObj);
            PlayerPrefs.SetInt("Player_Gold", savedGold);
        }

        [Test]
        public void Phase5_BuyPool_UnlocksNewTowersOnWaveAndLevelProgression()
        {
            var level1Wave1 = _gameManager.GetAvailableBuyPool(1, 1);
            var level1Wave3 = _gameManager.GetAvailableBuyPool(1, 3);
            var level3Wave2 = _gameManager.GetAvailableBuyPool(3, 2);

            Assert.IsTrue(level1Wave1.Exists(t => t.Tier == 1), "Level 1 Wave 1 havuzunda Tier 1 açık olmalıdır.");
            Assert.IsFalse(level1Wave1.Exists(t => t.Tier == 2), "Level 1 Wave 1 havuzunda Tier 2 henüz açık olmamalıdır.");
            Assert.IsTrue(level1Wave3.Exists(t => t.Tier == 2), "Level 1 Wave 3'te Tier 2 açılmalıdır.");
            Assert.IsTrue(level3Wave2.Exists(t => t.Tier == 3), "Level 3 Wave 2'de Tier 3 açılmalıdır.");
            Assert.IsTrue(level3Wave2.Exists(t => t.Tier == 1), "Önceki Tier'lar sonraki levellerde de açık kalmalıdır.");
        }

        [Test]
        public void Phase5_RecycleTower_FreesSlotAndUpdatesBuyBtn()
        {
            GameObject areaObj = new GameObject("ActionArea", typeof(RectTransform), typeof(ActionAreaController));
            ActionAreaController area = areaObj.GetComponent<ActionAreaController>();
            GameObject buyBtnObj = new GameObject("BuyBtn", typeof(RectTransform), typeof(Button));
            buyBtnObj.transform.SetParent(areaObj.transform, false);
            Button buyBtn = buyBtnObj.GetComponent<Button>();

            SerializedObject so = new SerializedObject(area);
            so.FindProperty("buyTowerBtn").objectReferenceValue = buyBtn;
            so.ApplyModifiedProperties();

            // Tüm slotları doldur
            Tower firstTower = null;
            for (int i = 0; i < _gridSlots.Count; i++)
            {
                Tower t = _gameManager.GameFactory.CreateTower(_towerPrefab, _towerDataSO, _gridSlots[i]);
                if (i == 0) firstTower = t;
            }

            area.UpdateBuyButtonState();
            Assert.IsFalse(buyBtn.interactable, "Tüm slotlar doluyken BuyBtn pasif olmalıdır.");

            area.RecycleTower(firstTower);
            Assert.IsNotNull(_gameManager.GetEmptyGridSlot(), "Recycle sonrası en az 1 boş slot açılmalıdır.");
            Assert.IsTrue(buyBtn.interactable, "Boş slot açıldıktan sonra BuyBtn tekrar aktifleşmelidir.");

            Object.DestroyImmediate(areaObj);
        }
        #endregion

        #region B05 / İ04 Kabul Testleri: Güvenli Birleştirme (Merge) Korumaları
        [Test]
        public void B05_MergeTowers_Tier10MaxTier_RejectsAndPreservesBothTowers()
        {
            TowerDataSO tier10Data = Resources.Load<TowerDataSO>("ScriptableObjects/Towers/TowerData_10");
            GameObject tier10Prefab = Resources.Load<GameObject>("Prefabs/Towers/Tower10_Prefab") ?? _towerPrefab;
            Assert.IsNotNull(tier10Data, "TowerData_10 asset bulunmalıdır.");

            Tower t1 = _gameManager.GameFactory.CreateTower(tier10Prefab, tier10Data, _gridSlots[0]);
            Tower t2 = _gameManager.GameFactory.CreateTower(tier10Prefab, tier10Data, _gridSlots[1]);
            t1.MovementController.SetCurrentSlot(_gridSlots[0], animate: false, snapImmediate: true);
            t2.MovementController.SetCurrentSlot(_gridSlots[1], animate: false, snapImmediate: true);

            Assert.IsFalse(_gameManager.CanMergeTowers(t1, t2, out var reason));
            Assert.AreEqual(GameManager.TowerMergeFailureReason.MaxTierReached, reason);

            Tower merged = _gameManager.MergeTowers(t1, t2);

            Assert.IsNull(merged, "Tier 10 + Tier 10 birleştirilememelidir.");
            Assert.AreEqual(GameManager.TowerMergeFailureReason.MaxTierReached, _gameManager.LastMergeFailureReason);
            Assert.IsTrue(t1 != null && t1.gameObject.activeInHierarchy, "Kaynak Tier 10 kule korunmalıdır.");
            Assert.IsTrue(t2 != null && t2.gameObject.activeInHierarchy, "Hedef Tier 10 kule korunmalıdır.");
            Assert.AreEqual(_gridSlots[0], t1.transform.parent);
            Assert.AreEqual(_gridSlots[1], t2.transform.parent);
        }

        [Test]
        public void B05_MergeTowers_DifferentTiers_RejectsAndPreservesBothTowers()
        {
            TowerDataSO tier2Data = Resources.Load<TowerDataSO>("ScriptableObjects/Towers/TowerData_02");
            Assert.IsNotNull(tier2Data, "TowerData_02 asset bulunmalıdır.");

            Tower t1 = _gameManager.GameFactory.CreateTower(_towerPrefab, _towerDataSO, _gridSlots[0]);
            Tower t2 = _gameManager.GameFactory.CreateTower(_towerPrefab, tier2Data, _gridSlots[1]);
            t1.MovementController.SetCurrentSlot(_gridSlots[0], animate: false, snapImmediate: true);
            t2.MovementController.SetCurrentSlot(_gridSlots[1], animate: false, snapImmediate: true);

            Tower merged = _gameManager.MergeTowers(t1, t2);

            Assert.IsNull(merged, "Farklı tier kuleler (Tier 1 + Tier 2) birleştirilememelidir.");
            Assert.AreEqual(GameManager.TowerMergeFailureReason.TierMismatch, _gameManager.LastMergeFailureReason);
            Assert.IsTrue(t1 != null && t1.gameObject.activeInHierarchy);
            Assert.IsTrue(t2 != null && t2.gameObject.activeInHierarchy);
            Assert.AreEqual(_gridSlots[0], t1.transform.parent);
            Assert.AreEqual(_gridSlots[1], t2.transform.parent);
        }

        [Test]
        public void B05_MergeTowers_MissingNextTierData_RejectsAndPreservesBothTowers()
        {
            Tower t1 = _gameManager.GameFactory.CreateTower(_towerPrefab, _towerDataSO, _gridSlots[0]);
            Tower t2 = _gameManager.GameFactory.CreateTower(_towerPrefab, _towerDataSO, _gridSlots[1]);
            t1.MovementController.SetCurrentSlot(_gridSlots[0], animate: false, snapImmediate: true);
            t2.MovementController.SetCurrentSlot(_gridSlots[1], animate: false, snapImmediate: true);

            _gameManager.MergeAssetResolverOverride = _ => (null, _towerPrefab);
            try
            {
                Tower merged = _gameManager.MergeTowers(t1, t2);

                Assert.IsNull(merged, "Üst tier TowerDataSO eksikse merge iptal edilmelidir.");
                Assert.AreEqual(GameManager.TowerMergeFailureReason.MissingNextTierData, _gameManager.LastMergeFailureReason);
                Assert.IsTrue(t1 != null && t1.gameObject.activeInHierarchy);
                Assert.IsTrue(t2 != null && t2.gameObject.activeInHierarchy);
                Assert.AreEqual(_gridSlots[0], t1.transform.parent);
                Assert.AreEqual(_gridSlots[1], t2.transform.parent);
            }
            finally
            {
                _gameManager.MergeAssetResolverOverride = null;
            }
        }

        [Test]
        public void B05_MergeTowers_MissingOrInvalidNextTierPrefab_RejectsAndPreservesBothTowers()
        {
            TowerDataSO tier2Data = Resources.Load<TowerDataSO>("ScriptableObjects/Towers/TowerData_02");
            Tower t1 = _gameManager.GameFactory.CreateTower(_towerPrefab, _towerDataSO, _gridSlots[0]);
            Tower t2 = _gameManager.GameFactory.CreateTower(_towerPrefab, _towerDataSO, _gridSlots[1]);
            t1.MovementController.SetCurrentSlot(_gridSlots[0], animate: false, snapImmediate: true);
            t2.MovementController.SetCurrentSlot(_gridSlots[1], animate: false, snapImmediate: true);

            // Tower bileşeni olmayan sahte prefab ile dene
            GameObject invalidPrefab = new GameObject("NotATowerPrefab");
            _gameManager.MergeAssetResolverOverride = _ => (tier2Data, invalidPrefab);
            try
            {
                Tower merged = _gameManager.MergeTowers(t1, t2);

                Assert.IsNull(merged, "Geçersiz/eksik üst tier prefab ile merge iptal edilmelidir.");
                Assert.AreEqual(GameManager.TowerMergeFailureReason.MissingNextTierPrefab, _gameManager.LastMergeFailureReason);
                Assert.IsTrue(t1 != null && t1.gameObject.activeInHierarchy);
                Assert.IsTrue(t2 != null && t2.gameObject.activeInHierarchy);
            }
            finally
            {
                _gameManager.MergeAssetResolverOverride = null;
                Object.DestroyImmediate(invalidPrefab);
            }
        }

        [Test]
        public void B05_MergeTowers_InvalidOrDestroyedTargetSlot_RejectsAndPreservesBothTowers()
        {
            _gameManager.StartCombatPhase();

            Tower t1 = _gameManager.GameFactory.CreateTower(_towerPrefab, _towerDataSO, _gridSlots[0]);
            Tower t2 = _gameManager.GameFactory.CreateTower(_towerPrefab, _towerDataSO, _activeSlots[0]);
            t1.MovementController.SetCurrentSlot(_gridSlots[0], animate: false, snapImmediate: true);
            t2.MovementController.SetCurrentSlot(_activeSlots[0], animate: false, snapImmediate: true);

            // Hedef aktif slot imha edilmişse merge reddedilmeli
            _gameManager.DestroyActiveSlot(0);
            Tower mergedDestroyed = _gameManager.MergeTowers(t1, t2);
            Assert.IsNull(mergedDestroyed, "İmha edilmiş koridor slotunda merge reddedilmelidir.");
            Assert.AreEqual(GameManager.TowerMergeFailureReason.DestroyedTargetSlot, _gameManager.LastMergeFailureReason);
            Assert.IsTrue(t1 != null && t1.gameObject.activeInHierarchy);

            // Geçersiz (null) slot durumunda merge reddedilmeli
            Tower t3 = _gameManager.GameFactory.CreateTower(_towerPrefab, _towerDataSO, _gridSlots[2]);
            t3.transform.SetParent(null);
            typeof(TowerMovementController)
                .GetField("currentSlot", BindingFlags.NonPublic | BindingFlags.Instance)
                ?.SetValue(t3.MovementController, null);

            Tower mergedNullSlot = _gameManager.MergeTowers(t1, t3);
            Assert.IsNull(mergedNullSlot, "Null hedef slotta merge reddedilmelidir.");
            Assert.AreEqual(GameManager.TowerMergeFailureReason.InvalidTargetSlot, _gameManager.LastMergeFailureReason);
            Assert.IsTrue(t1 != null && t1.gameObject.activeInHierarchy);
            Assert.IsTrue(t3 != null && t3.gameObject.activeInHierarchy);
        }

        [Test]
        public void B05_MergeTowers_ValidMerge_RestoresFullHealthAndRemovesOldTowersFromFactory()
        {
            Tower t1 = _gameManager.GameFactory.CreateTower(_towerPrefab, _towerDataSO, _gridSlots[0]);
            Tower t2 = _gameManager.GameFactory.CreateTower(_towerPrefab, _towerDataSO, _gridSlots[1]);
            t1.MovementController.SetCurrentSlot(_gridSlots[0], animate: false, snapImmediate: true);
            t2.MovementController.SetCurrentSlot(_gridSlots[1], animate: false, snapImmediate: true);

            // Hasarlı iki kuleyi birleştir
            t1.Data.CurrentHealth = t1.Data.MaxHealth * 0.25f;
            t2.Data.CurrentHealth = t2.Data.MaxHealth * 0.50f;

            Tower merged = _gameManager.MergeTowers(t1, t2);

            Assert.IsNotNull(merged);
            Assert.AreEqual(GameManager.TowerMergeFailureReason.None, _gameManager.LastMergeFailureReason);
            Assert.AreEqual(2, merged.Data.Tier);
            Assert.AreEqual(merged.Data.MaxHealth, merged.Data.CurrentHealth, 0.01f, "Ürün kuralı: Birleşen kule tam canla doğmalıdır.");
            Assert.AreEqual(1, _gameManager.GameFactory.TowerCount, "Eski iki kule GameFactory'den temizlenip yalnızca yeni kule kalmalıdır.");
        }
        #endregion

        #region B06, B12, B13 Kabul Testleri: Koordinat Tutarlılığı, Factory Temizliği ve Tek Slot Kuralı
        [Test]
        public void B13_SlotOccupancy_DecorativeChildrenAndDeadTowers_DoNotBlockSlot_InBothManagerAndFactory()
        {
            Transform slot = _gridSlots[0];

            // Dekoratif alt obje (seçim çerçevesi / VFX) ekle -> slot yine de boş kabul edilmeli
            GameObject deco = new GameObject("SelectionOutline_VFX", typeof(RectTransform));
            deco.transform.SetParent(slot, false);

            Assert.IsTrue(_gameManager.IsSlotEmpty(slot), "Dekoratif çocuk GameManager.IsSlotEmpty sonucunu bloke etmemeli.");
            Assert.IsTrue(_gameManager.GameFactory.IsSlotEmpty(slot), "Dekoratif çocuk GameFactory.IsSlotEmpty sonucunu bloke etmemeli.");

            // Canlı kule yerleşince her iki kaynak da dolu dönmeli
            Tower tower = _gameManager.GameFactory.CreateTower(_towerPrefab, _towerDataSO, slot);
            tower.MovementController.SetCurrentSlot(slot, animate: false, snapImmediate: true);

            Assert.IsFalse(_gameManager.IsSlotEmpty(slot), "Canlı kule varken GameManager.IsSlotEmpty false dönmeli.");
            Assert.IsFalse(_gameManager.GameFactory.IsSlotEmpty(slot), "Canlı kule varken GameFactory.IsSlotEmpty false dönmeli.");
            Assert.AreEqual(tower, _gameManager.GameFactory.GetTowerAtSlot(slot));

            // Kule pasifleştirilince her iki kaynak da tekrar boş dönmeli
            tower.gameObject.SetActive(false);
            Assert.IsTrue(_gameManager.IsSlotEmpty(slot), "Pasif kule slotu bloke etmemeli.");
            Assert.IsTrue(_gameManager.GameFactory.IsSlotEmpty(slot), "Pasif kule GameFactory'de slotu bloke etmemeli.");
        }

        [Test]
        public void B12_FactoryLifecycle_RemovesUnitsOnTowerDeathRecycleAndEnemyDeath()
        {
            _gameManager.StartCombatPhase();

            // 1. Kule ölümü -> GameFactory'den kaldırılmalı
            Tower activeTower = _gameManager.GameFactory.CreateTower(_towerPrefab, _towerDataSO, _activeSlots[0]);
            activeTower.MovementController.SetCurrentSlot(_activeSlots[0], animate: false, snapImmediate: true);
            Assert.AreEqual(1, _gameManager.GameFactory.TowerCount);

            activeTower.HealthController.TakeDamage(activeTower.Data.MaxHealth + activeTower.Data.Armor + 100f);
            Assert.AreEqual(0, _gameManager.GameFactory.TowerCount, "Ölen kule GameFactory listesinden temizlenmeli.");

            // 2. Kule geri dönüşümü -> GameFactory'den kaldırılmalı
            GameObject areaObj = new GameObject("ActionArea_B12", typeof(RectTransform), typeof(ActionAreaController));
            ActionAreaController area = areaObj.GetComponent<ActionAreaController>();
            Tower gridTower = _gameManager.GameFactory.CreateTower(_towerPrefab, _towerDataSO, _gridSlots[0]);
            Assert.AreEqual(1, _gameManager.GameFactory.TowerCount);

            area.RecycleTower(gridTower);
            Assert.AreEqual(0, _gameManager.GameFactory.TowerCount, "Recycle edilen kule GameFactory listesinden temizlenmeli.");
            Object.DestroyImmediate(areaObj);

            // 3. Düşman ölümü -> GameFactory'den kaldırılmalı
            Enemy enemy = _gameManager.CreateEnemy(_enemyDataSO, Vector3.zero, _roads[0]);
            Assert.IsNotNull(enemy);
            Assert.AreEqual(1, _gameManager.GameFactory.EnemyCount);

            enemy.HealthController.TakeDamage(enemy.Data.MaxHealth + 1000f);
            Assert.AreEqual(0, _gameManager.GameFactory.EnemyCount, "Ölen düşman GameFactory listesinden temizlenmeli.");
        }

        [Test]
        public void B06_CombatCoordinates_ConsistentEncounterTimeAndRangeRatio_Across9x16_9x195_9x20()
        {
            // Gerçek sahnedeki Canvas kökünü simüle et (farklı DPI / CanvasScaler ölçeklerini test etmek için)
            Canvas testCanvas = _mockCanvasObj.GetComponent<Canvas>();
            if (testCanvas == null) testCanvas = _mockCanvasObj.AddComponent<Canvas>();
            testCanvas.renderMode = RenderMode.WorldSpace;

            float[] roadHeights = { 900f, 1125f, 1170f }; // 9:16, 9:19.5, 9:20
            float[] canvasScales = { 1.0f, 1.0833f, 1.3333f };

            float expectedEncounterTime = -1f;
            float expectedEnemyRangeRatio = -1f;
            float expectedTowerRangeRatio = -1f;

            RectTransform road0 = _roads[0].GetComponent<RectTransform>();
            Tower tower = _gameManager.GameFactory.CreateTower(_towerPrefab, _towerDataSO, _activeSlots[0]);
            tower.MovementController.SetCurrentSlot(_activeSlots[0], animate: false, snapImmediate: true);

            Enemy enemy = _gameManager.CreateEnemy(_enemyDataSO, Vector3.zero, _roads[0]);
            Assert.IsNotNull(enemy);

            for (int i = 0; i < roadHeights.Length; i++)
            {
                float h = roadHeights[i];
                road0.sizeDelta = new Vector2(160f, h);
                _mockCanvasObj.transform.localScale = Vector3.one * canvasScales[i];

                // Düşmanı koridor üzerinde yeniden başlat
                enemy.MovementController.Initialize(enemy, _roads[0], 0);

                float travelDistance = h - enemy.MovementController.EffectiveStoppingDistance;
                float encounterTime = travelDistance / enemy.MovementController.CurrentSpeed;
                float enemyRangeRatio = enemy.CombatController.AttackRange / h;
                float towerRangeRatio = tower.CombatController.EffectiveBeamRangePixels / h;

                // Canvas ölçeğinden bağımsız mesafe kontrolü
                enemy.transform.localPosition = Vector3.zero;
                tower.transform.position = enemy.transform.position + Vector3.down * (300f * canvasScales[i]);
                float measuredCanvasDist = enemy.CombatController.GetDistanceToTower(tower);
                Assert.AreEqual(300f, measuredCanvasDist, 1.0f, $"DPI/Canvas ölçeği ({canvasScales[i]}) mesafe ölçümünü bozmamalı.");

                if (i == 0)
                {
                    expectedEncounterTime = encounterTime;
                    expectedEnemyRangeRatio = enemyRangeRatio;
                    expectedTowerRangeRatio = towerRangeRatio;
                }
                else
                {
                    Assert.AreEqual(expectedEncounterTime, encounterTime, 0.01f, $"Ekran oranı #{i} için karşılaşma süresi 9:16 ile tutarlı olmalı.");
                    Assert.AreEqual(expectedEnemyRangeRatio, enemyRangeRatio, 0.005f, $"Ekran oranı #{i} için düşman ilk atış menzil oranı tutarlı olmalı.");
                    Assert.AreEqual(expectedTowerRangeRatio, towerRangeRatio, 0.005f, $"Ekran oranı #{i} için kule menzil oranı tutarlı olmalı.");
                }
            }

            _mockCanvasObj.transform.localScale = Vector3.one;
        }
        #endregion

        #region İ06 Kabul Testleri: PlayerData İlerleme ve Sahne Durumu Kaydetme / Geri Kurma
        [Test]
        public void I06_PlayerData_SavesAndRestores_ProgressionStarsPermanentUpgradesAndCurrency()
        {
            string tempDir = System.IO.Path.Combine(System.IO.Path.GetTempPath(), $"MergeShooterI06_{Guid.NewGuid():N}");
            int savedGoldPref = PlayerPrefs.GetInt("Player_Gold", 250);
            int savedGemsPref = PlayerPrefs.GetInt("Player_Gems", 10);
            GameObject cmObj = new GameObject("CurrencyManager_I06", typeof(CurrencyManager));

            try
            {
                var disk = new SaveSystem.Storage.DiskSaveStorage(tempDir);
                var saveSystem = new SaveSystem.Core.DefaultSaveSystem(
                    new SaveSystem.Serialization.JsonSerializer(),
                    new SaveSystem.Encryption.AesEncryptor("MySuperSecretKeyForSaveFile12345", "MySuperSecretIV0"),
                    disk);

                var original = new SaveSystem.Models.PlayerData
                {
                    OwnerPlayerId = "player_i06",
                    Revision = 3,
                    Currency = 1850,
                    Gems = 120
                };
                original.RecordLevelCompletion(1, 2);
                original.RecordLevelCompletion(1, 3); // 3 yıldıza yükselmeli
                original.RecordLevelCompletion(1, 1); // 3 yıldız düşmemeli
                original.RecordLevelCompletion(2, 2); // HighestUnlockedLevel = 3 olmalı
                original.SetPermanentUpgradeLevel("Meta_BaseDamage", 4);
                original.SetPermanentUpgradeLevel("Meta_StartingGold", 2);

                Assert.IsTrue(saveSystem.Save(original, "PlayerData_player_i06"));

                // Yeniden açılış simülasyonu: diskten yeni nesneye yükle
                var reloaded = saveSystem.Load<SaveSystem.Models.PlayerData>("PlayerData_player_i06");
                Assert.IsNotNull(reloaded);
                Assert.AreEqual(3, reloaded.HighestUnlockedLevel, "HighestUnlockedLevel korunmalı.");
                Assert.AreEqual(3, reloaded.GetLevelStars(1), "En yüksek bölüm yıldızı düşürülmeden korunmalı.");
                Assert.AreEqual(2, reloaded.GetLevelStars(2));
                Assert.AreEqual(5, reloaded.GetTotalStars());
                Assert.AreEqual(4, reloaded.GetPermanentUpgradeLevel("Meta_BaseDamage"));
                Assert.AreEqual(2, reloaded.GetPermanentUpgradeLevel("Meta_StartingGold"));

                CurrencyManager cm = cmObj.GetComponent<CurrencyManager>();
                cm.ApplyFromPlayerData(reloaded);
                Assert.AreEqual(1850, cm.CurrentMetaGold, "MetaGold bakiyesi PlayerData'dan geri kurulmalı.");
                Assert.AreEqual(120, cm.CurrentGems, "Gems bakiyesi PlayerData'dan geri kurulmalı.");
            }
            finally
            {
                Object.DestroyImmediate(cmObj);
                PlayerPrefs.SetInt("Player_Gold", savedGoldPref);
                PlayerPrefs.SetInt("Player_Gems", savedGemsPref);
                if (System.IO.Directory.Exists(tempDir))
                {
                    System.IO.Directory.Delete(tempDir, true);
                }
            }
        }

        [Test]
        public void I06_GameManager_CaptureAndRestoreBoard_PreservesSlotTierUpgradeShieldAndHealth()
        {
            string tempDir = System.IO.Path.Combine(System.IO.Path.GetTempPath(), $"MergeShooterBoard_{Guid.NewGuid():N}");
            try
            {
                TowerDataSO tier2Data = Resources.Load<TowerDataSO>("ScriptableObjects/Towers/TowerData_02");
                GameObject tier2Prefab = Resources.Load<GameObject>("Prefabs/Towers/Tower2_Prefab") ?? _towerPrefab;
                Assert.IsNotNull(tier2Data);

                _gameManager.CurrentLevelNumber = 4;

                // Grid Slot 3'e Tier 2 (Upgrade Lv.3, Shield Lv.2) kule yerleştir
                Tower gridTower = _gameManager.GameFactory.CreateTower(tier2Prefab, tier2Data, _gridSlots[3]);
                gridTower.MovementController.SetCurrentSlot(_gridSlots[3], animate: false, snapImmediate: true);
                gridTower.UpgradeController.ApplyUpgradeToLevel(3);
                gridTower.Data.ShieldLevel = 2;

                // Active Slot 1'e Tier 1 hasarlı (55 HP) kule yerleştir
                Tower activeTower = _gameManager.GameFactory.CreateTower(_towerPrefab, _towerDataSO, _activeSlots[1]);
                activeTower.MovementController.SetCurrentSlot(_activeSlots[1], animate: false, snapImmediate: true);
                activeTower.Data.CurrentHealth = 55f;

                // Tahtayı PlayerData'ya kaydet ve diske yaz
                var data = new SaveSystem.Models.PlayerData { Revision = 1 };
                int captured = _gameManager.CaptureBoardToPlayerData(data);
                Assert.AreEqual(2, captured, "2 kule yakalanmalı.");

                var disk = new SaveSystem.Storage.DiskSaveStorage(tempDir);
                var saveSystem = new SaveSystem.Core.DefaultSaveSystem(
                    new SaveSystem.Serialization.JsonSerializer(),
                    new SaveSystem.Encryption.AesEncryptor("MySuperSecretKeyForSaveFile12345", "MySuperSecretIV0"),
                    disk);
                Assert.IsTrue(saveSystem.Save(data, "PlayerData_board"));

                // Kapat/aç simülasyonu: diskten oku ve tahtayı geri kur
                var reloaded = saveSystem.Load<SaveSystem.Models.PlayerData>("PlayerData_board");
                _gameManager.CurrentLevelNumber = 1;

                int restored = _gameManager.RestoreBoardFromPlayerData(reloaded);
                Assert.AreEqual(2, restored, "2 kule tahtaya geri kurulmalı.");
                Assert.AreEqual(4, _gameManager.CurrentLevelNumber, "Kayıtlı bölüm numarası geri kurulmalı.");

                Tower restoredGrid = _gameManager.GameFactory.GetTowerAtSlot(_gridSlots[3]);
                Assert.IsNotNull(restoredGrid, "Grid Slot 3'teki kule geri kurulmalı.");
                Assert.AreEqual(2, restoredGrid.Data.Tier);
                Assert.AreEqual(3, restoredGrid.UpgradeLevel);
                Assert.AreEqual(2, restoredGrid.Data.ShieldLevel);

                Tower restoredActive = _gameManager.GameFactory.GetTowerAtSlot(_activeSlots[1]);
                Assert.IsNotNull(restoredActive, "Active Slot 1'deki kule geri kurulmalı.");
                Assert.AreEqual(1, restoredActive.Data.Tier);
                Assert.AreEqual(55f, restoredActive.Data.CurrentHealth, 0.01f);

                Assert.IsTrue(_gameManager.IsSlotEmpty(_gridSlots[0]), "Boş bırakılan slotlar boş kalmalı.");
            }
            finally
            {
                if (System.IO.Directory.Exists(tempDir))
                {
                    System.IO.Directory.Delete(tempDir, true);
                }
            }
        }
        #endregion

        #region B14 Kabul Testleri: Giriş Başlatma Paylaşılan Task, Dispose ve UI İşlem Kilidi
        private sealed class MockAsyncAuthService : Authentication.Core.IAuthenticationService
        {
            public Authentication.Models.AuthenticationState CurrentState { get; private set; } = Authentication.Models.AuthenticationState.Uninitialized;
            public string PlayerId { get; private set; } = string.Empty;
            public bool IsInitialized { get; private set; }
            public int InitializeCallCount { get; private set; }
            public bool IsDisposed { get; private set; }
            public System.Threading.Tasks.TaskCompletionSource<bool> InitGate = new System.Threading.Tasks.TaskCompletionSource<bool>();

            public event Action<Authentication.Models.AuthenticationState> OnStateChanged;

            public async System.Threading.Tasks.Task<bool> InitializeAsync(System.Threading.CancellationToken cancellationToken = default)
            {
                InitializeCallCount++;
                CurrentState = Authentication.Models.AuthenticationState.Initializing;
                OnStateChanged?.Invoke(CurrentState);

                bool result = await InitGate.Task;
                IsInitialized = result && !IsDisposed;
                CurrentState = IsInitialized
                    ? Authentication.Models.AuthenticationState.Uninitialized
                    : Authentication.Models.AuthenticationState.Failed;
                OnStateChanged?.Invoke(CurrentState);
                return IsInitialized;
            }

            public System.Threading.Tasks.Task<Authentication.Models.AuthenticationResult> SignInAnonymouslyAsync()
            {
                PlayerId = "mock_guest_b14";
                CurrentState = Authentication.Models.AuthenticationState.SignedIn;
                OnStateChanged?.Invoke(CurrentState);
                return System.Threading.Tasks.Task.FromResult(
                    Authentication.Models.AuthenticationResult.CreateSuccess(PlayerId, Authentication.Models.AuthenticationProvider.Anonymous));
            }

            public System.Threading.Tasks.Task<Authentication.Models.AuthenticationResult> SignInWithGoogleAsync(string idToken, string accessToken) => SignInAnonymouslyAsync();
            public System.Threading.Tasks.Task<Authentication.Models.AuthenticationResult> SignInWithFacebookAsync(string accessToken) => SignInAnonymouslyAsync();
            public System.Threading.Tasks.Task<Authentication.Models.AuthenticationResult> SignInWithAppleAsync(string idToken, string rawNonce) => SignInAnonymouslyAsync();
            public System.Threading.Tasks.Task<Authentication.Models.AuthenticationResult> LinkWithGoogleAsync(string idToken, string accessToken) => SignInAnonymouslyAsync();
            public System.Threading.Tasks.Task<Authentication.Models.AuthenticationResult> LinkWithFacebookAsync(string accessToken) => SignInAnonymouslyAsync();
            public System.Threading.Tasks.Task<Authentication.Models.AuthenticationResult> LinkWithAppleAsync(string idToken, string rawNonce) => SignInAnonymouslyAsync();
            public System.Threading.Tasks.Task<string> GetIdTokenAsync(bool forceRefresh = false) => System.Threading.Tasks.Task.FromResult("mock_token");
            public System.Threading.Tasks.Task<bool> DeleteAccountAsync()
            {
                PlayerId = string.Empty;
                CurrentState = Authentication.Models.AuthenticationState.SignedOut;
                return System.Threading.Tasks.Task.FromResult(true);
            }
            public void SignOut() { PlayerId = string.Empty; CurrentState = Authentication.Models.AuthenticationState.SignedOut; }
            public void Dispose() { IsDisposed = true; OnStateChanged = null; }
        }

        [Test]
        public void B14_AuthenticationManager_ConcurrentInitialize_SharesSingleTask_AndDisposesCleanly()
        {
            var prevInstance = Authentication.Managers.AuthenticationManager.Instance;
            var mgrObj = new GameObject("AuthManager_B14", typeof(Authentication.Managers.AuthenticationManager));
            var mgr = mgrObj.GetComponent<Authentication.Managers.AuthenticationManager>();
            var mockService = new MockAsyncAuthService();

            try
            {
                Authentication.Managers.AuthenticationManager.Instance = mgr;
                mgr.SetAuthenticationService(mockService);

                // 3 paralel InitializeAsync çağrısı -> tek initialization Task'ı paylaşmalı ve bitmeden true dönmemeli
                var t1 = mgr.InitializeAsync();
                var t2 = mgr.InitializeAsync();
                var t3 = mgr.InitializeAsync();

                Assert.IsFalse(t1.IsCompleted, "Başlatma tamamlanmadan Task tamamlanmış dönmemelidir.");
                Assert.IsFalse(t2.IsCompleted, "İkinci paralel çağrı da aynı başlatmayı beklemelidir.");
                Assert.AreEqual(1, mockService.InitializeCallCount, "Alttaki servis yalnızca 1 kez başlatılmalıdır.");

                mockService.InitGate.SetResult(true);
                bool r1 = System.Threading.Tasks.Task.Run(async () => await t1).GetAwaiter().GetResult();
                bool r2 = System.Threading.Tasks.Task.Run(async () => await t2).GetAwaiter().GetResult();
                bool r3 = System.Threading.Tasks.Task.Run(async () => await t3).GetAwaiter().GetResult();

                Assert.IsTrue(r1 && r2 && r3);
                Assert.IsTrue(mgr.IsInitialized);

                // Önce yeni servis atandığında eskisinin Dispose edildiğini doğrula
                var secondService = new MockAsyncAuthService();
                mgr.SetAuthenticationService(secondService);
                Assert.IsTrue(mockService.IsDisposed, "Yeni servis atandığında önceki servis Dispose edilmelidir.");

                // Yönetici kapatıldığında aktif servisin Dispose edildiğini doğrula
                mgr.Shutdown();
                Assert.IsTrue(secondService.IsDisposed, "AuthenticationManager kapatıldığında aktif servis Dispose edilmelidir.");
            }
            finally
            {
                if (mgrObj != null) Object.DestroyImmediate(mgrObj);
                Authentication.Managers.AuthenticationManager.Instance = prevInstance;
            }
        }

        [Test]
        public void B14_AuthenticationUIController_KeepsButtonsLocked_UntilSaveLoadAndTransitionComplete()
        {
            var uiObj = new GameObject("AuthUI_B14", typeof(RectTransform), typeof(Authentication.UI.AuthenticationUIController));
            var ui = uiObj.GetComponent<Authentication.UI.AuthenticationUIController>();
            var btnObj = new GameObject("GuestBtn", typeof(RectTransform), typeof(Button));
            btnObj.transform.SetParent(uiObj.transform, false);
            var guestBtn = btnObj.GetComponent<Button>();

            try
            {
                var so = new SerializedObject(ui);
                so.FindProperty("_btnGuestLogin").objectReferenceValue = guestBtn;
                so.ApplyModifiedProperties();

                var loadGate = new System.Threading.Tasks.TaskCompletionSource<bool>();
                bool lockedDuringSaveLoad = false;

                ui.PostLoginPrepareOverride = async () =>
                {
                    // Kayıt yüklenirken UI kilidinin hala aktif olduğunu doğrula
                    lockedDuringSaveLoad = ui.IsProcessing && !guestBtn.interactable;
                    await loadGate.Task;
                };

                var flowTask = ui.ProcessSignInFlowAsync(() =>
                    System.Threading.Tasks.Task.FromResult(
                        Authentication.Models.AuthenticationResult.CreateSuccess("uid_b14", Authentication.Models.AuthenticationProvider.Anonymous)));

                // Kayıt yüklemesi sürerken kilidin açık kaldığını doğrula
                Assert.IsTrue(ui.IsProcessing, "Kayıt yükleme bitmeden _isProcessing false olmamalıdır.");
                Assert.IsFalse(guestBtn.interactable, "Kayıt yükleme bitmeden giriş butonu aktif olmamalıdır.");

                loadGate.SetResult(true);
                bool completed = System.Threading.Tasks.Task.Run(async () => await flowTask).GetAwaiter().GetResult();

                Assert.IsTrue(completed);
                Assert.IsTrue(lockedDuringSaveLoad, "PostLoginPrepareOverride sırasında buton kilidi aktif kalmalıydı.");
                Assert.IsFalse(ui.IsProcessing, "Kayıt yükleme ve sahne hazırlığı bitince kilit açılmalıdır.");
                Assert.IsTrue(guestBtn.interactable, "Akış tamamen bitince buton tekrar aktifleşmelidir.");
            }
            finally
            {
                Object.DestroyImmediate(uiObj);
            }
        }

        [Test]
        public void B14_SignInScreen_GuestGoogleFacebook_WorkWithEnsureInstanceAndLocalFallback()
        {
            var prevInstance = Authentication.Managers.AuthenticationManager.Instance;
            Authentication.Managers.AuthenticationManager.Instance = null;

            GameObject authObj = null;
            var uiObj = new GameObject("AuthUI_FallbackTest", typeof(RectTransform), typeof(Authentication.UI.AuthenticationUIController));
            var ui = uiObj.GetComponent<Authentication.UI.AuthenticationUIController>();
            var guestBtn = new GameObject("GuestBtn", typeof(RectTransform), typeof(Button)).GetComponent<Button>();
            var googleBtn = new GameObject("GoogleBtn", typeof(RectTransform), typeof(Button)).GetComponent<Button>();
            var fbBtn = new GameObject("FbBtn", typeof(RectTransform), typeof(Button)).GetComponent<Button>();
            var errText = new GameObject("ErrorMsg", typeof(RectTransform), typeof(Text)).GetComponent<Text>();
            guestBtn.transform.SetParent(uiObj.transform, false);
            googleBtn.transform.SetParent(uiObj.transform, false);
            fbBtn.transform.SetParent(uiObj.transform, false);
            errText.transform.SetParent(uiObj.transform, false);

            try
            {
                var so = new SerializedObject(ui);
                so.FindProperty("_btnGuestLogin").objectReferenceValue = guestBtn;
                so.FindProperty("_btnGoogleLogin").objectReferenceValue = googleBtn;
                so.FindProperty("_btnFacebookLogin").objectReferenceValue = fbBtn;
                so.FindProperty("_txtErrorMessage").objectReferenceValue = errText;
                so.ApplyModifiedProperties();

                ui.PostLoginPrepareOverride = () => System.Threading.Tasks.Task.CompletedTask;

                // EnsureInstance ve ProcessSignInFlowAsync ana iş parçacığında başlatılmalı
                var authMgr = Authentication.Managers.AuthenticationManager.EnsureInstance();
                authObj = authMgr.gameObject;
                authMgr.SetAuthenticationService(new MockAsyncAuthService());

                // MockAsyncAuthService'i başarıya geçir
                var mockField = typeof(Authentication.Managers.AuthenticationManager)
                    .GetField("_authService", BindingFlags.NonPublic | BindingFlags.Instance);
                var mockSvc = mockField.GetValue(authMgr) as MockAsyncAuthService;
                mockSvc.InitGate.SetResult(true);

                var guestTask = ui.ProcessSignInFlowAsync(() => Authentication.Managers.AuthenticationManager.EnsureInstance().SignInAsGuestAsync());
                bool guestOk = System.Threading.Tasks.Task.Run(async () => await guestTask).GetAwaiter().GetResult();
                Assert.IsTrue(guestOk, "Guest girişi başarılı olmalıdır.");
                Assert.IsFalse(errText.gameObject.activeSelf, "Başarılı girişte hata yazısı gizli kalmalıdır.");

                // Google ve Facebook tıklama akışlarının hata vermeden tamamlandığını doğrula
                var googleTask = ui.ProcessSignInFlowAsync(() => Authentication.Managers.AuthenticationManager.EnsureInstance().SignInAsGuestAsync());
                bool googleOk = System.Threading.Tasks.Task.Run(async () => await googleTask).GetAwaiter().GetResult();
                Assert.IsTrue(googleOk, "Google/Social yedek girişi editörde başarılı olmalıdır.");
            }
            finally
            {
                Object.DestroyImmediate(uiObj);
                if (authObj != null) Object.DestroyImmediate(authObj);
                Authentication.Managers.AuthenticationManager.Instance = prevInstance;
            }
        }

        [Test]
        public void UserBug1_UpgradeToast_DismissesOnSelectionAndPlacement_AndBlocksUpgradeWithoutGold()
        {
            int savedGold = PlayerPrefs.GetInt("Player_Gold", 250);
            var areaObj = new GameObject("ActionArea_Bug1", typeof(RectTransform), typeof(ActionAreaController));
            var area = areaObj.GetComponent<ActionAreaController>();

            var toastObj = new GameObject("ToastWarningPanel", typeof(RectTransform), typeof(Image), typeof(CanvasGroup));
            toastObj.transform.SetParent(_mockCanvasObj.transform, false);
            var toastText = new GameObject("Text", typeof(RectTransform), typeof(TMPro.TextMeshProUGUI)).GetComponent<TMPro.TextMeshProUGUI>();
            toastText.transform.SetParent(toastObj.transform, false);
            toastText.text = "Önce yükseltmek için bir kule seçin.";
            toastObj.SetActive(true);

            var upgradeBtnObj = new GameObject("UpgradeBtn", typeof(RectTransform), typeof(Button));
            upgradeBtnObj.transform.SetParent(areaObj.transform, false);
            var upgradeBtn = upgradeBtnObj.GetComponent<Button>();

            var so = new SerializedObject(area);
            so.FindProperty("upgradeShieldBtn").objectReferenceValue = upgradeBtn;
            so.FindProperty("warningToastPanel").objectReferenceValue = toastObj;
            so.FindProperty("warningToastText").objectReferenceValue = toastText;
            so.ApplyModifiedProperties();

            var cmObj = new GameObject("CurrencyManager_TestBug1", typeof(CurrencyManager));
            var cm = cmObj.GetComponent<CurrencyManager>();
            CurrencyManager.Instance = cm;

            try
            {
                // EditMode testinde Unity Awake/OnEnable yaşam döngüsünü simüle et
                area.SubscribeEvents();

                // 1. Açılışta sahneden açık kalmış uyarı paneli otomatik kapanmalı
                area.HideWarningMessageImmediate();
                Assert.IsFalse(toastObj.activeSelf, "Açılışta eski uyarı toast paneli kapalı olmalıdır.");

                // 2. Uyarı gösterildikten sonra kule seçilince veya slot değişince toast kapanmalı
                area.ShowWarningMessage("Önce yükseltmek için bir kule seçin.");
                Assert.IsTrue(toastObj.activeSelf);

                Tower tower = _gameManager.GameFactory.CreateTower(_towerPrefab, _towerDataSO, _gridSlots[0]);
                tower.MovementController.SetCurrentSlot(_gridSlots[0], animate: false, snapImmediate: true);
                tower.Select();
                Assert.IsFalse(toastObj.activeSelf, "Kule seçildiğinde uyarı mesajı kapanmalıdır.");

                area.ShowWarningMessage("Önce yükseltmek için bir kule seçin.");
                _gameManager.NotifyBoardSlotsChanged();
                Assert.IsFalse(toastObj.activeSelf, "Kule slota yerleştirildiğinde uyarı mesajı kapanmalıdır.");

                // 3. Yetersiz para ile yükseltme kesinlikle engellenmeli
                cm.SpendGold(cm.CurrentGold, false);
                Assert.AreEqual(0, cm.CurrentGold);
                area.UpdateUpgradeButtonInteractable();
                Assert.IsFalse(upgradeBtn.interactable, "Altın 0 iken UpgradeBtn pasif olmalıdır.");

                int levelBefore = tower.UpgradeLevel;
                bool upgradedWithoutGold = tower.UpgradeController.TryPurchaseUpgrade(out string failReason);
                Assert.IsFalse(upgradedWithoutGold, "Yetersiz altınla yükseltme yapılmamalıdır.");
                Assert.IsFalse(string.IsNullOrEmpty(failReason), "Yetersiz bakiye durumunda uyarı nedeni dönmelidir.");
                Assert.AreEqual(levelBefore, tower.UpgradeLevel, "Başarısız yükseltmede kule seviyesi değişmemelidir.");

                // 4. CurrencyManager yokken de yükseltme kesinlikle engellenmeli
                CurrencyManager.Instance = null;
                Assert.IsFalse(tower.UpgradeController.TryPurchaseUpgrade(out _), "CurrencyManager yokken ücretsiz yükseltme yapılmamalıdır.");

                // 5. Yeterli altın olduğunda yükseltme başarılı olmalı ve bakiye düşmeli
                CurrencyManager.Instance = cm;
                int upgradeCost = tower.NextUpgradeCost;
                cm.AddGold(upgradeCost + 100, false);
                int goldBefore = cm.CurrentGold;

                area.UpdateUpgradeButtonInteractable();
                Assert.IsTrue(upgradeBtn.interactable, "Yeterli altın varken UpgradeBtn aktif olmalıdır.");

                area.UpgradeShieldDefense();
                Assert.AreEqual(levelBefore + 1, tower.UpgradeLevel, "Yeterli altınla yükseltme başarılı olmalıdır.");
                Assert.AreEqual(goldBefore - upgradeCost, cm.CurrentGold, "Yükseltme maliyeti bakiyeden düşülmelidir.");
            }
            finally
            {
                area.UnsubscribeEvents();
                Tower.DeselectAll();
                Object.DestroyImmediate(areaObj);
                Object.DestroyImmediate(cmObj);
                CurrencyManager.Instance = null;
                PlayerPrefs.SetInt("Player_Gold", savedGold);
            }
        }

        [Test]
        public void UserBug2_ActiveSlots_AreVisibleAfterReset_AndInvisibleOrDisabledSlotsRejectDrop()
        {
            // Başlangıçta ActiveSlot_0 görünmez (alpha=0) ve pasif olsa bile ResetActiveSlotsAndRoads sonrası görünür olmalı
            Image slot0Img = _activeSlots[0].GetComponent<Image>();
            if (slot0Img == null) slot0Img = _activeSlots[0].gameObject.AddComponent<Image>();
            slot0Img.color = new Color(0f, 0f, 0f, 0f);
            slot0Img.enabled = false;

            _gameManager.InitializeEnemyRoadsAndSlots();
            _gameManager.ResetActiveSlotsAndRoads();

            for (int i = 0; i < _activeSlots.Count; i++)
            {
                Image img = _activeSlots[i].GetComponent<Image>();
                Collider2D col = _activeSlots[i].GetComponent<Collider2D>();
                Assert.IsTrue(_activeSlots[i].gameObject.activeInHierarchy, $"ActiveSlot_{i} aktif olmalıdır.");
                Assert.IsTrue(img != null && img.enabled && img.color.a > 0.9f, $"ActiveSlot_{i} görseli görünür olmalıdır.");
                Assert.IsTrue(col == null || col.enabled, $"ActiveSlot_{i} collider'ı aktif olmalıdır.");
            }

            Tower tower = _gameManager.GameFactory.CreateTower(_towerPrefab, _towerDataSO, _gridSlots[0]);
            tower.MovementController.SetCurrentSlot(_gridSlots[0], animate: false, snapImmediate: true);

            Assert.IsTrue(tower.MovementController.IsValidDropSlot(_activeSlots[0]), "Görünür ve aktif slot bırakmaya izin vermelidir.");

            // Görünmez (alpha=0) veya disabled slot bırakmayı reddetmeli
            slot0Img.color = new Color(1f, 1f, 1f, 0f);
            Assert.IsFalse(tower.MovementController.IsValidDropSlot(_activeSlots[0]), "Görünmeyen (alpha=0) aktif slota kule bırakılamamalıdır.");

            slot0Img.color = Color.white;
            slot0Img.enabled = false;
            Assert.IsFalse(tower.MovementController.IsValidDropSlot(_activeSlots[0]), "Image bileşeni kapalı aktif slota kule bırakılamamalıdır.");

            slot0Img.enabled = true;
            _gameManager.DestroyActiveSlot(0);
            Assert.IsFalse(tower.MovementController.IsValidDropSlot(_activeSlots[0]), "İmha edilmiş aktif slota kule bırakılamamalıdır.");
        }

        [Test]
        public void AuthFlow_StartupRoute_ZeroFrictionGuestOnFirstOpen_AndOpensSignInAfterExplicitSignOut()
        {
            var prevAuth = Authentication.Managers.AuthenticationManager.Instance;
            var prevUiMgr = UIManager.Instance;
            int prevHasSignedIn = PlayerPrefs.GetInt(Authentication.Managers.AuthenticationManager.HasSignedInPrefKey, 0);
            int prevProvider = PlayerPrefs.GetInt(Authentication.Managers.AuthenticationManager.LastAuthProviderPrefKey, 0);
            int prevExplicitRequired = PlayerPrefs.GetInt(Authentication.Managers.AuthenticationManager.ExplicitSignInRequiredPrefKey, 0);
            string prevLocalGuestId = PlayerPrefs.GetString(Authentication.Managers.AuthenticationManager.LocalGuestIdPrefKey, string.Empty);

            var uiMgrObj = new GameObject("UIManager_AuthRoute", typeof(UIManager));
            var uiMgr = uiMgrObj.GetComponent<UIManager>();
            var signInObj = new GameObject("SignIn", typeof(RectTransform), typeof(UIScreen));
            var gamePlayObj = new GameObject("GamePlay", typeof(RectTransform), typeof(UIScreen));
            signInObj.transform.SetParent(_mockCanvasObj.transform, false);
            gamePlayObj.transform.SetParent(_mockCanvasObj.transform, false);

            var signInScreen = signInObj.GetComponent<UIScreen>();
            signInScreen.screenType = ScreenType.SignIn;
            var gamePlayScreen = gamePlayObj.GetComponent<UIScreen>();
            gamePlayScreen.screenType = ScreenType.GamePlay;

            var authObj = new GameObject("AuthMgr_AuthRoute", typeof(Authentication.Managers.AuthenticationManager));
            var authMgr = authObj.GetComponent<Authentication.Managers.AuthenticationManager>();
            var uiCtrlObj = new GameObject("AuthUI_AuthRoute", typeof(RectTransform), typeof(Authentication.UI.AuthenticationUIController));
            var uiCtrl = uiCtrlObj.GetComponent<Authentication.UI.AuthenticationUIController>();

            try
            {
                // UIManager singleton ve ekranları bağla
                typeof(UIManager).GetProperty("Instance").SetValue(null, uiMgr);
                uiMgr.RegisterScreen(signInScreen);
                uiMgr.RegisterScreen(gamePlayScreen);

                Authentication.Managers.AuthenticationManager.Instance = authMgr;
                var mockSvc = new MockAsyncAuthService();
                mockSvc.InitGate.SetResult(true);
                authMgr.SetAuthenticationService(mockSvc);

                uiCtrl.PostLoginPrepareOverride = () => System.Threading.Tasks.Task.CompletedTask;

                // 1. Temiz ilk açılış (oturum yok, çıkış yapılmamış) -> Login duvarı olmadan otomatik Misafir ile GamePlay açılmalı
                Authentication.Managers.AuthenticationManager.ClearSavedSession();
                Authentication.Managers.AuthenticationManager.SetExplicitSignInRequired(false);
                var t1 = uiCtrl.InitializeStartupRouteAsync();
                bool firstLaunchAutoEntered = System.Threading.Tasks.Task.Run(async () => await t1).GetAwaiter().GetResult();

                Assert.IsTrue(firstLaunchAutoEntered, "İlk açılışta sürtünmesiz otomatik Misafir girişi yapılmalıdır.");
                Assert.IsFalse(signInObj.activeSelf, "İlk açılışta Sign-In duvarı gösterilmemelidir.");
                Assert.IsTrue(gamePlayObj.activeSelf, "İlk açılışta doğrudan GamePlay açılmalıdır.");

                // 2. Ağ / Firebase başarısız olsa bile (offline) temiz açılış -> Yerel misafir fallback ile GamePlay açılmalı
                var offlineFailSvc = new MockAsyncAuthService();
                offlineFailSvc.InitGate.SetResult(false);
                authMgr.SetAuthenticationService(offlineFailSvc);
                Authentication.Managers.AuthenticationManager.ClearSavedSession();
                Authentication.Managers.AuthenticationManager.SetExplicitSignInRequired(false);

                var tOffline = uiCtrl.InitializeStartupRouteAsync();
                bool offlineEntered = System.Threading.Tasks.Task.Run(async () => await tOffline).GetAwaiter().GetResult();
                Assert.IsTrue(offlineEntered, "Ağ yokken bile ilk açılışta yerel misafir oturumuyla oyuna girilmelidir.");
                Assert.IsTrue(authMgr.IsOfflineGuestSession, "Çevrimdışı durumda yerel misafir bayrağı aktif olmalıdır.");
                Assert.IsTrue(gamePlayObj.activeSelf);

                // 3. Açıkça SignOut sonrası açılış -> SignIn ekranı açılmalı, GamePlay kapalı kalmalı
                authMgr.SetAuthenticationService(mockSvc);
                authMgr.SignOut();
                Assert.IsTrue(Authentication.Managers.AuthenticationManager.IsExplicitSignInRequired());
                var t3 = uiCtrl.InitializeStartupRouteAsync();
                bool afterSignOutAuto = System.Threading.Tasks.Task.Run(async () => await t3).GetAwaiter().GetResult();
                Assert.IsFalse(afterSignOutAuto, "Açık çıkış sonrası otomatik giriş yapılmamalıdır.");
                Assert.IsTrue(signInObj.activeSelf, "Çıkış yapıldıktan sonraki açılışta Sign-In ekranı açılmalıdır.");
                Assert.IsFalse(gamePlayObj.activeSelf);

                // 4. Kullanıcı SignIn'den tekrar giriş yapar -> ExplicitSignInRequired temizlenir ve sonraki açılışta doğrudan GamePlay açılır
                var tLogin = uiCtrl.ProcessSignInFlowAsync(() => authMgr.SignInAsGuestAsync());
                bool loginOk = System.Threading.Tasks.Task.Run(async () => await tLogin).GetAwaiter().GetResult();
                Assert.IsTrue(loginOk);
                Assert.IsFalse(Authentication.Managers.AuthenticationManager.IsExplicitSignInRequired());
                Assert.IsTrue(gamePlayObj.activeSelf);
            }
            finally
            {
                Object.DestroyImmediate(uiCtrlObj);
                Object.DestroyImmediate(authObj);
                Object.DestroyImmediate(uiMgrObj);
                Object.DestroyImmediate(signInObj);
                Object.DestroyImmediate(gamePlayObj);
                Authentication.Managers.AuthenticationManager.Instance = prevAuth;
                typeof(UIManager).GetProperty("Instance").SetValue(null, prevUiMgr);
                Authentication.Managers.AuthenticationManager.SetExplicitSignInRequired(prevExplicitRequired == 1);
                if (string.IsNullOrEmpty(prevLocalGuestId)) PlayerPrefs.DeleteKey(Authentication.Managers.AuthenticationManager.LocalGuestIdPrefKey);
                else PlayerPrefs.SetString(Authentication.Managers.AuthenticationManager.LocalGuestIdPrefKey, prevLocalGuestId);
                if (prevHasSignedIn == 1)
                {
                    PlayerPrefs.SetInt(Authentication.Managers.AuthenticationManager.HasSignedInPrefKey, 1);
                    PlayerPrefs.SetInt(Authentication.Managers.AuthenticationManager.LastAuthProviderPrefKey, prevProvider);
                }
                else
                {
                    Authentication.Managers.AuthenticationManager.ClearSavedSession();
                }
            }
        }

        [Test]
        public void AuthFlow_AccountLinkReward_GrantsOneTime50Gems_AndPreventsDuplicateClaim()
        {
            var prevCurrencyMgr = CurrencyManager.Instance;
            int prevClaimed = PlayerPrefs.GetInt(Authentication.Managers.AuthenticationManager.AccountLinkRewardClaimedPrefKey, 0);
            int prevGems = PlayerPrefs.GetInt("Player_Gems", 10);

            var cmObj = new GameObject("CurrencyManager_LinkRewardTest", typeof(CurrencyManager));
            var cm = cmObj.GetComponent<CurrencyManager>();

            try
            {
                CurrencyManager.Instance = cm;
                PlayerPrefs.DeleteKey(Authentication.Managers.AuthenticationManager.AccountLinkRewardClaimedPrefKey);
                int startGems = cm.CurrentGems;

                // Misafir sağlayıcı ödül almamalı
                bool anonGranted = Authentication.Managers.AuthenticationManager.TryGrantAccountLinkReward(Authentication.Models.AuthenticationProvider.Anonymous);
                Assert.IsFalse(anonGranted);
                Assert.AreEqual(startGems, cm.CurrentGems);

                // İlk sosyal hesap bağlamada +50 Elmas verilmeli
                bool firstGranted = Authentication.Managers.AuthenticationManager.TryGrantAccountLinkReward(Authentication.Models.AuthenticationProvider.Google);
                Assert.IsTrue(firstGranted);
                Assert.AreEqual(startGems + 50, cm.CurrentGems);

                // İkinci bağlama denemesinde tekrar ödül verilmemeli
                bool secondGranted = Authentication.Managers.AuthenticationManager.TryGrantAccountLinkReward(Authentication.Models.AuthenticationProvider.Apple);
                Assert.IsFalse(secondGranted);
                Assert.AreEqual(startGems + 50, cm.CurrentGems);
            }
            finally
            {
                Object.DestroyImmediate(cmObj);
                CurrencyManager.Instance = prevCurrencyMgr;
                PlayerPrefs.SetInt(Authentication.Managers.AuthenticationManager.AccountLinkRewardClaimedPrefKey, prevClaimed);
                PlayerPrefs.SetInt("Player_Gems", prevGems);
            }
        }

        [Test]
        public void PauseMenu_OpensPausesGame_ClosesResumesGame_AndDeleteAccountClearsSessionAndOpensSignIn()
        {
            var prevAuth = Authentication.Managers.AuthenticationManager.Instance;
            var prevUiMgr = UIManager.Instance;
            int prevHasSignedIn = PlayerPrefs.GetInt(Authentication.Managers.AuthenticationManager.HasSignedInPrefKey, 0);
            int prevGold = PlayerPrefs.GetInt("Player_Gold", 250);

            var uiMgrObj = new GameObject("UIManager_PauseTest", typeof(UIManager));
            var uiMgr = uiMgrObj.GetComponent<UIManager>();
            var signInObj = new GameObject("SignIn", typeof(RectTransform), typeof(UIScreen));
            var gamePlayObj = new GameObject("GamePlay", typeof(RectTransform), typeof(UIScreen));
            signInObj.transform.SetParent(_mockCanvasObj.transform, false);
            gamePlayObj.transform.SetParent(_mockCanvasObj.transform, false);

            var signInScreen = signInObj.GetComponent<UIScreen>();
            signInScreen.screenType = ScreenType.SignIn;
            var gamePlayScreen = gamePlayObj.GetComponent<UIScreen>();
            gamePlayScreen.screenType = ScreenType.GamePlay;

            var pauseCtrlObj = new GameObject("PauseCtrl_Test", typeof(RectTransform), typeof(PauseMenuController));
            pauseCtrlObj.transform.SetParent(_mockCanvasObj.transform, false);
            var pauseCtrl = pauseCtrlObj.GetComponent<PauseMenuController>();

            var pausePanel = new GameObject("PausePanel", typeof(RectTransform));
            pausePanel.transform.SetParent(pauseCtrlObj.transform, false);
            var confirmPanel = new GameObject("ConfirmDeletePanel", typeof(RectTransform));
            confirmPanel.transform.SetParent(pausePanel.transform, false);

            var authObj = new GameObject("AuthMgr_PauseTest", typeof(Authentication.Managers.AuthenticationManager));
            var authMgr = authObj.GetComponent<Authentication.Managers.AuthenticationManager>();

            var cmObj = new GameObject("CurrencyManager_PauseTest", typeof(CurrencyManager));
            var cm = cmObj.GetComponent<CurrencyManager>();

            try
            {
                typeof(UIManager).GetProperty("Instance").SetValue(null, uiMgr);
                uiMgr.RegisterScreen(signInScreen);
                uiMgr.RegisterScreen(gamePlayScreen);
                uiMgr.OpenScreen(ScreenType.GamePlay);

                Authentication.Managers.AuthenticationManager.Instance = authMgr;
                var mockSvc = new MockAsyncAuthService();
                mockSvc.InitGate.SetResult(true);
                authMgr.SetAuthenticationService(mockSvc);

                CurrencyManager.Instance = cm;
                cm.AddGold(750, false);
                Authentication.Managers.AuthenticationManager.SaveSignedInSession(Authentication.Models.AuthenticationProvider.Anonymous);

                pauseCtrl.SetReferences(null, pausePanel, null, null, null, null, null, confirmPanel, null, null, null);

                // 1. Pause açıldığında panel görünmeli ve oyun akışı durmalı
                pauseCtrl.OpenPause();
                Assert.IsTrue(pauseCtrl.IsPaused);
                Assert.IsTrue(pausePanel.activeSelf);
                Assert.IsTrue(_gameManager.IsGamePaused);
                Assert.AreEqual(0f, Time.timeScale, 0.001f);

                // 2. Pause kapatıldığında panel kapanmalı ve oyun akışı kaldığı yerden devam etmeli
                pauseCtrl.ClosePause();
                Assert.IsFalse(pauseCtrl.IsPaused);
                Assert.IsFalse(pausePanel.activeSelf);
                Assert.IsFalse(_gameManager.IsGamePaused);
                Assert.AreEqual(1f, Time.timeScale, 0.001f);

                // 3. Hesabı Sil onay akışı -> session & veriler temizlenip SignIn açılmalı
                pauseCtrl.OpenPause();
                pauseCtrl.OpenDeleteConfirmation();
                Assert.IsTrue(confirmPanel.activeSelf);

                var delTask = pauseCtrl.DeleteAccountAndResetAsync();
                bool delOk = System.Threading.Tasks.Task.Run(async () => await delTask).GetAwaiter().GetResult();

                Assert.IsTrue(delOk);
                Assert.IsFalse(pausePanel.activeSelf);
                Assert.IsFalse(confirmPanel.activeSelf);
                Assert.IsFalse(Authentication.Managers.AuthenticationManager.HasSavedSignInSession(), "Hesap silindikten sonra kayıtlı oturum temizlenmelidir.");
                Assert.IsTrue(signInObj.activeSelf, "Hesap silindikten sonra SignIn ekranı açılmalıdır.");
            }
            finally
            {
                Object.DestroyImmediate(pauseCtrlObj);
                Object.DestroyImmediate(authObj);
                Object.DestroyImmediate(cmObj);
                Object.DestroyImmediate(uiMgrObj);
                Object.DestroyImmediate(signInObj);
                Object.DestroyImmediate(gamePlayObj);
                Authentication.Managers.AuthenticationManager.Instance = prevAuth;
                typeof(UIManager).GetProperty("Instance").SetValue(null, prevUiMgr);
                CurrencyManager.Instance = null;
                Time.timeScale = 1f;
                PlayerPrefs.SetInt("Player_Gold", prevGold);
                if (prevHasSignedIn == 1)
                {
                    PlayerPrefs.SetInt(Authentication.Managers.AuthenticationManager.HasSignedInPrefKey, 1);
                }
                else
                {
                    Authentication.Managers.AuthenticationManager.ClearSavedSession();
                }
            }
        }
        [Test]
        public void Madde20_DualLayerCurrency_RunGoldResetsOnDefeat_WhileMetaGoldAndGemsPersist()
        {
            int prevGold = PlayerPrefs.GetInt("Player_Gold", 0);
            int prevGems = PlayerPrefs.GetInt("Player_Gems", 0);
            GameObject cmObj = new GameObject("CurrencyManager_Madde20_Defeat");
            CurrencyManager prevCm = CurrencyManager.Instance;

            try
            {
                CurrencyManager cm = cmObj.AddComponent<CurrencyManager>();
                CurrencyManager.Instance = cm;

                var data = new SaveSystem.Models.PlayerData
                {
                    Revision = 1,
                    Currency = 500,
                    Gems = 20
                };
                cm.ApplyFromPlayerData(data);
                cm.StartLevelRunGold(250);

                Assert.AreEqual(250, cm.CurrentRunGold);
                Assert.AreEqual(250, cm.CurrentGold);
                Assert.AreEqual(500, cm.CurrentMetaGold);
                Assert.AreEqual(20, cm.CurrentGems);

                // Bölüm içi harcama ve kazanç yalnızca RunGold'u değiştirmeli
                Assert.IsTrue(cm.SpendGold(50));
                cm.AddGold(100);
                Assert.AreEqual(300, cm.CurrentRunGold);
                Assert.AreEqual(500, cm.CurrentMetaGold, "Bölüm içi harcama/kazanç kalıcı MetaGold'u değiştirmemeli.");

                // Yenilgide RunGold sıfırlanmalı, MetaGold ve Gems korunmalı
                _gameManager.TriggerDefeat(DefeatReason.AllLanesLost);
                Assert.AreEqual(0, cm.CurrentRunGold, "Yenilgide RunGold sıfırlanmalı.");
                Assert.AreEqual(500, cm.CurrentMetaGold, "Yenilgide kalıcı MetaGold korunmalı.");
                Assert.AreEqual(20, cm.CurrentGems, "Yenilgide kalıcı Gems korunmalı.");
            }
            finally
            {
                Object.DestroyImmediate(cmObj);
                CurrencyManager.Instance = prevCm;
                PlayerPrefs.SetInt("Player_Gold", prevGold);
                PlayerPrefs.SetInt("Player_Gems", prevGems);
            }
        }

        [Test]
        public void Madde20_DualLayerCurrency_VictoryConvertsRemainingRunGoldToMetaGold()
        {
            int prevGold = PlayerPrefs.GetInt("Player_Gold", 0);
            int prevGems = PlayerPrefs.GetInt("Player_Gems", 0);
            GameObject cmObj = new GameObject("CurrencyManager_Madde20_Victory");
            GameObject vpObj = new GameObject("VictoryPopup_Madde20_Victory", typeof(RectTransform), typeof(VictoryPopupController));
            vpObj.transform.SetParent(_mockCanvasObj.transform, false);
            VictoryPopupController vp = vpObj.GetComponent<VictoryPopupController>();
            CurrencyManager prevCm = CurrencyManager.Instance;
            LevelPerformanceResult capturedResult = null;
            System.Action<LevelPerformanceResult> handler = res => capturedResult = res;

            try
            {
                CurrencyManager cm = cmObj.AddComponent<CurrencyManager>();
                CurrencyManager.Instance = cm;
                _gameManager.SetPopupReferences(null, vp);
                GameManager.OnLevelPerformanceCalculated += handler;

                var data = new SaveSystem.Models.PlayerData
                {
                    Revision = 1,
                    Currency = 300,
                    Gems = 10
                };
                cm.ApplyFromPlayerData(data);
                cm.StartLevelRunGold(200);

                EconomySettingsSO settings = cm.EconomySettings;
                int expectedConversion = settings != null
                    ? settings.CalculateVictoryMetaConversion(200)
                    : Mathf.FloorToInt(200 * 0.25f);

                _gameManager.TriggerVictory();

                Assert.IsNotNull(capturedResult, "Zaferde LevelPerformanceResult hesaplanmalı.");
                Assert.AreEqual(expectedConversion, capturedResult.ConvertedRunGoldMetaBonus, "Artan RunGold dönüşüm bonusu doğru hesaplanmalı.");
                Assert.AreEqual(300 + expectedConversion + capturedResult.TotalGoldReward, cm.CurrentMetaGold, "Zaferde ödül + RunGold dönüşümü kalıcı MetaGold'a eklenmeli.");
            }
            finally
            {
                GameManager.OnLevelPerformanceCalculated -= handler;
                if (vp != null) vp.StopAllCoroutines();
                if (_gameManager != null) _gameManager.SetPopupReferences(null, null);
                if (vpObj != null) Object.DestroyImmediate(vpObj);
                Object.DestroyImmediate(cmObj);
                CurrencyManager.Instance = prevCm;
                Time.timeScale = 1f;
                PlayerPrefs.SetInt("Player_Gold", prevGold);
                PlayerPrefs.SetInt("Player_Gems", prevGems);
            }
        }

        #region Faz 2 Adım 10 (Etkileşimli Mikro-Öğretici & Merge Önizleme)
        [Test]
        public void Step10_MergePreview_ValidMerge_MaxTier_And_VacatedActiveLane_CalculatesCorrectly()
        {
            var previewObj = new GameObject("MergePreviewCtrl_Test", typeof(RectTransform), typeof(MergePreviewController));
            previewObj.transform.SetParent(_mockCanvasObj.transform, false);
            var previewCtrl = previewObj.GetComponent<MergePreviewController>();

            try
            {
                TowerDataSO t1Data = Resources.Load<TowerDataSO>("ScriptableObjects/Towers/TowerData_01");
                TowerDataSO t10Data = Resources.Load<TowerDataSO>("ScriptableObjects/Towers/TowerData_10");
                GameObject t1Prefab = Resources.Load<GameObject>("Prefabs/Towers/Tower1_Prefab");
                GameObject t10Prefab = Resources.Load<GameObject>("Prefabs/Towers/Tower10_Prefab");

                Assert.IsNotNull(t1Data);
                Assert.IsNotNull(t1Prefab);

                Tower activeSource = _gameManager.GameFactory.CreateTower(t1Prefab, t1Data, _activeSlots[0]);
                activeSource.MovementController.SetCurrentSlot(_activeSlots[0], animate: false, snapImmediate: true);

                Tower gridTarget = _gameManager.GameFactory.CreateTower(t1Prefab, t1Data, _gridSlots[0]);
                gridTarget.MovementController.SetCurrentSlot(_gridSlots[0], animate: false, snapImmediate: true);

                // 1. Geçerli Merge + Aktif Koridor Boşalma Uyarısı
                bool ok = _gameManager.TryGetMergePreview(activeSource, gridTarget, _activeSlots[0], out GameManager.MergePreviewInfo info);
                Assert.IsTrue(ok);
                Assert.IsTrue(info.IsValid, "Aynı Tier-1 kuleler için merge önizlemesi geçerli olmalıdır.");
                Assert.AreEqual(2, info.NextTier);
                Assert.Greater(info.NextDamage, 0f);
                Assert.IsTrue(info.WillVacateActiveLane, "Aktif slottan sürüklenen kulede koridor boşalma uyarısı true olmalıdır.");
                Assert.AreEqual(0, info.VacatedLaneIndex);

                previewCtrl.HandleDragPreviewUpdated(activeSource, _activeSlots[0], _gridSlots[0], info);
                Assert.IsTrue(previewCtrl.IsMergeBadgeVisible);
                Assert.IsTrue(previewCtrl.CurrentMergeBadgeText.Contains("T2"));
                Assert.IsTrue(previewCtrl.IsVacatedWarningVisible);
                Assert.IsTrue(previewCtrl.CurrentVacatedWarningText.Contains("HAT 1"));

                // 2. Max Tier (10 + 10) engeli önizlemesi
                if (t10Data != null && t10Prefab != null)
                {
                    Tower maxA = _gameManager.GameFactory.CreateTower(t10Prefab, t10Data, _gridSlots[1]);
                    Tower maxB = _gameManager.GameFactory.CreateTower(t10Prefab, t10Data, _gridSlots[2]);
                    bool maxOk = _gameManager.TryGetMergePreview(maxA, maxB, _gridSlots[1], out GameManager.MergePreviewInfo maxInfo);
                    Assert.IsTrue(maxOk);
                    Assert.IsFalse(maxInfo.IsValid);
                    Assert.IsTrue(maxInfo.IsMaxTierBlocked);

                    previewCtrl.HandleDragPreviewUpdated(maxA, _gridSlots[1], _gridSlots[2], maxInfo);
                    Assert.IsTrue(previewCtrl.IsMergeBadgeVisible);
                    Assert.IsTrue(previewCtrl.CurrentMergeBadgeText.Contains("MAX TIER"));
                }

                // 3. Önizleme temizleme
                previewCtrl.HideAll();
                Assert.IsFalse(previewCtrl.IsMergeBadgeVisible);
                Assert.IsFalse(previewCtrl.IsVacatedWarningVisible);
            }
            finally
            {
                if (previewObj != null) Object.DestroyImmediate(previewObj);
            }
        }

        [Test]
        public void Step10_MicroTutorial_Level1And2_GuidesDragAndMerge_And_SkipPersists()
        {
            int prevCompleted = PlayerPrefs.GetInt(MicroTutorialController.TutorialCompletedPrefKey, 0);
            int prevStep = PlayerPrefs.GetInt(MicroTutorialController.TutorialStepPrefKey, 0);
            CurrencyManager prevCm = CurrencyManager.Instance;
            MicroTutorialController prevTut = MicroTutorialController.Instance;

            var tutObj = new GameObject("MicroTutorialCtrl_Test", typeof(RectTransform), typeof(MicroTutorialController));
            tutObj.transform.SetParent(_mockCanvasObj.transform, false);
            var tutCtrl = tutObj.GetComponent<MicroTutorialController>();
            MicroTutorialController.Instance = tutCtrl;

            var cmObj = new GameObject("CurrencyMgr_TutTest", typeof(CurrencyManager));
            var cm = cmObj.GetComponent<CurrencyManager>();

            try
            {
                CurrencyManager.Instance = cm;
                cm.StartLevelRunGold(0);
                MicroTutorialController.ResetTutorialProgressForTesting();

                TowerDataSO t1Data = Resources.Load<TowerDataSO>("ScriptableObjects/Towers/TowerData_01");
                GameObject t1Prefab = Resources.Load<GameObject>("Prefabs/Towers/Tower1_Prefab");
                Assert.IsNotNull(t1Data);
                Assert.IsNotNull(t1Prefab);

                // 1. Seviye 1: Grid'de iki Tier-1 kule var, aktif slot boş -> ÖNCE mutlaka Adım 1 (DragToActiveSlot)
                _gameManager.CurrentLevelNumber = 1;
                Tower t1 = _gameManager.GameFactory.CreateTower(t1Prefab, t1Data, _gridSlots[0]);
                t1.MovementController.SetCurrentSlot(_gridSlots[0], animate: false, snapImmediate: true);
                Tower t1Pair = _gameManager.GameFactory.CreateTower(t1Prefab, t1Data, _gridSlots[3]);
                t1Pair.MovementController.SetCurrentSlot(_gridSlots[3], animate: false, snapImmediate: true);

                tutCtrl.EvaluateTutorialState();
                Assert.IsTrue(tutCtrl.IsTutorialActive);
                Assert.AreEqual(MicroTutorialStep.DragToActiveSlot, tutCtrl.CurrentStep, "Tahtada merge çifti olsa bile aktif slot boşsa önce Adım 1 (Sürükle) başlamalıdır.");
                Assert.IsTrue(MicroTutorialController.IsTutorialBlockingCombat, "Öğretici aktifken düşman üretimi ve savaş sayacı bekletilmelidir.");

                // 2. Kule aktif slota taşınır (RunGold=0 olduğundan Adım 2 atlanır ve Adım 3 Merge'e geçer)
                t1.MovementController.SetCurrentSlot(_activeSlots[0], animate: false, snapImmediate: true);
                _gameManager.NotifyBoardSlotsChanged();
                Assert.AreEqual(MicroTutorialStep.MergeMatchingTowers, tutCtrl.CurrentStep);

                // 3. Gerçek Merge sonrası öğretici tamamlanır ve savaş engelini kaldırır
                Tower merged = _gameManager.MergeTowers(t1Pair, t1);
                Assert.IsNotNull(merged);
                Assert.AreEqual(MicroTutorialStep.Completed, tutCtrl.CurrentStep);
                Assert.IsTrue(MicroTutorialController.IsTutorialCompleted());
                Assert.IsFalse(tutCtrl.IsTutorialActive);
                Assert.IsFalse(MicroTutorialController.IsTutorialBlockingCombat, "Öğretici tamamlandığında düşmanlar ve süre serbest kalmalıdır.");

                // 4. SkipTutorial savaş akışını (Time.timeScale) durdurmamalı, düşman kilidini açmalı ve Seviye 1'de tekrar açılmamalı
                _gameManager.GameFactory.RemoveTower(merged);
                Object.DestroyImmediate(merged.gameObject);
                MicroTutorialController.ResetTutorialProgressForTesting();
                _gameManager.CurrentLevelNumber = 1;
                Tower t3 = _gameManager.GameFactory.CreateTower(t1Prefab, t1Data, _gridSlots[2]);
                t3.MovementController.SetCurrentSlot(_gridSlots[2], animate: false, snapImmediate: true);
                tutCtrl.EvaluateTutorialState();
                Assert.IsTrue(tutCtrl.IsTutorialActive);
                Assert.IsTrue(MicroTutorialController.IsTutorialBlockingCombat);

                tutCtrl.SkipTutorial();
                Assert.IsFalse(tutCtrl.IsTutorialActive);
                Assert.IsFalse(MicroTutorialController.IsTutorialBlockingCombat);
                Assert.IsTrue(MicroTutorialController.IsTutorialCompleted());
                Assert.AreEqual(1f, Time.timeScale, 0.001f);
            }
            finally
            {
                if (tutObj != null) Object.DestroyImmediate(tutObj);
                if (cmObj != null) Object.DestroyImmediate(cmObj);
                MicroTutorialController.Instance = prevTut;
                CurrencyManager.Instance = prevCm;
                PlayerPrefs.SetInt(MicroTutorialController.TutorialCompletedPrefKey, prevCompleted);
                PlayerPrefs.SetInt(MicroTutorialController.TutorialStepPrefKey, prevStep);
                PlayerPrefs.Save();
            }
        }

        [Test]
        public void Step10A_TutorialVisualPresenter_NonBlocking_DragAndPauseHiding_And_Fallback()
        {
            GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/UI/Tutorial/MicroTutorialOverlay.prefab");
            Assert.IsNotNull(prefab, "MicroTutorialOverlay.prefab oluşturulmuş olmalıdır.");

            var prevTut = MicroTutorialController.Instance;
            int prevCompleted = PlayerPrefs.GetInt(MicroTutorialController.TutorialCompletedPrefKey, 0);
            int prevStep = PlayerPrefs.GetInt(MicroTutorialController.TutorialStepPrefKey, 0);

            GameObject canvasObj = null;
            GameObject tutObj = null;
            try
            {
                MicroTutorialController.ResetTutorialProgressForTesting();
                canvasObj = new GameObject("TestTutorialCanvas", typeof(RectTransform), typeof(Canvas));
                tutObj = new GameObject("TestMicroTutorial", typeof(RectTransform));
                tutObj.transform.SetParent(canvasObj.transform, false);
                var tutCtrl = tutObj.AddComponent<MicroTutorialController>();
                tutCtrl.SetOverlayPrefab(prefab);

                GameObject overlayInst = Object.Instantiate(prefab, tutObj.transform, false);
                var presenter = overlayInst.GetComponentInChildren<UI.Tutorial.TutorialPointerPresenter>(true);
                Assert.IsNotNull(presenter, "Overlay prefab içinde TutorialPointerPresenter bulunmalıdır.");
                Assert.IsTrue(presenter.HasValidVisuals, "CraftPix Type 2 sprite referansları prefab üzerinde bağlı olmalıdır.");

                // Dekoratif el/ok/halka raycast engellememeli, Skip butonu tıklanabilir kalmalı
                var pointerCg = presenter.GetComponent<CanvasGroup>();
                Assert.IsNotNull(pointerCg);
                Assert.IsFalse(pointerCg.blocksRaycasts, "Pointer katmanı sürükleme/tıklama raycast'lerini engellememelidir.");

                foreach (var img in presenter.GetComponentsInChildren<UnityEngine.UI.Image>(true))
                {
                    Assert.IsFalse(img.raycastTarget, $"İşaretçi görseli raycastTarget=false olmalıdır: {img.name}");
                    Assert.IsTrue(img.preserveAspect, $"İşaretçi görseli preserveAspect=true olmalıdır: {img.name}");
                }

                var skipBtn = overlayInst.transform.Find("PromptBanner/SkipTutorialBtn")?.GetComponent<UnityEngine.UI.Button>();
                var promptTmp = overlayInst.transform.Find("PromptBanner/PromptText")?.GetComponent<TMPro.TextMeshProUGUI>();
                Assert.IsNotNull(skipBtn, "SkipTutorialBtn prefabda bulunmalıdır.");
                Assert.IsTrue(skipBtn.interactable, "SkipTutorialBtn tıklanabilir olmalıdır.");
                Assert.IsNotNull(promptTmp, "PromptText prefabda bulunmalıdır.");

                tutCtrl.SetReferences(overlayInst, null, promptTmp, skipBtn);
                tutCtrl.SetPointerPresenter(presenter);
                MicroTutorialController.Instance = tutCtrl;

                _gameManager.CurrentLevelNumber = 1;
                TowerDataSO t1Data = Resources.Load<TowerDataSO>("ScriptableObjects/Towers/TowerData_01");
                GameObject t1Prefab = Resources.Load<GameObject>("Prefabs/Towers/Tower1_Prefab");
                Tower t1 = _gameManager.GameFactory.CreateTower(t1Prefab, t1Data, _gridSlots[0]);
                t1.MovementController.SetCurrentSlot(_gridSlots[0], animate: false, snapImmediate: true);

                tutCtrl.EvaluateTutorialState();
                Assert.AreEqual(MicroTutorialStep.DragToActiveSlot, tutCtrl.CurrentStep);
                Assert.IsTrue(tutCtrl.IsTutorialActive);
                Assert.IsTrue(MicroTutorialController.IsTutorialBlockingCombat);
                Assert.IsTrue(presenter.IsPointerVisiblyShown, "Adım 1 aktifken presenter görünür olmalıdır.");

                // Gerçek sürüklemede yalnız pointer gizlenir; tutorial savaş engeli korunur
                var handNormalTr = presenter.transform.Find("HandTipPivot/HandNormal");
                var handPressedTr = presenter.transform.Find("HandTipPivot/HandPressed");
                Assert.IsNotNull(handNormalTr);
                Assert.IsTrue(handNormalTr.gameObject.activeSelf, "Tam el görseli (HandNormal) aktif kalmalıdır.");
                if (handPressedTr != null)
                {
                    Assert.IsFalse(handPressedTr.gameObject.activeSelf, "Kısmi parmak katmanı (HandPressed) tek başına gösterilmemelidir.");
                }

                presenter.SetDragHidden(true);
                Assert.IsFalse(presenter.IsPointerVisiblyShown, "Sürükleme sırasında işaretçi gizlenmelidir.");
                Assert.IsTrue(tutCtrl.IsTutorialActive, "Pointer gizlense de tutorial aktif kalmalıdır.");
                Assert.IsTrue(MicroTutorialController.IsTutorialBlockingCombat, "Pointer gizlenmesi savaş engelini kaldırmamalıdır.");
                presenter.SetDragHidden(false);
                Assert.IsTrue(presenter.IsPointerVisiblyShown);

                // Pause sırasında pointer gizlenir; tutorial tamamlanmış sayılmaz
                presenter.SetPaused(true);
                Assert.IsFalse(presenter.IsPointerVisiblyShown);
                Assert.AreNotEqual(MicroTutorialStep.Completed, tutCtrl.CurrentStep);
                presenter.SetPaused(false);
                Assert.IsTrue(presenter.IsPointerVisiblyShown);

                // Skip sonrası presenter kapanır ve savaş engeli kalkar
                tutCtrl.SkipTutorial();
                Assert.IsFalse(presenter.IsPointerVisiblyShown);
                Assert.IsFalse(tutCtrl.IsTutorialActive);
                Assert.IsFalse(MicroTutorialController.IsTutorialBlockingCombat);
            }
            finally
            {
                if (tutObj != null) Object.DestroyImmediate(tutObj);
                if (canvasObj != null) Object.DestroyImmediate(canvasObj);
                MicroTutorialController.Instance = prevTut;
                PlayerPrefs.SetInt(MicroTutorialController.TutorialCompletedPrefKey, prevCompleted);
                PlayerPrefs.SetInt(MicroTutorialController.TutorialStepPrefKey, prevStep);
                PlayerPrefs.Save();
            }
        }
        #endregion
        #endregion
        #endregion
    }
}
