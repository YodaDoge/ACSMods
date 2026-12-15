using HarmonyLib;
using Newtonsoft.Json;
using SevenZip;
using System;
using System.IO;
using System.Reflection;
using UnityEngine;
using XiaWorld;
using XiaWorld.SaveLoad;
using XiaWorld.ThingStep;

namespace ACS_Yoda_Tweaks
{
	[HarmonyPatch]
	public static class InMemoryLoad
	{
		[HarmonyTargetMethod]
		public static MethodBase TargetMethod()
		{
			MethodInfo method = AccessTools.Method(typeof(SaveMgr), nameof(SaveMgr.Load), new Type[] { typeof(string), typeof(bool), typeof(int) });
			return method.MakeGenericMethod(typeof(SL_GAME));
		}
		public static bool Prefix(ref string path, ref bool zip, ref int head, ref SL_GAME __result)
		{
			if (GameMain.Instance.TeachMode || !string.IsNullOrEmpty(GameWatch.Instance.LoadTeachKey))
			{
				return true;
			}
			try
			{
				string str1 = GFileUtil.LocateFile($"/saves/{path}.save");

				int len = 0;
				SaveMgr.SaveHead fileHead = GameUlt.GetFileHead(str1, out len);
				head = Mathf.Max(len, head);

				bool useZip = !fileHead.T && !WorldDebugValue.ReadOSave;
				Mod.AddLog("Using zip " + useZip);
				using (FileStream fs = File.OpenRead(str1))
				{
					using (MemoryStream memStream = new MemoryStream())
					{
						if(useZip)
							SevenZipHelper.Unzip(fs, memStream, head);

						memStream.Seek(0, SeekOrigin.Begin);

						using (StreamReader streamReader = useZip ? new StreamReader(memStream) : new StreamReader(fs))
						{
							if (!useZip)
							{
								byte[] buffer1 = new byte[len];
								fs.Read(buffer1, 0, len);
							}

							char[] buffer = new char[1];
							streamReader.Read(buffer, 0, 1);
							if (buffer[0] == 'v')
							{
								streamReader.ReadLine();
								__result = JsonConvert.DeserializeObject<SL_GAME>(streamReader.ReadToEnd(), GameWatch.JsonSetting);
							}
							else
								__result = JsonConvert.DeserializeObject<SL_GAME>(buffer[0].ToString() + streamReader.ReadToEnd(), GameWatch.JsonSetting);
						}
					}
				}

			}
			catch (Exception ex)
			{
				Mod.AddLog(ex.ToString());
			}
			Mod.AddLog("loaded from mem " + (__result != null));
			return __result == null;
		}
	}

}
