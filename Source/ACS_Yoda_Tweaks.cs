using ACS_Yoda_Tweaks.AutoA2H;
using FairyGUI;
using HarmonyLib;
using ModLoaderLite;
using ModLoaderLite.Config;
using Mono.Cecil;
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using UnityEngine;
using UnityEngine.SceneManagement;
using XiaWorld;
using XiaWorld.SaveLoad;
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
		public static bool IsYodaMachine = Environment.MachineName == "YODADOGE";
		public static string ModName = "Yoda's Tweaks and Fixes";
		public static string RootWorkshopUrl = @"https://steamcommunity.com/sharedfiles/filedetails/?id=";
		public static string HarmonyConflictReadme = @"https://github.com/YodaDoge/ACSMods?tab=readme-ov-file#harmony-warning";

		public static void OnInit()
		{
			Logging.WarnIfHarmonyConflict();
			if (GameMain.Instance != null)
			{
				AddLog("INIT " + GameMain.Instance.LoadFile);
			}
			else
			{
				AddLog("INIT empty");
			}
		}

		public static void OnLoad()
		{

			if (IsYodaMachine && LuaMgr.Instance != null)
			{
				var sl = new SL_GAME();
				LuaMgr.Instance.Save(sl);
				ShowMessage(sl.ModSave);
			}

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
			PerformanceMod.Save();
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
			PerformanceMod.Load();
		}

		[HarmonyPatch]
		public static class LuadModData
		{
			[HarmonyPostfix]
			[HarmonyPatch(typeof(LuaMgr), "Load")]
			public static void AfterLuaLoad(SL_GAME data)
			{
				//doLoad
			}

			[HarmonyPostfix]
			[HarmonyPatch(typeof(LuaMgr), "Save")]
			public static void AfterLuaLoad(SL_GAME data)
			{
				//do save
			}
		}
	}
}
