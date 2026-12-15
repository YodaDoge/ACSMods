using FoW;
using HarmonyLib;
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Reflection;
using System.Text;
using UnityEngine;
using XiaWorld;

namespace ACS_Yoda_Tweaks
{
	public class FogRemover : Mod
	{
		public override Meta Info => _info;
		private static Meta _info = new Meta("FogRemover", "Remove Map Fog", false);

		private static bool _doPause = false;

		public FogRemover(bool defaultEnabled) : base(defaultEnabled)
		{
		}
		private const string PreventFogInit = "PreventFogInit";

		internal static void Save()
		{
			MyConfig.Put(PreventFogInit, _info.Enabled);
		}

		[HarmonyPatch]
		public static class Patch
		{
			private static Map revealedMap;

			[HarmonyPostfix]
			[HarmonyPatch(typeof(World), "Step")]
			public static void WorldStep(float dt)
			{
				if (!_info.Enabled || revealedMap == World.Instance.map || !World.Instance.IsStart)
					return;

				revealedMap = World.Instance.map;
				MapRender.Instance.Fog.clearFog = true;
				World.Instance.map.SetNoFog();
			}

			[HarmonyPostfix]
			[HarmonyPatch(typeof(FogOfWar), "Start")]
			public static void AutoFog(FogOfWar __instance)
			{
				if (IsYodaMachine)
					__instance.multithreaded = false;
				__instance.multithreaded = !_info.Enabled; //disable multithread in start. not big impract but should prevent thread creation
			}
			private static bool _fristLog = true;


			[HarmonyPrefix]
			[HarmonyPatch(typeof(BuildingView), "TrunOnFogVision")]
			public static bool DisableFowUnitInstantiation()
			{
				//MLL settings are loaded after this method is called. For this to work we need to load flag from somewhere else manually
				if (MyConfig.MyPayload.TryGetValue(PreventFogInit, out object result))
				{
					if (_fristLog && (bool)result)
					{
						_fristLog = false;
					}
					return false;
				}

				return true;
			}
		}
	}
}