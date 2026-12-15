using FairyGUI;
using HarmonyLib;
using JP;
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Reflection;
using System.Runtime.Remoting.Contexts;
using System.Security.Cryptography;
using System.Text;
using UnityEngine;
using XiaWorld;
using XiaWorld.UI.InGame;

namespace ACS_Yoda_Tweaks
{
	public class RightClick : Mod
	{
		public override Meta Info => _info;
		private static Meta _info = new Meta("RightClick", "Rightclick Support", true);

		private static bool _pauseAfterLoad = false;

		public RightClick(bool defaultEnabled) : base(defaultEnabled)
		{
		}

		[HarmonyPatch]
		public static class Patch
		{
			[HarmonyPrefix]
			[HarmonyPatch(typeof(XiaWorld.UILogicMgr), nameof(XiaWorld.UILogicMgr.OnMapClick))]
			public static bool OnWorldClick(XiaWorld.UILogicMgr __instance, Vector3 pos, int key, int bnt)
			{
				if (!OnSchoolMap)
					return true;

				if (bnt != 1)
					return true;

				var me = (UILogicMgr.Instance.GetCurMode() as UILogicMode_Select)?.CurSelectThing as Npc;
				if (me == null || me.FightBody.IsFighting)
					return true;

				Collider2D[] array = Physics2D.OverlapPointAll(pos, 1024);
				Collider2D[] array2 = array;

				if (me.IsRealPlayerThing)
				{
					foreach (Collider2D collider2D in array2)
					{
						if (collider2D != null)
						{
							Npc npc = collider2D.GetComponentInParent<NpcView>().npc;
							if (npc.IsSelectAble && !npc.IsRealPlayerThing && !npc.FightBody.IsFighting && npc.IsSmartRace)
							{
								GameWatch.Instance.PlayUIAudio("Sound/UI/clicknpc");
								me.AddCommand("TryTalk", npc);
								ReactiveDisciples.TryCancelJob(me);
								return false;
							}
						}
					}
				}
				bool keepWOrking = HandleItems(key, me);
				if (!keepWOrking)
				{
					return false;
				}

				if (!me.IsLingShou && me.Race.RaceType == g_emNpcRaceType.Animal && me.Camp == XiaWorld.Fight.g_emFightCamp.Player)
				{
					AreaBase areaBase = AreaMgr.Instance.CheckArea(key, "Breeding");
					if (areaBase is AreaBreeding areaBreeding &&
						WorldMgr.Instance.curWorld.map.Things.GetPlayerActiveNpcs(g_emNpcRaceType.Animal)
																.Count(x => x.BrAnimalData.BAreaID == areaBreeding.ID) < areaBreeding.m_lisGrids.Count)
					{
						me.BrAnimalData.BAreaID = areaBreeding.ID;
						GameWatch.Instance.PlayUIAudio("Sound/UI/click");
						return false;
					}
				}

				return true;
			}

			private static bool HandleItems(int key, Npc me)
			{
				var playerNpc = me.IsRealPlayerThing && me.Race.RaceType == g_emNpcRaceType.Wisdom;
				var items = World.Instance.map.Things.GetThingsAtGrid(key);
				if (items == null)
					return true;
				foreach (var thing in items)
				{
					if (thing == null)
						continue;
					if (playerNpc && thing is ItemThing itm && (itm.Camp == XiaWorld.Fight.g_emFightCamp.Player || itm.Camp == XiaWorld.Fight.g_emFightCamp.None))
					{
						me.AddCommand("EquipItem", itm);
						ReactiveDisciples.TryCancelJob(me);
						GameWatch.Instance.PlayUIAudio("Sound/UI/click");
						return false;
					}
					else if (thing is BuildingThing building)
					{
						//AddLog(building.def.Name);
						if (building.def.Name == "Building_BookShelf_CangJing" && !me.IsVistor)
						{
							if (me.CanDoMagic() && me.Rank == g_emNpcRank.Disciple && me.GongKind == g_emGongKind.Dao)
								Wnd_CangJingGeWindow.Instance.Show(building, 1, me);
						}
						else if ((playerNpc || me.IsVistor) && building.BuildingState >= g_emBuildingState.Working && building.TagData.CheckTag("Practice") > 0)
						{
							if (building.CheckOwner(me))
							{
								AddLog("hgreasher");
								return false;
							}

							var isBed = building.def.Building.IsBed > 0;
							if (building.Owners?.Count > 0)
							{
								foreach (var o in building.Owners.ToArray())
								{
									if (isBed)
										o.SetBed(null);
									else
										o.SetPracticePlace(null);
								}
							}

							if (isBed)
								me.SetBed(building);
							else if (me.Rank == g_emNpcRank.Disciple)
								me.SetPracticePlace(building);

							GameWatch.Instance.PlayUIAudio("Sound/UI/click");
							return false;
						}
					}
				}

				return true;
			}
		}
	}
}
