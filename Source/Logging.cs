using FairyGUI;
using HarmonyLib;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using UnityEngine;
using UnityEngine.SceneManagement;
using XiaWorld;
using static ACS_Yoda_Tweaks.Mod;

namespace ACS_Yoda_Tweaks
{
	internal static class Logging
	{
		public static void ShowMessage(string text, string title = null)
		{
			var msg = Wnd_Message.Show(text, title: title ?? ACS_Yoda_Tweaks.ModName, txt: text, bnt: 1, mode: 0);
			if (IsYodaMachine)
			{
				GUIUtility.systemCopyBuffer = text;// Log.ToString();
			}
		}

		private static void ShowConflictMessage(string location)
		{
			if (location == null)
				location = typeof(Harmony).Assembly.Location;

			var txtWarn = $"Outdated Harmony version\nOpen Readme?";

			var modId = Path.GetDirectoryName(location).Split(new char[] { '\\' }, StringSplitOptions.RemoveEmptyEntries).Last();
			var workShopURL = ACS_Yoda_Tweaks.RootWorkshopUrl + modId;
			if (!int.TryParse(modId, out int result))
				workShopURL = location;

			var msg = Wnd_Message.Show("Prompt", title: ACS_Yoda_Tweaks.ModName, txt: txtWarn, bnt: 2, mode: 0, act: x =>
			{
				if (x == "1")
				{
					Application.OpenURL(ACS_Yoda_Tweaks.HarmonyConflictReadme);
					GUIUtility.systemCopyBuffer = workShopURL;
					MainManager.Instance.Pause();
				}
			});
		}

		public static void WarnIfHarmonyConflict()
		{
			try
			{
				var usedHarmonyAssembly = typeof(Harmony).Assembly.GetName();
				if (usedHarmonyAssembly.Version < new Version(2, 2, 1, 0))
				{
					var location = typeof(Harmony).Assembly.Location;
					ShowConflictMessage(location);
					KLog.Dbg("Outdated Harmony at " + location);
				}
			}
			catch (Exception ex)
			{
				KLog.Dbg(ex.ToString());
			}
		}

		[HarmonyPatch]
		public static class Patch
		{
			[HarmonyPrefix]
			[HarmonyPatch(typeof(ToilIdle), "OnStepToil")]
			public static void ShowDebugLog(ToilIdle __instance, float dt, KStateQUnit unit)
			{
				var npc = __instance.npc;
				if (npc.Race.RaceType == g_emNpcRaceType.Animal || npc.Camp == XiaWorld.Fight.g_emFightCamp.Player)
					return;
				KLog.Dbg($"{__instance.npc?.GetName()} j {__instance.npc.Key} c {__instance.npc.JobEngine}");
			}

			[HarmonyPostfix]
			[HarmonyPatch(typeof(Wnd_GameMain), "__clickGamePlayMenu")]
			public static void ShowDebugLog(EventContext context, Wnd_GameMain __instance)
			{
				if (!IsYodaMachine)
					return;
				GButton gButton = (GButton)context.data;

				if (gButton.name == "pause" && UnityEngine.Input.GetKey(KeyCode.LeftAlt))
				{
					var pnl = Wnd_GameMain.Instance.PanelThingInfo;
					var thing = UILogicMode_Select.Instance.CurSelectThing;

					if (thing != null)
					{
						if (thing is Npc npc)
						{
							AddLog($"stage {npc.Camp} da {npc.JobEngine.CurJob?.ToString()} toil {npc.JobEngine.CurJob?.GetCurToil()?.ToString()}");
						}
						else if (thing is ItemThing it)
							AddLog($"{thing.def.Name} {thing.TagData.CheckTag("_WearAble")} {thing.Camp} {thing.Rate}  {thing.def.Item.Equip.NeedSex} ");
						else if (thing is BuildingThing b)
						{
							AddLog($"{thing.def.Name} {b.BuildingState} {b.Key}");
						}
					}
				}
				if (gButton.name == "pause" && UnityEngine.Input.GetKey(KeyCode.LeftShift))
				{
					//PerformanceMod.PerformancePatch.Log();
					LogAllBehaviours();
				}

				if (gButton.name == "pause" && UnityEngine.Input.GetKey(KeyCode.LeftControl))
				{
					//PerformanceMod.LogMeasurePerformance();
					ShowLog();
					//var key = GridMgr.Inst.Pos2Grid(new Vector3(1, 1, 0));
					//var t = World.Instance.map.Things.GetThingsAtGrid(key);
					//AddLog($"t at key{key} c: {t?.Count}");
				}
			}

			private static void LogCOmmands()
			{
				try
				{
					StringBuilder sb = new StringBuilder();
					var cmds = CommandMgr.Instance.GetSaveData().CMDs.GroupBy(x => x.CommandType).OrderByDescending(x => x.Count());
					sb.AppendLine($"Orphaned Commands");
					foreach (var type in cmds)
					{
						sb.AppendLine($"{type.Key}  {type.Count()}");
						foreach (var cmd in type)
						{
							var cmdCount = CommandMgr.Instance.GetCommandsAtThing(cmd.OwnerThing).Sum(x => x.Value?.Count);
							if (cmd.OwnerThing.Key != 0)
								continue;

							sb.AppendLine($"{cmd.OwnerThing?.GetName()} Id {cmd.OwnerThing?.ID} key {cmd.OwnerThing?.Key} remote {cmd.OwnerThing?.IsInRemote}");
						}
					}
					AddLog(sb.ToString());
				}
				catch (Exception ex)
				{
					ShowLog(ex.ToString());
				}
			}

			private static void LogAllBehaviours()
			{
				List<MonoBehaviour> addToList = new List<MonoBehaviour>();
				for (int i = 0; i < SceneManager.sceneCount; i++)
				{
					foreach (var gameObject in SceneManager.GetSceneAt(i).GetRootGameObjects())
					{
						addToList.AddRange(gameObject.GetComponentsInChildren<MonoBehaviour>(false));
					}
				}

				string str = $"Total Behaviours {addToList.Count} \n";
				var grouped = addToList.GroupBy(x => x.GetType()).OrderBy(x => x.Count()).ToList();
				grouped.ForEach(x => str += $"{x.Key.Name} {x.Count()}\n");
				AddLog(str);
			}
		}
	}
}
