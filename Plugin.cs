using System.Collections;
using BepInEx;
using BepInEx.Logging;
using HarmonyLib;
using UnityEngine;

namespace SMTAutoStartDay
{
    [BepInPlugin(MyPluginInfo.PLUGIN_GUID, MyPluginInfo.PLUGIN_NAME, MyPluginInfo.PLUGIN_VERSION)]
    public class Plugin : BaseUnityPlugin
    {
        internal static ManualLogSource Log;
        internal static Plugin Instance;
        private readonly Harmony _harmony = new Harmony(MyPluginInfo.PLUGIN_GUID);

        private void Awake()
        {
            Log = Logger;
            Instance = this;
            _harmony.PatchAll();
            Logger.LogInfo($"{MyPluginInfo.PLUGIN_NAME} v{MyPluginInfo.PLUGIN_VERSION} loaded.");
        }
    }

    // Hides the end-of-day stats screen after 10 seconds so the day can auto-advance.
    [HarmonyPatch(typeof(GameData), "WaitUntilNewDay")]
    public static class GameData_WaitUntilNewDay_Patch
    {
        private static float _lastHideTime = -999f;

        [HarmonyPostfix]
        public static void Postfix(GameData __instance)
        {
            if (Time.time - _lastHideTime < 30f) return;
            _lastHideTime = Time.time;
            __instance.StartCoroutine(HideStatsScreen());
        }

        private static IEnumerator HideStatsScreen()
        {
            yield return new WaitForSeconds(10f);
            GameObject screen = GameObject.Find("EndDayStats");
            if (screen != null) screen.SetActive(false);
        }
    }

    // Opens the store automatically at the start of each new day.
    [HarmonyPatch(typeof(GameData), nameof(GameData.ServerCalculateNewInflation))]
    public static class GameData_ServerCalculateNewInflation_Patch
    {
        [HarmonyPostfix]
        public static void Postfix(GameData __instance)
        {
            __instance.CmdOpenSupermarket();
        }
    }

    // Prevents the player being teleported to the curb at day start.
    // Watches for large position jumps for 3 seconds and snaps the player back.
    [HarmonyPatch(typeof(GameData), "UserCode_RpcStartDay")]
    public static class GameData_UserCode_RpcStartDay_Patch
    {
        [HarmonyPostfix]
        public static void Postfix()
        {
            Transform player = GetLocalPlayer();
            if (player != null)
                Plugin.Instance.StartCoroutine(LockPosition(player));
        }

        private static IEnumerator LockPosition(Transform player)
        {
            Vector3 anchor = player.position;
            float elapsed = 0f;

            while (elapsed < 3f)
            {
                yield return null;
                if (player == null) yield break;
                elapsed += Time.deltaTime;

                float moved = Vector3.Distance(player.position, anchor);
                if (moved > 8f)
                {
                    var cc = player.GetComponent<CharacterController>();
                    if (cc != null) cc.enabled = false;
                    player.position = anchor;
                    if (cc != null) cc.enabled = true;
                }
                else
                {
                    anchor = player.position;
                }
            }
        }

        private static Transform GetLocalPlayer()
        {
            foreach (var pn in Object.FindObjectsOfType<PlayerNetwork>())
                if (pn.isLocalPlayer) return pn.transform;
            return null;
        }
    }
}
