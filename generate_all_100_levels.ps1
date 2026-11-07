# ==============================================================================
# MERGE SHOOTER CARTOON - 100 LEVEL OTOMATİK OYUNA AKTARMA ARACI
# Bu script LEVELS_100_MASTER_DATA.json dosyasını okuyarak 100 level'ın tamamının
# GameplayData ScriptableObject (.asset) ve .meta dosyalarını Unity içine üretir.
# ==============================================================================

$monsterPrefabs = @{
    1 = @{ FileID = "7244748319408314316"; GUID = "39fd4793ec1f249629e31d5353b50aed"; DataGUID = "561e0117c333c4d8f8a39cb653ec08ee" }
    2 = @{ FileID = "6589054482418811752"; GUID = "22bd31ba91b5f4c4a818aa7ebe7c31d0"; DataGUID = "f3693864df9134e14b47da9d2931adb6" }
    3 = @{ FileID = "4022264194776235125"; GUID = "90472cc12eaac480aa6a858873cfcbd4"; DataGUID = "af29393f296074cd68d6246c389c1631" }
    4 = @{ FileID = "3180205244803354219"; GUID = "1c47b8173bcfc4f378d9b1a409e4914c"; DataGUID = "0c4c8c45d52494967b752c7d8a9d8838" }
    5 = @{ FileID = "1135673954412459173"; GUID = "6c752f34dc6474daeb5b0a16b49b6310"; DataGUID = "ce4f9723d7564454ca9d30aea6b992ad" }
    6 = @{ FileID = "1082934683870436695"; GUID = "1da725b17f64744f1961f304b7263256"; DataGUID = "7b7227af5ec0f47c3bdc927b690a75c2" }
    7 = @{ FileID = "6623771646986432606"; GUID = "6d40bc4e1c6664f78b2bdb4c30c8c1cf"; DataGUID = "5e7a22379987d484dbbb6b60271833d9" }
    8 = @{ FileID = "3053916314524868858"; GUID = "15d9641cc30e249b29c3deb7b8c03580"; DataGUID = "45bb599f6c9be41cab07641f4038c3c8" }
    9 = @{ FileID = "5527412627758744945"; GUID = "de23c17cd76884c519ffc23aa2792e60"; DataGUID = "0822c320bfb4b4e8db622494786106c2" }
    10 = @{ FileID = "2201798313657235078"; GUID = "a81c094233da8496585726e20f449b93"; DataGUID = "5f7f290ac76814abdb2fc2fa78d245df" }
}

$towerPrefabs = @{
    1 = @{ FileID = "5788786023262044159"; GUID = "ce6743d5c646f4454a77e14a04dd7d79"; DataGUID = "53bc3c182237f47f8bf1bcfc56bea78f" }
    2 = @{ FileID = "5217012887295852529"; GUID = "7933f731b712a4dcb975b5560a73fac7"; DataGUID = "56bb0fc490c2549009b6ec02820a4ec8" }
    3 = @{ FileID = "4789195546847896180"; GUID = "48bfcf4c9ab1140348feb63857572c23"; DataGUID = "185f0fdb8f266444bbd0b0edc4a4a914" }
    4 = @{ FileID = "1123995296444400599"; GUID = "39d5ff9bfbac04b169c4515c5a8f605c"; DataGUID = "3abd5521fef1d4027b8739fa4ec33191" }
    5 = @{ FileID = "8605663184621961724"; GUID = "e9851bcb8a1bb4a599c4842febacd0b3"; DataGUID = "73230170a093241c5a18ebd1c663eda4" }
    6 = @{ FileID = "8223650730238914897"; GUID = "1297c8c8d12124ee1ab61e976d3d06ff"; DataGUID = "cd68d92cfbf4b4452a25ae359f889ab3" }
    7 = @{ FileID = "528708853761404192"; GUID = "d279d86ab2c4d42738d6a96407644eee"; DataGUID = "3f767f30422d74df39c70a12eec14432" }
    8 = @{ FileID = "2049784649662755491"; GUID = "02a2c272df5104c85b2ecca3c0bd3062"; DataGUID = "96327f821eae249929592d0bb22cdb05" }
    9 = @{ FileID = "8081770302068211265"; GUID = "c18c9b74b158141b7ae66f4d65df4f73"; DataGUID = "c503680b37f2c44669898d67cfcced01" }
    10 = @{ FileID = "7003846711221933163"; GUID = "ae6a5434ee7d440d4ac6f3b0f2378397"; DataGUID = "7636481dcd0f248118962a4bc8be7141" }
}

