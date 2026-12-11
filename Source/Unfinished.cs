using HarmonyLib;
using Light2D;
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Reflection;
using System.Text;
using Tutorial;
using UnityEngine;
using XiaWorld;
using XiaWorld.Fight;
using XiaWorld.ThingStep;
using static CSCallLua;
using static XiaWorld.ThingsBag;

namespace ACS_Yoda_Tweaks
{
	//[HarmonyPatch]
	public static class Unfinished
	{
		public static Stopwatch w = new Stopwatch();
		private static object[] _params = new object[] { 0.001f };
		public static int calls;

		//[HarmonyPrefix]
		//[HarmonyPatch(typeof(ThingMgr), "Step")]
		public static bool StepMemorySavingDbg(ThingMgr __instance, float dt)
		{
			calls++;
			w.Start();
			return true;
		}

		//[HarmonyPrefix]
		//[HarmonyPatch(typeof(ThingMgr), "Step")]
		public static bool StepMemorySaving(ThingMgr __instance, float dt, ref bool ___m_bIsSteping, ref float ___m_fUpdateTime, ref int ___lastindex,
					List<Thing> ___m_lisThingsWithoutNpc, ref float ___m_fLastUpdateTime, ref bool ___frist,
					List<Thing> ___m_lisThingsWithoutNpcFrame,
					Dictionary<int, List<Thing>> ___m_mapThings, List<Thing> ___delayList)
		{
			HashSet<Thing> toRemove = new HashSet<Thing>();
			HashSet<Thing> toDestroy = new HashSet<Thing>();
			calls++;
			w.Start();

			___m_bIsSteping = true;
			___m_fUpdateTime += dt;
			float num = 100f / Time.timeScale;
			for (int index = 0; (double)index < (double)num; ++index)
			{
				++___lastindex;
				if (___lastindex >= ___m_lisThingsWithoutNpc.Count)
				{
					___m_fLastUpdateTime = ___m_fUpdateTime;
					___m_fUpdateTime = 0.0f;
					___lastindex = -1;
					if (___frist)
					{
						AreaMgr.Instance.AfterLoad2();
						___frist = false;
						break;
					}
					break;
				}
				Thing t = ___m_lisThingsWithoutNpc[___lastindex];
				if (t.D > 0)
				{
					toDestroy.Add(t);
					toRemove.Add(t);
					__instance.m_mapThingbyID.Remove(t.ID);
					___m_mapThings[(int)t.ThingType].Remove(t);
					--index;
				}
				else if (t.IsValid)
				{
					if (!GameMain.Instance.TeachMode || t.ThingType != g_emThingType.Plant)
						t.Step(___m_fLastUpdateTime);
				}
				else if (!CommandMgr.Instance.ThingHaveCommand(t))
				{
					toRemove.Add(t);
					__instance.m_mapThingbyID.Remove(t.ID);
					___m_mapThings[(int)t.ThingType].Remove(t);
					--index;
				}
			}
			for (int index = 0; index < ___m_lisThingsWithoutNpcFrame.Count; ++index)
			{
				Thing t = ___m_lisThingsWithoutNpcFrame[index];
				if (t.D > 0)
				{
					toDestroy.Add(t);
					toRemove.Add(t);
					__instance.m_mapThingbyID.Remove(t.ID);
					___m_mapThings[(int)t.ThingType].Remove(t);
				}
				else if (t.IsValid)
				{
					if (!GameMain.Instance.TeachMode || t.ThingType != g_emThingType.Plant)
						t.Step(dt);
				}
				else if (!CommandMgr.Instance.ThingHaveCommand(t))
				{
					toRemove.Add(t);
					__instance.m_mapThingbyID.Remove(t.ID);
					___m_mapThings[(int)t.ThingType].Remove(t);
				}
			}
			_params[0] = dt;
			GetNpcStep().Invoke(__instance, _params);
			//NpcJobStep(dt);
			for (int index = 0; index < __instance.NpcList.Count; ++index)
			{
				Npc npc = __instance.NpcList[index];
				if (npc.D > 0)
				{
					toDestroy.Add(npc);
					toRemove.Add(npc);
					__instance.m_mapThingbyID.Remove(npc.ID);
					___m_mapThings[(int)npc.ThingType].Remove(npc);
				}
				else if (npc.IsValid)
				{
					if (npc.AtG)
						npc.Step(dt);
				}
				else if (!CommandMgr.Instance.ThingHaveCommand((Thing)npc))
				{
					toRemove.Add(npc);
					__instance.m_mapThingbyID.Remove(npc.ID);
					___m_mapThings[(int)npc.ThingType].Remove(npc);
				}
			}
			//remove
			if (toRemove.Count > 0)
			{
				Uses += toRemove.Count;
				___m_lisThingsWithoutNpc.RemoveAll(t => toRemove.Contains(t));
				___m_lisThingsWithoutNpcFrame.RemoveAll(t => toRemove.Contains(t));
				__instance.NpcList.RemoveAll(n => toRemove.Contains(n));
				__instance.sortthings.RemoveAll(t => toRemove.Contains(t));
			}
			//destroy
			Uses += toDestroy.Count;
			toDestroy.ForEach(x => __instance.RemoveThing(x));

			___m_bIsSteping = false;
			if (___delayList.Count <= 0)
				return false;
			for (int index = 0; index < ___delayList.Count; ++index)
				__instance.AddThing(___delayList[index]);
			___delayList.Clear();
			return false;
		}

		public static int Uses;

		static MethodInfo _cache;
		private static MethodInfo GetNpcStep()
		{
			if (_cache != null)
				return _cache;
			_cache = typeof(ThingMgr).GetMethod(
									"NpcJobStep",
									BindingFlags.Instance | BindingFlags.NonPublic);
			return _cache;
		}

		[HarmonyPostfix]
		[HarmonyPatch(typeof(ThingMgr), "Step")]
		public static void Stopwatch(float dt)
		{
			w.Stop();
		}

		//Not working, need use get remote via lables, and construct single getdata with missing stuff like in lables
		//[HarmonyPrefix]
		//[HarmonyPatch(typeof(BuildingProduce), "UpdateTaskBeg")]
		//public static bool AlchemyUseStorage(BuildingProduce __instance, BuildingProduce.BuildingProduceData task)
		//{
		//	try
		//	{
		//		if (__instance.Building.IsAlchemyBuilding())
		//		{
		//			bool instantComplete = true;
		//			for (int index = 0; index < task.thingDef.Item.BeMade.CostItems.Count; ++index)
		//			{
		//				ItemCostData costItem = task.thingDef.Item.BeMade.CostItems[index];
		//				ThingsBag.GetingData getingData = __instance.Building.Bag.AddBegItemByLables(costItem.name, costItem.rcount, ThingsBag.emBegType.None, costItem.tag, costItem.minlevel, costItem.maxlevel, GameDefine.ProdeceLinkWork[__instance.Building.def.Building.ProduceKind], task.ID);
		//				if (getingData != null)
		//				{
		//					getingData.cmd.BegType = emBegType.MakeItem;
		//					getingData.cmd.ActDisable = true;
		//					instantComplete = false;
		//				}
		//			}
		//			if (instantComplete)
		//			{
		//				__instance.Building.Bag.FinishBegByRemoteStorage();
		//				__instance.Building.Step(0.001f); //maybe speeds up reaction of alchemist
		//			}
		//			return false;
		//		}
		//	}
		//	catch (System.Exception ex)
		//	{
		//		ShowMessage(ex);
		//	}

		//	return true;
		//}
	}
}
