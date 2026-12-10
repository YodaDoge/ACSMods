using HarmonyLib;
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Reflection;
using System.Text;
using UnityEngine;
using XiaWorld;
using XiaWorld.LSBTree;

namespace ACS_Yoda_Tweaks
{
	public partial class CultivationTweaks : Mod
	{
		public override Meta Info => _info;
		private static Meta _info = new Meta("CultivationTweaks", "Meditation and Cultivation Tweaks", false);

		private const float MinStable = 50.3f;
		private const float MaxStable = 70f;
		private const float MinBC = MinStable; //+45 with divinity = 100

		private static bool _pauseAfterLoad = false;

		private static bool NeedsRest(Npc npc, int offset = 0)
		{
			return npc.Needs.GetNeedValue(g_emNeedType.Rest) <= 36 + offset;
		}

		public CultivationTweaks(bool defaultEnabled) : base(defaultEnabled)
		{
		}
		private static bool frist = true;

		internal static void CancelMeditation(Npc npc)
		{
			npc.JumpOutFromBuilding(true);
			npc.JobEngine.InterruptJob();
		}


		[HarmonyPatch]
		public static partial class Patch
		{
			[HarmonyPostfix]
			[HarmonyPatch(typeof(ToilAbsorbLing), "OnEnterToil")]
			public static void UseSpiritRootSympathyWhileMeditation(ToilAbsorbLing __instance, KStateQUnit unit)
			{
				if (!_info.Enabled) return;

				if (__instance.Job.CMD.def.Param == 6)
				{
					__instance.npc.SetSpecialFlag(g_emNpcSpecailFlag.FLAG_PRACTIVING);
				}
			}

			[HarmonyPostfix]
			[HarmonyPatch(typeof(ToilAbsorbLing), "OnLeaveToil")]
			public static void UseSpiritRootSympathyWhileMeditation_Exit(ToilAbsorbLing __instance, KStateQUnit unit)
			{
				//we might have the flag from a previous session with this module active, so we clean it up
				if (__instance.Job.CMD.def.Param == 6 && __instance.npc.HasSpecialFlag(g_emNpcSpecailFlag.FLAG_PRACTIVING))
				{
					//does nothing if flag doesnt exist, 
					__instance.npc.SubSpecialFlag(g_emNpcSpecailFlag.FLAG_PRACTIVING);
				}
				__instance.npc.JumpOutFromBuilding(true);
			}

			[HarmonyPostfix]
			[HarmonyPatch(typeof(JobBrokenNeck), "OnLeaveJob")]
			[HarmonyPatch(typeof(JobAbsorbLing), "OnLeaveJob")]
			public static void OnLeaveBreakthrough(JobBase __instance, KStateQUnit unit) //why?
			{
				__instance.Worker.JumpOutFromBuilding(true);
			}

			[HarmonyPostfix]
			[HarmonyPatch(typeof(ToilAbsorbLing), "OnStepToil")]
			public static void AutoCancelMeditation(ToilAbsorbLing __instance, float dt, KStateQUnit unit, MagicDef ___magic)
			{
				if (!_info.Enabled)
					return;

				var npc = __instance.npc;
				if (!npc.IsPlayerThing || ___magic?.Name != "ClosedDoor" || npc.GongKind != g_emGongKind.Dao || npc.PropertyMgr.Practice.GongStateLevel == g_emGongStageLevel.God2)
					return;

				if (npc.Needs.GetNeedValue(g_emNeedType.MindState) < GetMinMindState(npc)
								|| npc.PropertyMgr.Practice.TouchNeck)
				{
					CancelMeditation(npc);
				}
			}

			[HarmonyPostfix]
			[HarmonyPatch(typeof(ToilPracticeSkill), "OnStepToil")]
			public static void CancelPracticeForBreakthrough(ToilPracticeSkill __instance, float dt, KStateQUnit unit)
			{
				if (!_info.Enabled)
					return;
				var npc = __instance.npc;
				if (__instance.npc.PropertyMgr.Practice.PracticeMode != g_emPracticeBehaviourKind.None
					|| npc.PropertyMgr.Practice.GongStateLevel >= g_emGongStageLevel.God2)
					return;

				if(__instance.npc.PropertyMgr.Practice.TouchNeck
					&& HasManaForNeck(npc)
					&& IsFreeChanceNeck(__instance.npc.PropertyMgr.Practice.CurNeck))
				{
					npc.JumpOutFromBuilding(true);
					__instance.npc.JobEngine.InterruptJob(forceSuccess: true);
				}
			}

			[HarmonyPostfix]
			[HarmonyPatch(typeof(ToilPractice), "OnStepToil")]
			public static void AutoCancelCultivation(ToilPractice __instance, float dt, KStateQUnit unit)
			{
				if (!_info.Enabled)
					return;
				var npc = __instance.npc;

				if (__instance.npc.PropertyMgr.Practice.PracticeMode != g_emPracticeBehaviourKind.None
					|| NeedsRest(__instance.npc, 10)  //cultivation fills sleep need
					|| npc.PropertyMgr.Practice.GongStateLevel >= g_emGongStageLevel.God2)
					return;

				if (__instance.npc.PropertyMgr.Practice.TouchNeck
					|| __instance.npc.Needs.GetNeedValue(g_emNeedType.MindState) < GetMinMindState(__instance.npc))
				{
					npc.JumpOutFromBuilding(true);
					__instance.npc.JobEngine.InterruptJob(forceSuccess: true);
				}
			}

		}
	}
}