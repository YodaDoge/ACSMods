using HarmonyLib;
using ModLoaderLite;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using UnityEngine;
using XiaWorld;
using XiaWorld.SaveLoad;
using XiaWorld.UI.InGame;

namespace ACS_Yoda_Tweaks.AutoA2H
{
	public partial class A2H : Mod
	{
		[HarmonyPatch]
		public static class Patch
		{
			private static string PanelName;
			static WeakReference _panelRef = null;

			private static void InitPanel(Wnd_A2HCreateAgg __instance, Npc npc, List<string> selectedThoughts)
			{
				var panelAutoThink = string.IsNullOrEmpty(PanelName) ? null : (AutoThoughtsWindow)__instance.GetChild(PanelName);
				if (_panelRef?.IsAlive == false)
					AddLog("AutoThoughtsWindow reference lost, recreating");

				if (panelAutoThink == null || __instance.GetChild(PanelName) == null)
				{
					panelAutoThink = new AutoThoughtsWindow();
					PanelName = panelAutoThink.name;
					__instance.AddChild(panelAutoThink);
					_panelRef = new WeakReference(panelAutoThink);
					panelAutoThink.SetPosition(panelAutoThink.position.x - (panelAutoThink.size.x + 2), panelAutoThink.y + 10, panelAutoThink.z - 1);
				}
				panelAutoThink.Update(npc, selectedThoughts);
			}

			private static bool _hadError = false;

			[HarmonyPostfix]
			[HarmonyPatch(typeof(Wnd_A2HCreateAgg), "ShowNpc")]
			public static void OpenWindow(Npc npc)
			{
				if (!_info.Enabled)
					return;

				try
				{
					_hadError = false;
					InitNullLists(npc);
					var window = SingletonWindowEx<Wnd_A2HCreateAgg, UI_A2HCreateAgg>.Instance;
					//var saved = MLLMain.GetSaveOrDefault<Dictionary<int, List<string>>>(_info.Name);
					var selectedThoughts = AutoNPC.ContainsKey(npc.ID) ? AutoNPC[npc.ID] : new List<string>();
					InitPanel(window, npc, selectedThoughts);
				}
				catch (Exception ex)
				{
					ShowMessage(ex);
					KLog.Dbg(ex.ToString());
					_hadError = true;
				}
			}

			[HarmonyPrefix]
			[HarmonyPatch(typeof(Wnd_A2HCreateAgg), "OnHide")]
			public static void OnHide(Wnd_A2HCreateAgg __instance, Npc ___npc)
			{
				if (!_info.Enabled || _hadError || _panelRef?.IsAlive != true)
					return;
				var panel = _panelRef.Target as AutoThoughtsWindow;
				if (panel == null)
					return;

				try
				{
					AutoNPC[___npc.ID] = panel.GetCheckedThoughts(___npc);
					var isNew = !MLLMain.AddOrOverWriteSave(_info.Name, AutoNPC);
					ThinkIfYouCan(___npc);
				}
				catch (Exception ex)
				{
					ShowMessage(ex);
					KLog.Dbg(ex.ToString());
				}

			}
		}
	}
}
