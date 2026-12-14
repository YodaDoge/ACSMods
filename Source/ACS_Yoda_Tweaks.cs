using ACS_Yoda_Tweaks.AutoA2H;
using FairyGUI;
using HarmonyLib;
using ModLoaderLite;
using ModLoaderLite.Config;
using Mono.Cecil;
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
	public class ACS_Yoda_Tweaks
	{
		private static List<Meta> mods;

		private static List<Meta> GetDefaults() => new List<Meta>()
		{
			//Pure fixes 
			//new SpiritAnimalPlayFix().Info,
			//new ShowArtifactCraftingResult().Info, 
			//new LookForDummy().Info,
			
			//QoL
			//new A2H_SortOrder().Info, 
			//new HandworkPriority().Info,
			//new CopyBuildThing(true).Info,
			new CultivationTweaks(true).Info,
			new ReactiveDisciples(true).Info,
			new RightClick(true).Info,
			new MindfulDresser(true).Info,

			//default off
			new A2H(false).Info,
			new AutoPause(false).Info,
			new AutoTalismanToggle(false).Info,
			new AmbientLightMod(false).Info,
			new MasterNoBreakGuard(false).Info,
			new DisableAnimalToMonster(false).Info,
			new ShowManual(false).Info,
			new ImmortalSaveLoad(false).Info,
			new Everywhere(false).Info,
			new NoClickSocial(false).Info,
			new OneClickInterrogate(false).Info,
			new FogRemover(false).Info,
			new EmptyPrio(false).Info,
			new PerformanceMod(false).Info,
			new PolicyEventTimer(false).Info,
			new SmeltManual(false).Info,
			new SimulateAttainmentModifiers(false).Info,
		};

		private const string ConfigName = "ACS_Yoda_Tweaks";
		public static bool IsYodaMachine => Environment.MachineName == "YODADOGE";
		public static string ModName = "Yoda's Tweaks and Fixes";
		public static string RootWorkshopUrl = @"https://steamcommunity.com/sharedfiles/filedetails/?id=";
		public static string HarmonyConflictReadme = @"https://github.com/YodaDoge/ACSMods?tab=readme-ov-file#harmony-warning";

		public static void OnInit()
		{
			WarnIfHarmonyConflict();
		}

		public static void OnLoad()
		{
			var file = KLog.logFilePath;
			if (IsYodaMachine)
			{
				try
				{
					using (var stream = new FileStream(
							file,
							FileMode.Open,
							FileAccess.Read,
							FileShare.ReadWrite))
					using (var reader = new StreamReader(stream, Encoding.UTF8))
					{
						string content = reader.ReadToEnd();
						if (content.Contains("at HarmonyLib.PatchClassProcessor.ReportException"))
							ShowMessage("One or more mods failed to apply ");
					}
				}
				catch (Exception ex)
				{
					ShowMessage(ex.ToString());
				}
			}


			//loading another save might reset the subscription. manual unsubscribe to avoid double subscribe
			Configuration.Unsubscribe(OnSave);
			Configuration.Subscribe(OnSave);

			mods = mods ?? GetDefaults();
			LoadSavedConfig();
		}

		public static void ShowMessage(string text, string title = null)
		{
			var msg = Wnd_Message.Show(text, title: title ?? ModName, txt: text, bnt: 1, mode: 0);
			msg.width += 1080;
			if (IsYodaMachine)
			{
				msg.width = 2000;
				GUIUtility.systemCopyBuffer = text;// Log.ToString();
			}
		}

		private static void ShowConflictMessage(string location)
		{
			if (location == null)
				location = typeof(Harmony).Assembly.Location;

			var txtWarn = $"Outdated Harmony version\nOpen Readme?";

			var modId = Path.GetDirectoryName(location).Split(new char[] { '\\' }, StringSplitOptions.RemoveEmptyEntries).Last();
			var workShopURL = RootWorkshopUrl + modId;
			if (!int.TryParse(modId, out int result))
				workShopURL = location;

			var msg = Wnd_Message.Show("Prompt", title: ModName, txt: txtWarn, bnt: 2, mode: 0, act: x =>
			{
				if (x == "1")
				{
					Application.OpenURL(HarmonyConflictReadme);
					GUIUtility.systemCopyBuffer = workShopURL;
					MainManager.Instance.Pause();
				}
			});
		}

		private static void WarnIfHarmonyConflict()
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

		public static void OnSave()
		{
			//this is an in memory save. Actually persistence only if user saves the game.
			foreach (var item in mods)
			{
				var checkState = Configuration.GetCheckBox(ConfigName, item.Name);
				item.Enabled = checkState;
			}

			MLLMain.AddOrOverWriteSave(ConfigName, mods.ToDictionary(key => key.Name, va => va.Enabled));
			bool v = MLLMain.AddOrOverWriteSave(A2H.Name, A2H.AutoNPC);
			MessageIgnore.Save();
		}

		private static void LoadSavedConfig()
		{
			Dictionary<string, bool> config = MLLMain.GetSaveOrDefault<Dictionary<string, bool>>(ConfigName) ?? new Dictionary<string, bool>();
			foreach (var mod in mods)
			{
				if (config.TryGetValue(mod.Name, out bool enabled))
				{
					mod.Enabled = enabled;
				}
				else if (IsYodaMachine)
					mod.Enabled = true;

				//add does nothing if checkbox already exists
				Configuration.AddCheckBox(ConfigName, mod.Name, mod.Description, mod.Enabled);

				Configuration.SetCheckBox(ConfigName, mod.Name, mod.Enabled);
			}

			var a2h = MLLMain.GetSaveOrDefault<Dictionary<int, List<string>>>(AutoA2H.A2H.Name);
			A2H.InitNpcCache(a2h);
			MessageIgnore.Load();
		}

		[HarmonyPatch]
		public static class Patch
		{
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
							AddLog($"stage {npc.PropertyMgr.Practice?.GongStateLevel} Neck {npc.PropertyMgr.Practice?.CurNeck?.Kind} touchy {npc.PropertyMgr.Practice.TouchNeck}");
						else if (thing is ItemThing it)
							AddLog($"{thing.def.Name} {thing.TagData.CheckTag("_WearAble")} {thing.Camp} {thing.Rate}  {thing.def.Item.Equip.NeedSex} ");
						else if (thing is BuildingThing b)
						{
							AddLog($"{thing.def.Name} ");
						}
					}
				}
				if (gButton.name == "pause" && UnityEngine.Input.GetKey(KeyCode.LeftShift))
					LogAllBehaviours();

				if (gButton.name == "pause" && UnityEngine.Input.GetKey(KeyCode.LeftControl))
				{
					try
					{
						ShowLog();
					}
					catch (Exception ex)
					{
						ShowLog(ex.ToString());
					}
					//var key = GridMgr.Inst.Pos2Grid(new Vector3(1, 1, 0));
					//var t = World.Instance.map.Things.GetThingsAtGrid(key);
					//AddLog($"t at key{key} c: {t?.Count}");

					//PerformanceMod.PerformancePatch.Log();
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
