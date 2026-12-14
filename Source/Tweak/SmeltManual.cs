using ACS_Yoda_Tweaks;
using HarmonyLib;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using XiaWorld;


public class SmeltManual : Mod
{
	public override Meta Info => _info;
	private static Meta _info = new Meta("SmeltManual", "Smelt After Transcribe", false);

	public SmeltManual(bool defaultEnabled) : base(defaultEnabled)
	{
	}

	[HarmonyPatch]
	public static class SmeltManualPatch
	{
		[HarmonyPostfix]
		[HarmonyPatch(typeof(JobCangJingGe), "OnLeaveJob")]
		public static void MeltWhenDone(JobCangJingGe __instance, KStateQUnit unit)
		{
			if (!_info.Enabled) 
				return;

			var itemId = (__instance.CMD as CommandCangJingGe).itemid;
			var itm = ThingMgr.Instance.FindThingByID(itemId) as ItemThing;
			CommandMgr.Instance.AddCommand("Melting", itm);
		}
	}
}

