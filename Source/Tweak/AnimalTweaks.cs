using ACS_Yoda_Tweaks;
using HarmonyLib;
using System;
using System.Collections.Generic;
using UnityEngine;
using XiaWorld;
using XiaWorld.LSBTree;


public class AnimalIcognito : Mod
{
	public override Meta Info => _info;
	private static Meta _info = new Meta("AnimalIcognito", "Hide Tame Animal Names", false);

	public AnimalIcognito(bool defaultEnabled) : base(defaultEnabled)
	{
	}

	[HarmonyPatch]
	public static class Patch
	{
		[HarmonyPostfix]
		[HarmonyPatch(typeof(ThingHUD), "CheckShow")]
		public static void HideNames(Thing ___thing, ref bool __result)
		{
			if (!_info.Enabled || ___thing == null || !__result)
				return;

			if (___thing.ThingType != g_emThingType.Npc || ___thing.IsSelected || Input.GetKey(KeyCode.LeftAlt))
				return;

			var npc = ___thing as Npc;
			if (npc.Race.RaceType == g_emNpcRaceType.Animal && npc.Camp == XiaWorld.Fight.g_emFightCamp.Player)
				__result = false;
		}

		[HarmonyPrefix]
		[HarmonyPatch(typeof(JobBAnimalFree), "GetToilList")]
		public static bool DontKillYourself(JobFree __instance, ref List<ToilBase> __result)
		{
			if (__instance.Worker.Camp != XiaWorld.Fight.g_emFightCamp.Player)
				return true;
			var npc = __instance.Worker;
			int areaId = npc.BrAnimalData != null ? npc.BrAnimalData.BAreaID : 0;
			AreaBase areaById = AreaMgr.Instance.FindAreaByID(areaId);
			int targetGridKey = 0;
			int fallbackGridKey = 0;
			int tries = 0;
			var currentTemperature = npc.map.GetTemperature(npc.Key);
			var globalTemperature = npc.map.GetGlobleTemperature();
			float toleranceMax = npc.GetPropertySecond("ToleranceTMax");
			float toleranceMin = npc.GetPropertySecond("ToleranceTMin");
			float currentTempDistance = GetTemperatureDistanceFromTolerance(currentTemperature, toleranceMin, toleranceMax);
			float globalTempDistance = GetTemperatureDistanceFromTolerance(globalTemperature, toleranceMin, toleranceMax);
			bool anyOk = currentTempDistance == 0f || globalTempDistance == 0f;
			float referenceTemperature = currentTempDistance <= globalTempDistance
				? currentTemperature
				: globalTemperature;

			try
			{
				while (targetGridKey == 0 && tries <= 5)
				{
					if (areaById == null)
					{
						targetGridKey = npc.map.Terrain.RandomTerrain(npc.Key, (Func<TerrainDef, int, bool>)null, r: 3 + tries);
					}
					else
					{
						int tkey = areaById.RandomGrid();
						targetGridKey = npc.map.CheckPath(npc, tkey) != 0 ? tkey : -1;
					}
					if (targetGridKey > 0)
					{
						var targetTemperature = npc.map.GetTemperature(targetGridKey);
						float targetTempDistance = GetTemperatureDistanceFromTolerance(targetTemperature, toleranceMin, toleranceMax);
						if (anyOk && targetTempDistance > 0f)
						{
							targetGridKey = 0;
							tries++;
						}
						else if (!anyOk && targetTempDistance > 0f)
						{
							if (Math.Abs(targetTemperature - referenceTemperature) < 2f)
								fallbackGridKey = targetGridKey;
							targetGridKey = 0;
							tries++;
						}
					}
					else
					{
						targetGridKey = 0;
						tries++;
					}
				}
				if (targetGridKey == 0)
					targetGridKey = fallbackGridKey;
			}
			catch (Exception ex)
			{
				ShowMessage(ex);
			}

			List<ToilBase> toilList = new List<ToilBase>();
			if (targetGridKey > 0)
				toilList.Add((ToilBase)ToilGoto.GotoGrid(targetGridKey, g_emPathEndMode.OnPos));
			float len = 0.0f;
			string freeAni = GetFreeAni(npc.Race, out len);
			toilList.Add((ToilBase)new ToilIdle(len, ani: freeAni, anil: len));
			__result = toilList;
			return false;
		}

		private static float GetTemperatureDistanceFromTolerance(float temperature, float toleranceMin, float toleranceMax)
		{
			if (temperature < toleranceMin)
				return toleranceMin - temperature;
			if (temperature > toleranceMax)
				return temperature - toleranceMax;
			return 0f;
		}

		public static bool CheckTempOk(Npc npc, float temperature)
		{
			float toleranceMax = npc.GetPropertySecond("ToleranceTMax");
			float toleranceMin = npc.GetPropertySecond("ToleranceTMin");
			return GetTemperatureDistanceFromTolerance(temperature, toleranceMin, toleranceMax) == 0f;
		}

		private static string GetFreeAni(RaceDef race, out float len)
		{
			len = World.RandomRange(2f, 5f);
			if (race.FreeAnis != null && race.FreeAnis.Count > 0)
			{
				RaceDef.FreeAniData freeAni = race.FreeAnis[World.RandomRange(0, race.FreeAnis.Count)];
				len = freeAni.Length;
				return freeAni.Name;
			}
			if (race.FreeAni == null || race.FreeAni.Count == 0)
				return "Idle";
			len = race.FreeLength;
			return race.FreeAni[World.RandomRange(0, race.FreeAni.Count - 1)];
		}
	}
}