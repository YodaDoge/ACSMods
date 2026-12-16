using ACS_Yoda_Tweaks;
using FairyGUI;
using HarmonyLib;
using Steamworks;
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using UnityEngine;
using XiaWorld;
using XiaWorld.UI.InGame;


public class ShendaoTweak : Mod
{
	public override Meta Info => _info;
	private static Meta _info = new Meta("ShendaoTweak", "alwaysON", false);

	public ShendaoTweak(bool defaultEnabled) : base(defaultEnabled)
	{
	}

	[HarmonyPatch]
	public static class Patch
	{
		private static IFormatProvider _culture = NumberFormatInfo.CurrentInfo;
		[HarmonyPostfix]
		[HarmonyPatch(typeof(Wnd_GodWishCheck), "OnShowUpdate")]
		public static void FormatWishNumbers(Wnd_GodWishCheck __instance, object[] objs, UI_WindowGodWishCheck ___UIInfo, int ___costFaith, int ___getPopulation)
		{
			var orig = ___UIInfo.m_n63.tooltips;
			if (string.IsNullOrEmpty(orig))
				return;
			string result = FormatNumbers(orig);
			result += $"\nBelief per Resident: {(___costFaith / ___getPopulation).ToString("N0", _culture)}";
			___UIInfo.m_n63.tooltips = result;

		}

		[HarmonyPostfix]
		[HarmonyPatch(typeof(GodPractice), "CheckLevelData")]
		public static void FormatBuildingNumber(string name, int level, ref string msg, int ring = 0)
		{
			if (string.IsNullOrEmpty(msg))
				return;
			msg = FormatNumbers(msg);
		}

		private static string FormatNumbers(string orig)
		{
			return Regex.Replace(orig, @"\d+", match =>
			{
				return long.Parse(match.Value).ToString("N0", _culture);
			});
		}
	}
}