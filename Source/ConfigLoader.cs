using HarmonyLib;
using System;
using System.Collections.Generic;
using System.IO;
using XiaWorld;
using static ACS_Yoda_Tweaks.Mod;

namespace ACS_Yoda_Tweaks
{
	internal static class MyConfig
	{
		private static readonly string savePath = Path.Combine(Directory.GetCurrentDirectory(), "saves");
		private static readonly string configPath = Path.Combine(savePath, "YodaTweaksConfig");
		private static string GetConfigFilePath()
		{
			return Path.Combine(configPath, GameWatch.Instance.LoadFile + ".json");
		}

		public static Dictionary<string, object> MyPayload = new Dictionary<string, object>();
		public static void Put(string key, object val)
		{
			MyPayload[key] = val;
		}

		[HarmonyPatch]
		public static class Patch
		{
			[HarmonyPrefix]
			[HarmonyPatch(typeof(MainManager), "Load")] //right before all MGR get loaded
			public static void Load()
			{
				try
				{
					MyPayload = new Dictionary<string, object>();
					if (GameMain.Instance != null && !string.IsNullOrEmpty(GameMain.Instance.LoadFile))
					{
						var path = GetConfigFilePath();
						if (File.Exists(path))
						{
							var text = File.ReadAllText(GetConfigFilePath());
							MyPayload = Newtonsoft.Json.JsonConvert.DeserializeObject<Dictionary<string, object>>(text);
						}
					}
				}
				catch (Exception ex)
				{
					ShowMessage(ex);
				}
			}
		}
		public static void Save()
		{
			try
			{
				var path = GetConfigFilePath();

				var val = Newtonsoft.Json.JsonConvert.SerializeObject(MyPayload);
				if (!Directory.Exists(configPath))
					Directory.CreateDirectory(configPath);
				File.WriteAllText(path, val);
			}
			catch (Exception ex)
			{
				ShowMessage(ex);
			}
		}

		private static bool IsLegitFile()
		{
			return File.Exists(Path.Combine(savePath, GameMain.Instance.LoadFile.EndsWith(".save") ? GameMain.Instance.LoadFile : GameMain.Instance.LoadFile + ".save"));
		}

	}
}