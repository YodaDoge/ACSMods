using ACS_Yoda_Tweaks;
using HarmonyLib;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using UnityEngine;
using XiaWorld;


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
	}
}