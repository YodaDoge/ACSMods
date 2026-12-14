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
	public class DisableAnimalToMonster : Mod
	{
		public override Meta Info => _info;
		private static Meta _info = new Meta("DisableAnimalToMonster", "Disable Animal to Monster mutation", false);

		private static bool _doPause = false;

		public DisableAnimalToMonster(bool defaultEnabled) : base(defaultEnabled)
		{
		}

		[HarmonyPatch]
		public static class Patch
		{
			[HarmonyPrefix]
			[HarmonyPatch(typeof(Npc), "CheckIfMakeSelfToEliteEnemey")]
			public static bool WorldStep()
			{
				return !_info.Enabled;
			}

		}
	}
}