using FairyGUI;
using HarmonyLib;
using ModLoaderLite;
using Newtonsoft.Json;
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Xml.Linq;
using UnityEngine;
using XiaWorld;
using XiaWorld.UI.InGame;
using static CSCallLua;
using static Panel_ThingInfo;
using static XiaWorld.ThingsBag;

namespace ACS_Yoda_Tweaks
{
	public class MiscFix : Mod
	{
		public override Meta Info => _info;
		private static Meta _info = new Meta("MiscFix", "", true);

		public MiscFix(bool defaultEnabled) : base(defaultEnabled)
		{
		}

		[HarmonyPrefix]
		[HarmonyPatch(typeof(FabaoHeLianMgr), "GetFitValue")]
		public static bool FixSubSpiritAttachmentElementRelation(Npc npc, ItemThing item, int lv, ref float __result)
		{
			float carryTime = item.GetCarryTime(npc.ID);
			float num1 = -0.1f * (float)lv;
			float num2 = -0.05f * (float)npc.PropertyMgr.Practice.HeLianCount;
			g_emElementRelation emElementRelation = GameDefine.CheckElementRelation(npc.PropertyMgr.Practice.Gong.ElementKind, item.ElementKind);
			float num3 = 0.0f;
			switch (emElementRelation)
			{
				case g_emElementRelation.None:
					num3 = -0.01f;
					break;
				case g_emElementRelation.Same:
					num3 = 0.01f;
					break;
				case g_emElementRelation.Born:
					num3 = 0.02f;
					break;
				case g_emElementRelation.Contrary:
					num3 = -0.02f;
					break;
			}
			float num4 = (float)item.Rate * num3;
			__result = Mathf.Max(0.1f, 1.5f + carryTime + num1 + num2 + num4);
			return false;
		}

		[HarmonyPatch]
		public static class Patch
		{
			[HarmonyPostfix]
			[HarmonyPatch(typeof(Wnd_GameDIY), "_RefreshEnv")]
			public static void ShowCorrectSeedInDifficultyWindow(Wnd_GameDIY __instance, UI_WindowGameDiy ___UIInfo)
			{
				___UIInfo.m_Evn.m_n239.title = World.Instance.map.Seed;
			}

			[HarmonyPostfix]
			[HarmonyPatch(typeof(Thing), "AddCommandIfNotExist")]
			public static void CancelMeditationForALchemy(Thing __instance, string type, object[] param, Command __result)
			{
				if (__instance is BuildingThing building && building.IsAlchemyBuilding() && __result is CommandMakeItem cmd)
				{
					var npcId = building.ProduceMachine.m_lisProduceList.First().Maker;
					var npc = ThingMgr.Instance.FindThingByID(npcId) as Npc;
					if (npc != null)
					{
						CultivationTweaks.CancelMeditation(npc);
					}
				}
			}

			[HarmonyPrefix]
			[HarmonyPatch(typeof(Wnd_GameMain), "ShowMainMenu")]
			public static void RemoveDuplicateMLL(Wnd_GameMain __instance, PopupMenu ___MainMenu)
			{
				try
				{
					var children = ___MainMenu.list.GetChildren().OfType<GButton>().Where(x => x.title.StartsWith("MLL")).Skip(1).ToList();
					foreach (var item in children)
					{
						___MainMenu.list.RemoveChild(item);
					}
				}
				catch (System.Exception ex)
				{
					ShowMessage(ex);
				}
			}

			[HarmonyPrefix]
			[HarmonyPatch(typeof(JobLeaveMap), "OnCheckFaildCondition")]
			public static bool FixPlayerCharactersStillLeaving(JobLeaveMap __instance, ref bool __result)
			{
				if (__instance.Worker.IsRealPlayerThing)
				{
					__instance.Worker.Leave = 0;
					var interrupt = __instance.InterruptJob(checkInterrupt: false, forceSuccess: true);
					AddLog($"{__instance.Worker.GetName()} cancels leave {interrupt} ");
					__result = false;
					return false;
				}
				return true;
			}
		}
	}
}