using FoW;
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
using UnityEngine.SceneManagement;
using XiaWorld;
using XiaWorld.Fight;
using XiaWorld.ThingStep;
using XLuaTest;
using static CSCallLua;
using static XiaWorld.ThingsBag;

namespace ACS_Yoda_Tweaks
{
	public class PerformanceMod : Mod
	{
		public override Meta Info => _info;
		private static Meta _info = new Meta("PerformanceMod", "Performance Boost", false);

		public PerformanceMod(bool defaultEnabled) : base(defaultEnabled)
		{
		}

		[HarmonyPatch]
		public static class PerformancePatch
		{
			public static Stopwatch w = new Stopwatch();
			public static int calls;
			public static Stopwatch total = new Stopwatch();

			//WeatherMapData.Update 0.15 MS/sec
			//[HarmonyPatch(typeof(MainManager), "Step")] ~1ms/call  30ms/sec
			// PlacesMgr = 0.1 ms/sec
			// MapStoryMgr 0.1 ms/sec
			// WarehouseMgr = default Throttled
			// WorldMgr = ms/call 0.159 cpu ms/sec: 4.815

			[HarmonyPrefix]
			[HarmonyPatch(typeof(GameMain), "Update")]
			public static void Start()
			{
				w.Start();
				total.Start();
				calls++;
			}

			[HarmonyPostfix]
			[HarmonyPatch(typeof(GameMain), "Update")] // FindStorageSpace
			public static void Stop()
			{
				w.Stop();
			}

			public static void Log()
			{
				//Mod.AddLog($"areas {PlacesMgr.Instance.MapExplors}");
				Mod.AddLog($"ms/call {(double)PerformancePatch.w.Elapsed.TotalMilliseconds / PerformancePatch.calls:F3}\n cpu ms/sec: {PerformancePatch.w.Elapsed.TotalMilliseconds / (PerformancePatch.total.Elapsed.TotalMilliseconds / 1000):F3}\n calls/sec {PerformancePatch.calls / (PerformancePatch.total.Elapsed.TotalMilliseconds / 1000):F1} ");
				PerformancePatch.total.Reset();
				PerformancePatch.w.Reset();
				PerformancePatch.calls = 0;
			}


			[HarmonyPrefix]
			[HarmonyPatch(typeof(BuildingView), "TrunOnFogVision")]
			public static bool DisableFowUnitInstantiation()
			{
				if (IsYodaMachine)
					return false;

				return true;
			}


			public class Throttle
			{
				public Throttle(float intervalS)
				{
					IntervalInS = intervalS;
				}

				private float Total;
				public float IntervalInS;

				public bool Check(ref float dt)
				{
					if (!_info.Enabled)
						return true;

					Total += dt;
					dt = Total;
					if (Total >= IntervalInS)
					{
						Total = 0;
						return true;
					}
					return false;
				}
			}

			//[HarmonyPostfix]
			//[HarmonyPatch(typeof(Command), "IsValid")]
			//public static void NoCarryEquipItems(Command __instance, ref bool __result)
			//{
			//	if (__result == true && __instance.CommandType == "Carry")
			//	{
			//		if (__instance.OwnerThing is ItemThing item)
			//		{
			//			__result = item.EquipByWho == 0 && item.InWhoseBag == 0;
			//			if (item.GetName() == "Jesus Story")
			//			{
			//				AddLog($"{item.IsHide} {item.IsValid}");
			//			}
			//		}
			//	}
			//}


			private static Throttle _tlT = new Throttle(1.34f);
			[HarmonyPrefix]
			[HarmonyPatch(typeof(TongLingMgr), "Step")]
			public static bool IncarnatedSpiritThrottle(ref float dt)
			{
				return _tlT.Check(ref dt);
			}

			private static Throttle _weatherMgrT = new Throttle(0.37f);
			[HarmonyPrefix]
			[HarmonyPatch(typeof(WeatherMapData), "Step")] // 
			public static bool WeatherThrottle(ref float dt)
			{
				return _weatherMgrT.Check(ref dt);
			}

			private static Throttle _msgMgrT = new Throttle(0.21f);
			[HarmonyPrefix]
			[HarmonyPatch(typeof(MessageMgr), "Step")] // 0.03ms/sec => 0.005 ms/sec
			public static bool MsgThrottle(ref float dt)
			{
				return _msgMgrT.Check(ref dt);
			}

			private static Throttle _cmdMgrT = new Throttle(1.1f);
			[HarmonyPrefix]
			[HarmonyPatch(typeof(CommandMgr), "Step")] // 1ms/sec => 0.08 ms/sec
			public static bool CmdThrottle(ref float dt)
			{
				return _cmdMgrT.Check(ref dt);
			}

