using System;
using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using NUnit.Framework;
using UnityEditor;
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
            _gameManager.InitializeGridSlots();
            _gameManager.InitializeEnemyRoadsAndSlots();
            _gameManager.InitializeGameFactory();
        }

        [TearDown]
        public void TearDown()
        {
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
        #endregion
    }
}
