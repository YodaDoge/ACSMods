using HarmonyLib;
using ModLoaderLite;
using System;
using System.Collections;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Reflection;
using UnityEngine;
using XiaWorld;
using XiaWorld.Fight;
using XiaWorld.SaveLoad;

namespace ACS_Yoda_Tweaks
{
	public class PerformanceMod : Mod
	{
		public override Meta Info => _info;
		private static Meta _info = new Meta("PerformanceMod", "Performance Boost", false);

		private const int OneYear = 600 * 112;
		private const int RemovalInterval = OneYear / 2;
		public static int LastCull = 0;

		public PerformanceMod(bool defaultEnabled) : base(defaultEnabled)
		{
		}

		private const string LastCullKey = "LastCull";

		internal static void Save()
		{
			MyConfig.Put(LastCullKey, LastCull);
		}

		internal static void Load()
		{
			LastCull = MyConfig.MyPayload.ContainsKey(LastCullKey) ? (int)MyConfig.MyPayload[LastCullKey] : 0;
		}

		private static string CleanMsgConfig = "CleanMessagesOnLoad";

		public static void CullSave()
		{
			try
			{
				int ghostItems = 0;

				var itemThings = ThingMgr.Instance.GetThingList(g_emThingType.Item);
				HashSet<ItemThing> toDelete = new HashSet<ItemThing>();
				foreach (ItemThing item in itemThings)
				{
					var val = item.Key + item.InWhoseBag + item.InWhoseHand + item.EquipByWho;
					if (val == 0)
					{
						ThingMgr.Instance.RemoveThing(item, true);
						ghostItems++;
					}
				}

				int ghostNpc = 0;
				var npcs = ThingMgr.Instance.GetThingList(g_emThingType.Npc);
				foreach (Npc npc in npcs)
				{
					if (npc.Key == 0 && npc.IsAlive == false)
					{
						ThingMgr.Instance.RemoveThing(npc, true, true);
						ghostNpc++;
					}
				}

				if (IsYodaMachine)
					ShowMessage($"Old data removed: {ghostItems} items {ghostNpc} npc");

				MyConfig.Put(CleanMsgConfig, true);
				MyConfig.Save();
			}
			catch (Exception ex)
			{
				ShowMessage(ex);
			}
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
			private static void StartClock()
			{
				calls++;
				w.Start();
				total.Start();
			}

			[HarmonyPrefix]
			[HarmonyPatch(typeof(ThingHUD), "CheckShow")]
			public static bool SkipScreenSpaceCheck(Thing ___thing, ref bool __result) //this check first = faster than checking inscreen as in original
			{
				if (!_info.Enabled)
					return true;

				if (___thing?.ThingType == g_emThingType.Item)
				{
					if (MapCamera.Instance?.MainCamera?.orthographicSize > 6) // <= 6 = need to check if in screen
						if (!___thing.IsSelected && !Input.GetKey(KeyCode.LeftAlt))
						{
							__result = false;
							return false;
						}
				}
				return true;
			}

			[HarmonyPrefix]
			[HarmonyPatch(typeof(ThingMgr), "GetSaveData")]
			[HarmonyPatch(typeof(CommandMgr), "GetSaveData")]
			public static void CullSave(MainManager __instance)
			{
				MyConfig.Save();
				if (!_info.Enabled || World.Instance == null || GameMain.Instance == null)
					return;

				if (LastCull > World.Instance.TolSecond - RemovalInterval)
					return;
				LastCull = (int)World.Instance.TolSecond;
				PerformanceMod.CullSave();
			}

			[HarmonyPrefix]
			[HarmonyPatch(typeof(MessageMgr), "Load")]
			public static void RemoveOldMessages(SL_GAME Sdata)
			{
				try
				{
					if (MyConfig.MyPayload.ContainsKey(CleanMsgConfig))
					{
						float tooOld = World.Instance.TolSecond - (OneYear + (RemovalInterval / 2));
						int removed = Sdata.NMsg.data.RemoveAll(x => x._Time < tooOld);
						AddLog("removed old messages " + removed);
						MyConfig.MyPayload.Remove(CleanMsgConfig);
						MyConfig.Save();
					}
				}
				catch (Exception ex)
				{
					ShowMessage(ex);
				}
			}

			public static void Log()
			{
				Mod.AddLog($"ms/call {(double)PerformancePatch.w.Elapsed.TotalMilliseconds / PerformancePatch.calls:F3}\n cpu ms/sec: {PerformancePatch.w.Elapsed.TotalMilliseconds / (PerformancePatch.total.Elapsed.TotalMilliseconds / 1000):F3}\n calls/sec {PerformancePatch.calls / (PerformancePatch.total.Elapsed.TotalMilliseconds / 1000):F1} ");
				PerformancePatch.total.Reset();
				PerformancePatch.w.Reset();
				PerformancePatch.calls = 0;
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

			[HarmonyPostfix]
			[HarmonyPatch(typeof(ResourceLoader), "NewGameObjectAsync")]
			public static void FixCacheTime(string path, Action<GameObject> Callback, string ex, Vector3? pos, int ani_type, Dictionary<string, float> ___cacheTime)
			{
				try
				{
					string key = $"{path}|{ex}";
					___cacheTime[key] = (float)World.Instance.TolSecond;
				}
				catch (Exception exc)
				{
					ShowMessage(exc);
				}
			}

			private static Throttle _tlT = new Throttle(0.97f);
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

			private static Throttle _cmdMgrT = new Throttle(0.27f);
			[HarmonyPrefix]
			[HarmonyPatch(typeof(CommandMgr), "Step")] // 1ms/sec => 0.08 ms/sec
			public static bool CmdThrottle(ref float dt)
			{
				return _cmdMgrT.Check(ref dt);
			}

			//[HarmonyPatch(typeof(AreaMgr), "Step")] 1 ms/sec 30calls/sec => ~0.2 ms/sec
			private static Throttle _areaThrottle = new Throttle(0.43f);
			[HarmonyPrefix]
			[HarmonyPatch(typeof(AreaMgr), "Step")]
			public static bool ThrottleAreaMgr(ref float dt)
			{
				return _areaThrottle.Check(ref dt);
			}

			[HarmonyPrefix]
			[HarmonyPatch(typeof(ThingMgr), "Render")]
			public static bool PerformanceFIx(ThingMgr __instance, float dt)
			{
				if (!_info.Enabled)
					return true;

				foreach (var keyValuePair in __instance.NpcList)
				{
					if (keyValuePair != null && keyValuePair.IsValid && keyValuePair.AtG &&
					(!World.Instance.map.IsInDark(keyValuePair.Key)
					|| keyValuePair.ThingType == g_emThingType.Npc && (keyValuePair.IsPlayerThing || keyValuePair.EnemyType == g_emEnemyType.Attacker)))
					{

						keyValuePair.Render(dt);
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