$jsonPath = "LEVELS_100_MASTER_DATA.json"
if (-not (Test-Path $jsonPath)) {
    Write-Error "HATA: LEVELS_100_MASTER_DATA.json dosyası bulunamadı!"
    exit 1
}

$jsonContent = Get-Content $jsonPath -Raw | ConvertFrom-Json
$levelsDir = "Assets/Resources/ScriptableObjects/Levels"
if (-not (Test-Path $levelsDir)) {
    New-Item -ItemType Directory -Path $levelsDir -Force | Out-Null
}

$createdCount = 0

foreach ($lvl in $jsonContent.levels) {
    $num = "{0:D2}" -f $lvl.level
    $filePath = "$levelsDir/GameplayData_Level$num.asset"
    
    $defTowerTier = if ($lvl.towers.Count -gt 0) { $lvl.towers[0].tier } else { 1 }
    $defMonsterTier = if ($lvl.enemies.Count -gt 0) { $lvl.enemies[0].monsterTier } else { 1 }
    
    $defTP = $towerPrefabs[$defTowerTier]
    $defEP = $monsterPrefabs[$defMonsterTier]
    
    $sb = [System.Text.StringBuilder]::new()
    $sb.AppendLine("%YAML 1.1") | Out-Null
    $sb.AppendLine("%TAG !u! tag:unity3d.com,2011:") | Out-Null
    $sb.AppendLine("--- !u!114 &11400000") | Out-Null
    $sb.AppendLine("MonoBehaviour:") | Out-Null
    $sb.AppendLine("  m_ObjectHideFlags: 0") | Out-Null
    $sb.AppendLine("  m_CorrespondingSourceObject: {fileID: 0}") | Out-Null
    $sb.AppendLine("  m_PrefabInstance: {fileID: 0}") | Out-Null
    $sb.AppendLine("  m_PrefabAsset: {fileID: 0}") | Out-Null
    $sb.AppendLine("  m_GameObject: {fileID: 0}") | Out-Null
    $sb.AppendLine("  m_Enabled: 1") | Out-Null
    $sb.AppendLine("  m_EditorHideFlags: 0") | Out-Null
    $sb.AppendLine("  m_Script: {fileID: 11500000, guid: 301a68263b17b4694ae8639e38ea2c93, type: 3}") | Out-Null
    $sb.AppendLine("  m_Name: GameplayData_Level$num") | Out-Null
    $sb.AppendLine("  m_EditorClassIdentifier: Assembly-CSharp::Game.Data.GameplayData") | Out-Null
    $sb.AppendLine("  gameplayId: $($lvl.gameplayId)") | Out-Null
    $sb.AppendLine("  towerCount: $($lvl.towers.Count)") | Out-Null
    $sb.AppendLine("  enemyCount: $($lvl.enemies.Count)") | Out-Null
    $sb.AppendLine("  defaultTowerPrefab: {fileID: $($defTP.FileID), guid: $($defTP.GUID), type: 3}") | Out-Null
    $sb.AppendLine("  defaultTowerDataSO: {fileID: 11400000, guid: $($defTP.DataGUID), type: 2}") | Out-Null
    $sb.AppendLine("  defaultEnemyPrefab: {fileID: $($defEP.FileID), guid: $($defEP.GUID), type: 3}") | Out-Null
    $sb.AppendLine("  defaultEnemyDataSO: {fileID: 11400000, guid: $($defEP.DataGUID), type: 2}") | Out-Null
    $sb.AppendLine("  towerSpawnPositions:") | Out-Null
    $sb.AppendLine("  - {x: -3, y: 0, z: -1}") | Out-Null
    $sb.AppendLine("  enemySpawnPositions:") | Out-Null
    $sb.AppendLine("  - {x: 0, y: 0, z: 12}") | Out-Null
    $sb.AppendLine("  - {x: -2.5, y: 0, z: 12}") | Out-Null
    $sb.AppendLine("  - {x: 2.5, y: 0, z: 12}") | Out-Null
    
    # Towers
    $sb.AppendLine("  towers:") | Out-Null
    for ($i = 0; $i -lt $lvl.towers.Count; $i++) {
        $tTier = $lvl.towers[$i].tier
        $tp = $towerPrefabs[$tTier]
        $sb.AppendLine("  - prefab: {fileID: $($tp.FileID), guid: $($tp.GUID), type: 3}") | Out-Null
        $sb.AppendLine("    dataSO: {fileID: 11400000, guid: $($tp.DataGUID), type: 2}") | Out-Null
        $sb.AppendLine("    position: {x: 0, y: 0, z: 0}") | Out-Null
        $sb.AppendLine("    gridSlotIndex: $i") | Out-Null
    }
    
    # Enemies
    $sb.AppendLine("  enemies:") | Out-Null
    foreach ($en in $lvl.enemies) {
        $ep = $monsterPrefabs[$en.monsterTier]
        $sb.AppendLine("  - prefab: {fileID: $($ep.FileID), guid: $($ep.GUID), type: 3}") | Out-Null
        $sb.AppendLine("    dataSO: {fileID: 11400000, guid: $($ep.DataGUID), type: 2}") | Out-Null
        $sb.AppendLine("    spawnPosition: {x: 0, y: 0, z: 12}") | Out-Null
        $sb.AppendLine("    spawnRotationEuler: {x: 0, y: 0, z: 0}") | Out-Null
        $sb.AppendLine("    spawnDelay: $($en.spawnDelay)") | Out-Null
    }
    
    [System.IO.File]::WriteAllText($filePath, $sb.ToString())
    
    # Meta file
    $metaPath = "$filePath.meta"
    if (-not (Test-Path $metaPath)) {
        $guidBytes = [System.Security.Cryptography.MD5]::Create().ComputeHash([System.Text.Encoding]::UTF8.GetBytes("GameplayData_Level$num"))
        $guidStr = [System.BitConverter]::ToString($guidBytes).Replace("-", "").ToLower()
        $metaContent = @"
fileFormatVersion: 2
guid: $guidStr
MonoImporter:
  externalObjects: {}
  serializedVersion: 2
  defaultReferences: []
  executionOrder: 0
  icon: {instanceID: 0}
  userData: 
  assetBundleName: 
  assetBundleVariant: 
"@
        [System.IO.File]::WriteAllText($metaPath, $metaContent)
    }
    $createdCount++
}

