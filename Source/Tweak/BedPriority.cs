using FairyGUI;
using HarmonyLib;
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Reflection;
using System.Text;
using System.Xml.Linq;
using UnityEngine;
using XiaWorld;
using XiaWorld.Modifier;
using XiaWorld.UI.InGame;
using static XiaWorld.JianghuMgr;

namespace ACS_Yoda_Tweaks
{
	public class BedPriority : Mod
	{
		public override Meta Info => _info;
		private static Meta _info = new Meta("BedPriority", "Smarter Bed Selection", true);

		private static bool _pauseAfterLoad = false;

		public BedPriority(bool defaultEnabled) : base(defaultEnabled)
		{
		}

		[HarmonyPatch]
		public static class Patch
		{
			private static HashSet<Npc> _players = new HashSet<Npc>();

			[HarmonyPostfix]
			[HarmonyPatch(typeof(Modifier_Vistor), "OnEnter")]
			public static void Vistor(Modifier_Vistor __instance)
			{
				var npc = __instance.Mgr.me;
				FindFittingBed(npc);
			}


			//[HarmonyPostfix]
			//[HarmonyPatch(typeof(NpcPractice), "_UpgradeStage")]
			//public static void Up2Disciple(Npc ___me, bool noevent = false)
			//{
			//	ShowLog(Environment.StackTrace);
			//}

			//[HarmonyPostfix]
			//[HarmonyPatch(typeof(FoodNeed), "OnValueChange")]
			//public static void StaminaShit(FoodNeed __instance, float value, float old, float ___offset, BiomeNeedData ___NeedDef)
			//{
			//	if (!__instance.npc.Name.Contains("Debug123"))
			//		return;

			//	var sub = ___NeedDef.SubSpeed[__instance.GetLevel() - 1] * __instance.npc.GetProperty("NutritionConsumeConstant");
			//	AddLog("subval: {0}", sub);
			//	return;

			//	bool isLower = (double)old > (double)value;
			//	if (isLower)
			//	{
			//		float num = ___NeedDef.SubSpeed[__instance.GetLevel() - 1] * __instance.npc.GetProperty("NutritionConsumeConstant");
			//		if (__instance.npc.IsSleeping)
			//			num *= 0.33f;
			//		if ((double)__instance.Value > 160f - 60.0)
			//			num *= 20f;
			//		var diff = num - __instance.npc.GetProperty("NutritionWaterAutoRecover");

			//		AddLog("diff: {0} consumption: {1} recovery:{2}", diff, num, __instance.npc.GetProperty("NutritionWaterAutoRecover"));
			//		//AddLog("old: {0} new: {1} offsett:{2}", (double)old, (double)value, ___offset);
			//		AddLog(Environment.StackTrace);
			//	}
			//}

			[HarmonyPostfix]
			[HarmonyPatch(typeof(NpcPractice), "Up2Disciple")]
			public static void Up2Disciple(Npc ___me)
			{
				try
				{
					var npc = ___me;
					if (!npc.IsSmartRace || !npc.IsRealPlayerThing)
						return;

					if (npc.MyBed != null)
					{
						var beds = CountBedsInRoom(npc.MyBed);
						if (beds == 1)
							return;
						else
							npc.SetBed(null);
					}
					FindFittingBed(npc);
				}
				catch (Exception ex)
				{
					ShowMessage(ex);
				}
			}

			[HarmonyPrefix]
			[HarmonyPatch(typeof(Npc), "SetBed")]
			public static void NameRoom(Npc __instance, BuildingThing bed)
			{
				var npc = __instance;
				if (bed != null && bed.AtRoom?.Name == "Room")
				{
					var beds = CountBedsInRoom(bed);
					if (beds == 1)
						bed.AtRoom.ChangeName(npc.GetName() + "");
				}
				if (bed != npc.MyBed && npc.MyBed != null && npc.MyBed.AtRoom?.Name?.StartsWith(npc.GetName()) == true)
				{
					if (CountBedsInRoom(npc.MyBed) == 1)
					{
						npc.MyBed.AtRoom.ChangeName("Room");
					}
				}
			}

			[HarmonyPrefix]
			[HarmonyPatch(typeof(JobTakeRest), "GetToilList")]
			public static void SmarterBedFind(JobTakeRest __instance)
			{
				var npc = __instance.Worker;
				if (!npc.IsSmartRace || !npc.IsPlayerThing)
					return;
				if (npc.MyBed == null)
				{
					FindFittingBed(npc);
				}
			}

			public static void FindFittingBed(Npc npc)
			{
				//npc.map.Things.FindBuildingForTag
				var bed = npc.map.Things.FindBuilding(npc, 1000, "Sleep", 0, needworkspace: true, false, 0, 9999, (BuildingThing t) =>
				{
					bool defaultBedCheck = t.HaveFreeOwner() && GameDefine.CanShareThisBed(t, npc) > 0;
					if (defaultBedCheck)
					{
						int sleepBuildings = CountBedsInRoom(t);
						bool isFit = WantsSingleRoom(npc) ? sleepBuildings == 1 : sleepBuildings > 1;
						return isFit;
					}
					return defaultBedCheck;
				}, null, checkowner: false);

				if (bed != null)
				{
					npc.SetBed(bed);
				}
			}

			private static bool WantsSingleRoom(Npc npc) => npc.Rank > g_emNpcRank.Worker && npc.PropertyMgr.Practice.GongStateLevel > g_emGongStageLevel.None;

			private static int CountBedsInRoom(BuildingThing t)
			{
				return t.AtRoom?.m_lisThingsInRoom.Count(x => x.TagData.CheckTag("Sleep") > 0) ?? 50;
			}
		}
	}

}