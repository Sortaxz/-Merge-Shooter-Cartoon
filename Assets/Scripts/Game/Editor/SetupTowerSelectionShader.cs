using UnityEngine;
using UnityEditor;
using System;
using System.IO;
using System.Reflection;
using System.Collections;
using System.Collections.Generic;

namespace Game.Editor
{
    public static class SetupTowerSelectionShader
    {
        [MenuItem("Tools/Generate Tower Selection Shader Graph")]
        public static void Generate()
        {
            try
            {
                string hlslPath = "Assets/Shaders/TowerSelectionEffect.hlsl";
                string shaderGraphPath = "Assets/Shaders/TowerSelectionEffect.shadergraph";
                string materialPath = "Assets/Materials/TowerSelectionMaterial.mat";

                // 1. Create the HLSL file with hollow sprite silhouette outline effect
                string hlslCode = @"#ifndef TOWER_SELECTION_EFFECT_INCLUDED
#define TOWER_SELECTION_EFFECT_INCLUDED

void TowerSelectionRing_float(
    UnityTexture2D MainTex,
    float2 UV,
    float Time,
    float4 BaseColor,
    float4 RimColor,
    float4 CoreColor,
    float PulseSpeed,
    float PulseIntensity,
    float RotationSpeed,
    float RingRadius,
    float RingThickness,
    float Softness,
    out float3 OutColor,
    out float OutAlpha)
{
    // 1. Gözü yormayan yumuşak ve pürüzsüz nabız animasyonu
    float pulse = 1.0 + sin(Time * PulseSpeed) * PulseIntensity;

    // 2. Kule görselinin merkez pikselini örnekle
    float4 centerCol = MainTex.Sample(MainTex.samplerstate, UV);
    float centerAlpha = centerCol.a;

    // 3. Piksel ölçekli çoklu yön örneklemesi (texel size)
    float2 texel = MainTex.texelSize.xy;
    if (texel.x <= 0.0 || texel.y <= 0.0)
    {
        texel = float2(1.0 / 130.0, 1.0 / 163.0);
    }
    float2 offset = texel * max(1.5, RingThickness * 120.0) * pulse;

    // 4. Kule silüetinin kenarını tespit etmek için 16 radyal yönde örnekleme
    float maxNeighborAlpha = 0.0;
    const int SAMPLES = 16;
    const float TWO_PI = 6.28318530718;

    [unroll]
    for (int i = 0; i < SAMPLES; i++)
    {
        float angle = float(i) * (TWO_PI / 16.0);
        float2 dir = float2(cos(angle), sin(angle)) * offset;
        float sampleAlpha = MainTex.Sample(MainTex.samplerstate, UV + dir).a;
        maxNeighborAlpha = max(maxNeighborAlpha, sampleAlpha);
    }

    // 5. Silüet Dış Hat (Outline Border) Hesaplaması:
    // - Kulenin dış kenarı (komşularda kule pikseli var, merkezde yok/az): border = 1.0
    // - Kulenin gövdesi içi: KESİNLİKLE BOŞ (alpha = 0). Kulenin görselini ASLA kapatmaz.
    // - Kulenin dışı (uzak alan): ŞEFFAF (alpha = 0). Asla kare/kutu arka plan oluşturmaz.
    float border = saturate(maxNeighborAlpha - centerAlpha * 1.5);

    // Kule içi maskesi: merkez piksel doluysa iç kısmı tamamen boşalt (hollow interior)
    float interiorFade = 1.0 - smoothstep(0.12, 0.45, centerAlpha);
    float outlineAlpha = border * interiorFade;

    // Kenar yumuşatma (antialiasing)
    float softEdge = smoothstep(0.01, max(0.03, Softness * 2.0), outlineAlpha);

    // Renk ve opaklık ScriptableObject verisinden gelir:
    // BaseColor.rgb = ScriptableObject kule seçim rengi
    // BaseColor.a = ScriptableObject kule seçim opaklığı (outlineOpacity)
    float3 finalColor = lerp(BaseColor.rgb, RimColor.rgb, border * 0.4);
    float finalAlpha = softEdge * BaseColor.a;

    OutColor = finalColor;
    OutAlpha = finalAlpha;
}

#endif
";
                File.WriteAllText(hlslPath, hlslCode);
                AssetDatabase.ImportAsset(hlslPath, ImportAssetOptions.ForceUpdate);

                // 2. Build Shader Graph
                var graphDataType = Type.GetType("UnityEditor.ShaderGraph.GraphData, Unity.ShaderGraph.Editor");
                var graph = Activator.CreateInstance(graphDataType);
                var addContexts = graphDataType.GetMethod("AddContexts", BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance);
                addContexts.Invoke(graph, null);

                var targetType = Type.GetType("UnityEditor.Rendering.BuiltIn.ShaderGraph.BuiltInTarget, Unity.ShaderGraph.Editor");
                var subTargetType = Type.GetType("UnityEditor.Rendering.BuiltIn.ShaderGraph.BuiltInUnlitSubTarget, Unity.ShaderGraph.Editor");

                var target = Activator.CreateInstance(targetType);
                var trySetActive = targetType.GetMethod("TrySetActiveSubTarget", BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance);
                trySetActive.Invoke(target, new object[] { subTargetType });

                // Set Transparent surface type, Alpha blending mode and ZWrite Off
                var surfaceProp = targetType.GetProperty("surfaceType", BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance);
                if (surfaceProp != null)
                {
                    var surfTypeEnum = surfaceProp.PropertyType;
                    surfaceProp.SetValue(target, Enum.Parse(surfTypeEnum, "Transparent"), null);
                }
                var alphaModeProp = targetType.GetProperty("alphaMode", BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance);
                if (alphaModeProp != null)
                {
                    var alphaModeEnum = alphaModeProp.PropertyType;
                    alphaModeProp.SetValue(target, Enum.Parse(alphaModeEnum, "Alpha"), null);
                }
                var zWriteProp = targetType.GetProperty("zWriteControl", BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance);
                if (zWriteProp != null)
                {
                    var zwEnum = zWriteProp.PropertyType;
                    zWriteProp.SetValue(target, Enum.Parse(zwEnum, "ForceDisabled"), null);
                }

                var targetBaseType = Type.GetType("UnityEditor.ShaderGraph.Target, Unity.ShaderGraph.Editor");
                var targetsArray = Array.CreateInstance(targetBaseType, 1);
                targetsArray.SetValue(target, 0);

                var blockDescType = Type.GetType("UnityEditor.ShaderGraph.BlockFieldDescriptor, Unity.ShaderGraph.Editor");
                var blockFieldsType = Type.GetType("UnityEditor.ShaderGraph.BlockFields+SurfaceDescription, Unity.ShaderGraph.Editor");

                var baseColorField = blockFieldsType.GetField("BaseColor", BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Static).GetValue(null);
                var alphaField = blockFieldsType.GetField("Alpha", BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Static).GetValue(null);

                var blockDescriptors = Array.CreateInstance(blockDescType, 2);
                blockDescriptors.SetValue(baseColorField, 0);
                blockDescriptors.SetValue(alphaField, 1);

                var initOutputs = graphDataType.GetMethod("InitializeOutputs", new Type[] { targetsArray.GetType(), blockDescriptors.GetType() });
                initOutputs.Invoke(graph, new object[] { targetsArray, blockDescriptors });

                var catType = Type.GetType("UnityEditor.ShaderGraph.CategoryData, Unity.ShaderGraph.Editor");
                var defCatMethod = catType.GetMethod("DefaultCategory", BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Static);
                var defCat = defCatMethod.Invoke(null, new object[] { null });

                var addCat = graphDataType.GetMethod("AddCategory", new Type[] { catType });
                addCat.Invoke(graph, new object[] { defCat });

                var pathField = graphDataType.GetField("m_Path", BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance);
                if (pathField != null)
                {
                    pathField.SetValue(graph, "Custom");
                }

                // Create CustomFunctionNode
                var cfnType = Type.GetType("UnityEditor.ShaderGraph.CustomFunctionNode, Unity.ShaderGraph.Editor");
                var cfn = Activator.CreateInstance(cfnType);

                string hlslGuid = AssetDatabase.AssetPathToGUID(hlslPath);
                cfnType.GetField("m_FunctionName", BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance).SetValue(cfn, "TowerSelectionRing");
                cfnType.GetField("m_FunctionSource", BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance).SetValue(cfn, hlslGuid);

                // Add Slots to CustomFunctionNode
                var texSlotType = Type.GetType("UnityEditor.ShaderGraph.Texture2DInputMaterialSlot, Unity.ShaderGraph.Editor");
                var v1SlotType = Type.GetType("UnityEditor.ShaderGraph.Vector1MaterialSlot, Unity.ShaderGraph.Editor");
                var v2SlotType = Type.GetType("UnityEditor.ShaderGraph.Vector2MaterialSlot, Unity.ShaderGraph.Editor");
                var v4SlotType = Type.GetType("UnityEditor.ShaderGraph.Vector4MaterialSlot, Unity.ShaderGraph.Editor");
                var colorRgbSlotType = Type.GetType("UnityEditor.ShaderGraph.ColorRGBMaterialSlot, Unity.ShaderGraph.Editor");
                var matSlotBaseType = Type.GetType("UnityEditor.ShaderGraph.MaterialSlot, Unity.ShaderGraph.Editor");

                var slotTypeEnumType = v1SlotType.GetProperty("slotType").PropertyType;
                object inSlot = Enum.Parse(slotTypeEnumType, "Input");
                object outSlot = Enum.Parse(slotTypeEnumType, "Output");

                var addSlotMethod = cfnType.GetMethod("AddSlot", BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance);

                Func<Type, int, string, object, object> makeSlot = (type, id, name, slotKind) =>
                {
                    var s = Activator.CreateInstance(type, true);
                    matSlotBaseType.GetField("m_Id", BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance).SetValue(s, id);
                    matSlotBaseType.GetField("m_DisplayName", BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance).SetValue(s, name);
                    matSlotBaseType.GetField("m_ShaderOutputName", BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance).SetValue(s, name);
                    matSlotBaseType.GetField("m_SlotType", BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance).SetValue(s, slotKind);
                    return s;
                };

                // Input slots
                addSlotMethod.Invoke(cfn, new object[] { makeSlot(texSlotType, 0, "MainTex", inSlot), true });
                addSlotMethod.Invoke(cfn, new object[] { makeSlot(v2SlotType, 1, "UV", inSlot), true });
                addSlotMethod.Invoke(cfn, new object[] { makeSlot(v1SlotType, 2, "Time", inSlot), true });
                addSlotMethod.Invoke(cfn, new object[] { makeSlot(v4SlotType, 3, "BaseColor", inSlot), true });
                addSlotMethod.Invoke(cfn, new object[] { makeSlot(v4SlotType, 4, "RimColor", inSlot), true });
                addSlotMethod.Invoke(cfn, new object[] { makeSlot(v4SlotType, 5, "CoreColor", inSlot), true });
                addSlotMethod.Invoke(cfn, new object[] { makeSlot(v1SlotType, 6, "PulseSpeed", inSlot), true });
                addSlotMethod.Invoke(cfn, new object[] { makeSlot(v1SlotType, 7, "PulseIntensity", inSlot), true });
                addSlotMethod.Invoke(cfn, new object[] { makeSlot(v1SlotType, 8, "RotationSpeed", inSlot), true });
                addSlotMethod.Invoke(cfn, new object[] { makeSlot(v1SlotType, 9, "RingRadius", inSlot), true });
                addSlotMethod.Invoke(cfn, new object[] { makeSlot(v1SlotType, 10, "RingThickness", inSlot), true });
                addSlotMethod.Invoke(cfn, new object[] { makeSlot(v1SlotType, 11, "Softness", inSlot), true });

                // Output slots
                addSlotMethod.Invoke(cfn, new object[] { makeSlot(colorRgbSlotType, 12, "OutColor", outSlot), true });
                addSlotMethod.Invoke(cfn, new object[] { makeSlot(v1SlotType, 13, "OutAlpha", outSlot), true });

                var addNodeMethod = graphDataType.GetMethod("AddNodeNoValidate", BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance);
                addNodeMethod.Invoke(graph, new object[] { cfn });

                // Add UVNode
                var uvNodeType = Type.GetType("UnityEditor.ShaderGraph.UVNode, Unity.ShaderGraph.Editor");
                var uvNode = Activator.CreateInstance(uvNodeType);
                addNodeMethod.Invoke(graph, new object[] { uvNode });

                // Add TimeNode
                var timeNodeType = Type.GetType("UnityEditor.ShaderGraph.TimeNode, Unity.ShaderGraph.Editor");
                var timeNode = Activator.CreateInstance(timeNodeType);
                addNodeMethod.Invoke(graph, new object[] { timeNode });

                // Setup SlotReference & Connect
                var slotRefType = Type.GetType("UnityEditor.Graphing.SlotReference, Unity.ShaderGraph.Editor");
                var connectMethod = graphDataType.GetMethod("Connect", BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance);

                // Connect UVNode -> cfn (slot 1)
                var uvSlotRef = Activator.CreateInstance(slotRefType, new object[] { uvNode, 0 });
                var cfnUvSlotRef = Activator.CreateInstance(slotRefType, new object[] { cfn, 1 });
                connectMethod.Invoke(graph, new object[] { uvSlotRef, cfnUvSlotRef });

                // Connect TimeNode (Time slot 0) -> cfn (slot 2)
                var timeSlotRef = Activator.CreateInstance(slotRefType, new object[] { timeNode, 0 });
                var cfnTimeSlotRef = Activator.CreateInstance(slotRefType, new object[] { cfn, 2 });
                connectMethod.Invoke(graph, new object[] { timeSlotRef, cfnTimeSlotRef });

                // Exposed Shader Properties setup
                MethodInfo addGraphInputMethod = null;
                foreach (var m in graphDataType.GetMethods(BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance))
                {
                    if (m.Name == "AddGraphInput" && m.GetParameters().Length == 2)
                    {
                        addGraphInputMethod = m;
                        break;
                    }
                }
                if (addGraphInputMethod == null)
                    addGraphInputMethod = graphDataType.GetMethod("AddGraphInputNoSanitization", BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance);

                MethodInfo insertIntoCatMethod = null;
                foreach (var m in catType.GetMethods(BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance))
                {
                    if (m.Name == "InsertItemIntoCategory")
                    {
                        insertIntoCatMethod = m;
                        break;
                    }
                }
                var propNodeType = Type.GetType("UnityEditor.ShaderGraph.PropertyNode, Unity.ShaderGraph.Editor");
                var propPropertyProp = propNodeType.GetProperty("property", BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance);

                var texPropType = Type.GetType("UnityEditor.ShaderGraph.Internal.Texture2DShaderProperty, Unity.ShaderGraph.Editor");
                var colorPropType = Type.GetType("UnityEditor.ShaderGraph.Internal.ColorShaderProperty, Unity.ShaderGraph.Editor");
                var vector1PropType = Type.GetType("UnityEditor.ShaderGraph.Internal.Vector1ShaderProperty, Unity.ShaderGraph.Editor");

                Action<object, string, string> setPropNames = (prop, dispName, refName) =>
                {
                    var pType = prop.GetType();
                    pType.GetProperty("displayName", BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance)?.SetValue(prop, dispName, null);
                    var overrideProp = pType.GetProperty("overrideReferenceName", BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance);
                    if (overrideProp != null)
                    {
                        overrideProp.SetValue(prop, refName, null);
                    }
                    else
                    {
                        pType.GetField("m_OverrideReferenceName", BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance)?.SetValue(prop, refName);
                    }
                };

                Action<object, int> addPropertyAndConnect = (propObj, cfnTargetSlot) =>
                {
                    addGraphInputMethod.Invoke(graph, new object[] { propObj, -1 });
                    if (insertIntoCatMethod != null)
                        insertIntoCatMethod.Invoke(defCat, new object[] { propObj, -1 });

                    var pNode = Activator.CreateInstance(propNodeType);
                    propPropertyProp.SetValue(pNode, propObj, null);
                    addNodeMethod.Invoke(graph, new object[] { pNode });

                    var pSlotRef = Activator.CreateInstance(slotRefType, new object[] { pNode, 0 });
                    var targetSlotRef = Activator.CreateInstance(slotRefType, new object[] { cfn, cfnTargetSlot });
                    connectMethod.Invoke(graph, new object[] { pSlotRef, targetSlotRef });
                };

                // Create Properties
                // 0. MainTex (Slot 0)
                var mainTexProp = Activator.CreateInstance(texPropType, true);
                setPropNames(mainTexProp, "MainTex", "_MainTex");
                texPropType.GetProperty("generatePropertyBlock", BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance)?.SetValue(mainTexProp, true, null);
                addPropertyAndConnect(mainTexProp, 0);

                // 1. BaseColor (Slot 3)
                var baseColorProp = Activator.CreateInstance(colorPropType, true);
                setPropNames(baseColorProp, "Base Color", "_BaseColor");
                colorPropType.GetProperty("value").SetValue(baseColorProp, new Color(0.22f, 0.95f, 0.75f, 0.95f), null);
                addPropertyAndConnect(baseColorProp, 3);

                // 2. RimColor (Slot 4)
                var rimColorProp = Activator.CreateInstance(colorPropType, true);
                setPropNames(rimColorProp, "Rim Color", "_RimColor");
                colorPropType.GetProperty("value").SetValue(rimColorProp, new Color(0.70f, 0.98f, 1.00f, 0.95f), null);
                addPropertyAndConnect(rimColorProp, 4);

                // 3. CoreColor (Slot 5)
                var coreColorProp = Activator.CreateInstance(colorPropType, true);
                setPropNames(coreColorProp, "Core Color", "_CoreColor");
                colorPropType.GetProperty("value").SetValue(coreColorProp, new Color(0.08f, 0.45f, 0.60f, 0.35f), null);
                addPropertyAndConnect(coreColorProp, 5);

                // 4. PulseSpeed (Slot 6)
                var pulseSpeedProp = Activator.CreateInstance(vector1PropType, true);
                setPropNames(pulseSpeedProp, "Pulse Speed", "_PulseSpeed");
                vector1PropType.GetProperty("value").SetValue(pulseSpeedProp, 1.8f, null);
                addPropertyAndConnect(pulseSpeedProp, 6);

                // 5. PulseIntensity (Slot 7)
                var pulseIntProp = Activator.CreateInstance(vector1PropType, true);
                setPropNames(pulseIntProp, "Pulse Intensity", "_PulseIntensity");
                vector1PropType.GetProperty("value").SetValue(pulseIntProp, 0.15f, null);
                addPropertyAndConnect(pulseIntProp, 7);

                // 6. RotationSpeed (Slot 8)
                var rotSpeedProp = Activator.CreateInstance(vector1PropType, true);
                setPropNames(rotSpeedProp, "Rotation Speed", "_RotationSpeed");
                vector1PropType.GetProperty("value").SetValue(rotSpeedProp, 0.6f, null);
                addPropertyAndConnect(rotSpeedProp, 8);

                // 7. RingRadius (Slot 9)
                var radiusProp = Activator.CreateInstance(vector1PropType, true);
                setPropNames(radiusProp, "Ring Radius", "_RingRadius");
                vector1PropType.GetProperty("value").SetValue(radiusProp, 0.42f, null);
                addPropertyAndConnect(radiusProp, 9);

                // 8. RingThickness (Slot 10)
                var thickProp = Activator.CreateInstance(vector1PropType, true);
                setPropNames(thickProp, "Ring Thickness", "_RingThickness");
                vector1PropType.GetProperty("value").SetValue(thickProp, 0.03f, null);
                addPropertyAndConnect(thickProp, 10);

                // 9. Softness (Slot 11)
                var softProp = Activator.CreateInstance(vector1PropType, true);
                setPropNames(softProp, "Softness", "_Softness");
                vector1PropType.GetProperty("value").SetValue(softProp, 0.04f, null);
                addPropertyAndConnect(softProp, 11);

                // Connect cfn OutColor (slot 12) -> BaseColor block node
                // And cfn OutAlpha (slot 13) -> Alpha block node
                var mNodesList = (IList)graphDataType.GetField("m_Nodes", BindingFlags.NonPublic | BindingFlags.Instance).GetValue(graph);
                object baseColorBlock = null;
                object alphaBlock = null;

                foreach (var item in mNodesList)
                {
                    var valProp = item.GetType().GetProperty("value");
                    object n = valProp != null ? valProp.GetValue(item, null) : item;
                    if (n == null) continue;

                    string descriptor = n.GetType().GetProperty("descriptor")?.GetValue(n, null)?.ToString()
                        ?? n.GetType().GetField("m_SerializedDescriptor", BindingFlags.NonPublic | BindingFlags.Instance)?.GetValue(n)?.ToString();
                    if (descriptor == "SurfaceDescription.BaseColor") baseColorBlock = n;
                    else if (descriptor == "SurfaceDescription.Alpha") alphaBlock = n;
                }

                if (baseColorBlock != null)
                {
                    var cfnOutColorRef = Activator.CreateInstance(slotRefType, new object[] { cfn, 12 });
                    var baseColorBlockRef = Activator.CreateInstance(slotRefType, new object[] { baseColorBlock, 0 });
                    connectMethod.Invoke(graph, new object[] { cfnOutColorRef, baseColorBlockRef });
                }

                if (alphaBlock != null)
                {
                    var cfnOutAlphaRef = Activator.CreateInstance(slotRefType, new object[] { cfn, 13 });
                    var alphaBlockRef = Activator.CreateInstance(slotRefType, new object[] { alphaBlock, 0 });
                    connectMethod.Invoke(graph, new object[] { cfnOutAlphaRef, alphaBlockRef });
                }

                // Write ShaderGraph to disk
                var fileUtilType = Type.GetType("UnityEditor.ShaderGraph.FileUtilities, Unity.ShaderGraph.Editor");
                var writeMethod = fileUtilType.GetMethod("WriteShaderGraphToDisk", BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Static);
                writeMethod.Invoke(null, new object[] { shaderGraphPath, graph });
                Debug.Log($"[SetupTowerSelectionShader] Wrote ShaderGraph: {shaderGraphPath}");

                AssetDatabase.Refresh();

                // 3. Create or update Material
                Shader selectionShader = AssetDatabase.LoadAssetAtPath<Shader>(shaderGraphPath);
                if (selectionShader == null)
                {
                    selectionShader = Shader.Find("Custom/TowerSelectionEffect");
                }

                if (selectionShader != null)
                {
                    Material mat = AssetDatabase.LoadAssetAtPath<Material>(materialPath);
                    if (mat == null)
                    {
                        mat = new Material(selectionShader);
                        AssetDatabase.CreateAsset(mat, materialPath);
                    }
                    else
                    {
                        mat.shader = selectionShader;
                        EditorUtility.SetDirty(mat);
                    }
                    string resDir = "Assets/Resources/Materials";
                    if (!Directory.Exists(resDir)) Directory.CreateDirectory(resDir);
                    string resMatPath = Path.Combine(resDir, "TowerSelectionMaterial.mat");
                    File.Copy(materialPath, resMatPath, true);
                    AssetDatabase.ImportAsset(resMatPath);

                    Debug.Log($"[SetupTowerSelectionShader] Created/Updated Material: {materialPath} and {resMatPath}");
                }

                AssetDatabase.SaveAssets();
            }
            catch (TargetInvocationException tie)
            {
                Debug.LogError($"[SetupTowerSelectionShader] Inner Exception: {tie.InnerException.GetType().Name}: {tie.InnerException.Message}\n{tie.InnerException.StackTrace}");
            }
            catch (Exception ex)
            {
                Debug.LogError($"[SetupTowerSelectionShader] Exception: {ex.GetType().Name}: {ex.Message}\n{ex.StackTrace}");
            }
        }
    }

    [InitializeOnLoad]
    public static class TowerSelectionAutoRunner
    {
        static TowerSelectionAutoRunner()
        {
            EditorApplication.delayCall += CheckAndRun;
        }

        private static void CheckAndRun()
        {
            if (File.Exists("RunShaderSetup.trigger"))
            {
                try
                {
                    File.Delete("RunShaderSetup.trigger");
                    Debug.Log("[TowerSelectionAutoRunner] Trigger detected! Generating shader and running tests...");
                    SetupTowerSelectionShader.Generate();
                    var testType = Type.GetType("Tests.MergeShooterAcceptanceTests, Assembly-CSharp-Editor");
                    if (testType != null)
                    {
                        var runMethod = testType.GetMethod("RunAllTestsFromMenu", BindingFlags.Public | BindingFlags.Static);
                        runMethod?.Invoke(null, null);
                    }
                }
                catch (Exception ex)
                {
                    Debug.LogError($"[TowerSelectionAutoRunner] Error: {ex.Message}\n{ex.StackTrace}");
                    File.WriteAllText("AutoRunLog.txt", $"Error: {ex.Message}\n{ex.StackTrace}");
                }
            }
        }
    }
}
