using System;
using System.Collections.Generic;
using System.Reflection;
using BepInEx;
using BepInEx.Logging;
using HarmonyLib;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace ToehaMosaicOff
{
    [BepInPlugin("toeha.mosaicoff", "Toeha Mosaic Off", "1.1.0")]
    public class Plugin : BaseUnityPlugin
    {
        internal static ManualLogSource L;

        private static readonly List<Renderer> mosaicRenderers = new List<Renderer>();
        private static float nextScan;
        private static int blocked;
        private static int hidden;
        private static bool loggedNames;

        private void Awake()
        {
            L = Logger;
            try
            {
                Harmony harmony = new Harmony("toeha.mosaicoff");
                Type controller = AccessTools.TypeByName("HeroineClothingController");
                if (controller == null)
                {
                    L.LogError("[MosaicOff] 找不到 HeroineClothingController");
                }
                else
                {
                    MethodInfo target = AccessTools.Method(controller, "SetActiveMosaic");
                    if (target == null)
                    {
                        L.LogError("[MosaicOff] 找不到 SetActiveMosaic");
                    }
                    else
                    {
                        harmony.Patch(
                            target,
                            new HarmonyMethod(AccessTools.Method(typeof(Plugin), "Prefix")));
                        L.LogInfo("[MosaicOff] 已挂钩 " + controller.Name + "." + target.Name);
                    }
                }
            }
            catch (Exception ex)
            {
                L.LogError("[MosaicOff] 挂钩异常: " + ex);
            }

            SceneManager.sceneLoaded += OnSceneLoaded;
            Scan();
            L.LogInfo("[MosaicOff] 初始化完成");
        }

        private static void OnSceneLoaded(Scene scene, LoadSceneMode mode)
        {
            Scan();
        }

        // 拦截 HeroineClothingController.SetActiveMosaic(bool)，永远不执行原方法，
        // 并直接把 mosaic 字段指向的物体下所有 Renderer 关掉。
        private static bool Prefix(object __instance, ref bool isActive)
        {
            if (isActive)
            {
                blocked++;
                if (blocked <= 3)
                {
                    L.LogInfo("[MosaicOff] 拦截 SetActiveMosaic(true) 第 " + blocked + " 次");
                }
            }

            if (__instance != null)
            {
                try
                {
                    FieldInfo field = __instance.GetType().GetField(
                        "mosaic",
                        BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
                    if (field != null)
                    {
                        GameObject go = field.GetValue(__instance) as GameObject;
                        if (go != null)
                        {
                            DisableFrom(go.transform);
                        }
                    }
                }
                catch (Exception ex)
                {
                    L.LogWarning("[MosaicOff] 字段处理失败: " + ex.Message);
                }
            }

            return false;
        }

        private static void DisableFrom(Transform tr)
        {
            Renderer[] renderers = tr.GetComponentsInChildren<Renderer>(true);
            for (int i = 0; i < renderers.Length; i++)
            {
                if (renderers[i] != null && !mosaicRenderers.Contains(renderers[i]))
                {
                    mosaicRenderers.Add(renderers[i]);
                }
            }
            Hide();
        }

        private static bool LooksLikeMosaic(Renderer r)
        {
            if (r == null)
            {
                return false;
            }

            if (r.name.IndexOf("Mosaic", StringComparison.OrdinalIgnoreCase) >= 0)
            {
                return true;
            }

            SkinnedMeshRenderer skinned = r as SkinnedMeshRenderer;
            if (skinned != null
                && skinned.sharedMesh != null
                && skinned.sharedMesh.name.IndexOf("Mosaic", StringComparison.OrdinalIgnoreCase) >= 0)
            {
                return true;
            }

            MeshRenderer meshRenderer = r as MeshRenderer;
            if (meshRenderer != null)
            {
                MeshFilter filter = meshRenderer.GetComponent<MeshFilter>();
                if (filter != null
                    && filter.sharedMesh != null
                    && filter.sharedMesh.name.IndexOf("Mosaic", StringComparison.OrdinalIgnoreCase) >= 0)
                {
                    return true;
                }
            }

            return false;
        }

        private static void Scan()
        {
            mosaicRenderers.Clear();

            Renderer[] all;
            try
            {
                all = Resources.FindObjectsOfTypeAll<Renderer>();
            }
            catch (Exception ex)
            {
                L.LogWarning("[MosaicOff] 扫描失败: " + ex.Message);
                return;
            }

            int logged = 0;
            foreach (Renderer r in all)
            {
                if (LooksLikeMosaic(r))
                {
                    if (!mosaicRenderers.Contains(r))
                    {
                        mosaicRenderers.Add(r);
                    }

                    if (!loggedNames && logged < 8)
                    {
                        L.LogInfo("[MosaicOff] 命中: " + r.name);
                        logged++;
                    }
                }
            }

            if (mosaicRenderers.Count > 0)
            {
                loggedNames = true;
            }

            Hide();
            L.LogInfo("[MosaicOff] 扫描：马赛克渲染器 " + mosaicRenderers.Count + " 个");
        }

        private static void Hide()
        {
            for (int i = mosaicRenderers.Count - 1; i >= 0; i--)
            {
                Renderer r = mosaicRenderers[i];
                if (r == null)
                {
                    mosaicRenderers.RemoveAt(i);
                }
                else if (r.enabled)
                {
                    r.enabled = false;
                    hidden++;
                }
            }
        }

        private void Update()
        {
            Hide();

            // 列表为空时才重新扫描，最多每 2 秒一次；平时只做一次很轻的循环。
            if (Time.unscaledTime > nextScan)
            {
                nextScan = Time.unscaledTime + 2f;
                if (mosaicRenderers.Count == 0)
                {
                    Scan();
                }
            }
        }
    }
}