# 100 Seviyenin tamamını LevelDatabase.asset içerisine bağla
$dbSb = [System.Text.StringBuilder]::new()
$dbSb.AppendLine("%YAML 1.1") | Out-Null
$dbSb.AppendLine("%TAG !u! tag:unity3d.com,2011:") | Out-Null
$dbSb.AppendLine("--- !u!114 &11400000") | Out-Null
$dbSb.AppendLine("MonoBehaviour:") | Out-Null
$dbSb.AppendLine("  m_ObjectHideFlags: 0") | Out-Null
$dbSb.AppendLine("  m_CorrespondingSourceObject: {fileID: 0}") | Out-Null
$dbSb.AppendLine("  m_PrefabInstance: {fileID: 0}") | Out-Null
$dbSb.AppendLine("  m_PrefabAsset: {fileID: 0}") | Out-Null
$dbSb.AppendLine("  m_GameObject: {fileID: 0}") | Out-Null
$dbSb.AppendLine("  m_Enabled: 1") | Out-Null
$dbSb.AppendLine("  m_EditorHideFlags: 0") | Out-Null
$dbSb.AppendLine("  m_Script: {fileID: 11500000, guid: a7719339885853c4b1110fb8117e5054, type: 3}") | Out-Null
$dbSb.AppendLine("  m_Name: LevelDatabase") | Out-Null
$dbSb.AppendLine("  m_EditorClassIdentifier: Assembly-CSharp::Game.Data.LevelDatabaseSO") | Out-Null
$dbSb.AppendLine("  levels:") | Out-Null

for ($l = 1; $l -le 100; $l++) {
    $num = "{0:D2}" -f $l
    $lMeta = Get-Content "$levelsDir/GameplayData_Level$num.asset.meta" -Raw
    if ($lMeta -match 'guid:\s*([0-9a-fA-F]+)') {
        $dbSb.AppendLine("  - {fileID: 11400000, guid: $($matches[1]), type: 2}") | Out-Null
    }
}

$dbPath = "Assets/Resources/ScriptableObjects/LevelDatabase.asset"
[System.IO.File]::WriteAllText($dbPath, $dbSb.ToString())
Write-Output "LevelDatabase.asset 100 seviye ile güncellendi!"

Write-Output "BAŞARILI: $createdCount adet Seviye (Level 01 - Level 100) ScriptableObject'i ve LevelDatabase $levelsDir klasörüne üretildi!"