			//[HarmonyPatch(typeof(AreaMgr), "Step")] 1 ms/sec 30calls/sec => ~0.2 ms/sec
			private static Throttle _areaThrottle = new Throttle(0.9f);
			[HarmonyPrefix]
			[HarmonyPatch(typeof(AreaMgr), "Step")]
			public static bool ThrottleAreaMgr(ref float dt)
			{
				return _areaThrottle.Check(ref dt);
			}

			//[HarmonyPrefix]
			//[HarmonyPatch(typeof(CommandMgr), "InitThread")]
			//public static bool SingleThreadCommandMgr()
			//{
			//	return false;
			//}


			public static int LastNpc;

			[HarmonyPrefix]
			[HarmonyPatch(typeof(ThingMgr), "Render")]
			public static bool PerformanceFIx(ThingMgr __instance, float dt)
			{
				if (_info.Enabled)
					foreach (var keyValuePair in __instance.NpcList)
					{
						if (keyValuePair != null && keyValuePair.IsValid && keyValuePair.AtG &&
						(!World.Instance.map.IsInDark(keyValuePair.Key)
						|| keyValuePair.ThingType == g_emThingType.Npc && (keyValuePair.IsPlayerThing || keyValuePair.EnemyType == g_emEnemyType.Attacker)))
						{

							keyValuePair.Render(dt);
						}
					}

				else
					foreach (KeyValuePair<int, Thing> keyValuePair in __instance.m_mapThingbyID)
					{
						if (keyValuePair.Value != null && keyValuePair.Value.IsValid && keyValuePair.Value.AtG &&
								(!World.Instance.map.IsInDark(keyValuePair.Value.Key)
								|| keyValuePair.Value.ThingType == g_emThingType.Npc
								&& (keyValuePair.Value.IsPlayerThing || (keyValuePair.Value as Npc).EnemyType == g_emEnemyType.Attacker)))
						{

							keyValuePair.Value.Render(dt);
						}
					}

				return false;
			}

			static HashSet<Thing> toRemove = new HashSet<Thing>();
			static HashSet<Thing> toDestroy = new HashSet<Thing>();
			static readonly Predicate<Thing> _removeThingPredicate = ShouldRemoveThing;
			static readonly Predicate<Npc> _removeNpcPredicate = ShouldRemoveNpc;

			private static bool ShouldRemoveThing(Thing thing)
			{
				return toRemove.Contains(thing);
			}

			private static bool ShouldRemoveNpc(Npc npc)
			{
				return toRemove.Contains(npc);
			}

			//[HarmonyPrefix]
			//[HarmonyPatch(typeof(ThingMgr), "Step")]
			public static bool StepMemorySaving(ThingMgr __instance, float dt, ref bool ___m_bIsSteping, ref float ___m_fUpdateTime, ref int ___lastindex,
						List<Thing> ___m_lisThingsWithoutNpc, ref float ___m_fLastUpdateTime, ref bool ___frist,
						List<Thing> ___m_lisThingsWithoutNpcFrame,
						Dictionary<int, List<Thing>> ___m_mapThings, List<Thing> ___delayList)
			{
				toRemove.Clear();
				toDestroy.Clear();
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
				GetNpcStep()(__instance, dt);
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
					___m_lisThingsWithoutNpc.RemoveAll(_removeThingPredicate);
					___m_lisThingsWithoutNpcFrame.RemoveAll(_removeThingPredicate);
					__instance.NpcList.RemoveAll(_removeNpcPredicate);
					__instance.sortthings.RemoveAll(_removeThingPredicate);
				}
				//destroy
				Uses += toDestroy.Count;
				foreach (Thing thing in toDestroy)
					__instance.RemoveThing(thing);

				___m_bIsSteping = false;
				if (___delayList.Count <= 0)
					return false;
				for (int index = 0; index < ___delayList.Count; ++index)
					__instance.AddThing(___delayList[index]);
				___delayList.Clear();
				return false;
			}

			public static int Uses;

			static Action<ThingMgr, float> _cache;
			private static Action<ThingMgr, float> GetNpcStep()
			{
				if (_cache != null)
					return _cache;
				MethodInfo method = typeof(ThingMgr).GetMethod(
										"NpcJobStep",
										BindingFlags.Instance | BindingFlags.NonPublic);
				_cache = (Action<ThingMgr, float>)Delegate.CreateDelegate(typeof(Action<ThingMgr, float>), method);
				return _cache;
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
}