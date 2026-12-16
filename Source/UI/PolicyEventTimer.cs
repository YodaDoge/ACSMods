using FairyGUI;
using HarmonyLib;
using KTV;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using UnityEngine;
using XiaWorld;
using XiaWorld.UI.InGame;
using static XiaWorld.AuctionData;
using static XiaWorld.OutspreadMgr;

namespace ACS_Yoda_Tweaks
{
	public class PolicyEventTimer : Mod
	{
		public override Meta Info => _info;
		private static Meta _info = new Meta("AgencyEventTimer", "Show next policy event time", true);

		private static bool _pauseAfterLoad = false;

		public PolicyEventTimer(bool defaultEnabled) : base(defaultEnabled)
		{
		}

		[HarmonyPatch]
		public static class Patch
		{
			[HarmonyPostfix]
			[HarmonyPatch(typeof(Wnd_OpenOutsWindow), "SetFouse")]
			public static void FocusUpdate(Wnd_OpenOutsWindow __instance, EventContext context, ref OutspreadMgr.Region ___region)
			{
				ShowNextEventTime(__instance, ___region);
			}

			static int fontSize = 0;

			static Throttle t = new Throttle(0.1f);

			[HarmonyPostfix]
			[HarmonyPatch(typeof(Wnd_QuickCityWindow), "OnUpdate")]
			public static void QuickWindowUpdate(Dictionary<string, UI_QuickCityItem> ___QuickCityDic) //when pressing K
			{
				if (t.Check(Time.deltaTime))
				{
					UpdateTimer(___QuickCityDic);
					OutspreadMgr.Instance.OnStep(0.0f);
				}
			}

			private static void UpdateTimer(Dictionary<string, UI_QuickCityItem> ___QuickCityDic)
			{
				foreach (var item in ___QuickCityDic)
				{
					try
					{
						OutspreadMgr.Region region = IManagerModule_LoopInterval<OutspreadMgr>.Instance.GetRegion(item.Key);
						item.Value.m_qingxiang.title = PolicyEventString(region, true);
						var txt = item.Value.m_qingxiang.GetTextField();
						txt.singleLine = false;
						if (fontSize == 0)
						{
							fontSize = txt.fontsize - 2;
						}
						txt.fontsize = fontSize;
						//txt.width = 150;
						txt.align = AlignType.Center;
						item.Value.m_qingxiang.tooltips = "Next event in " + GetTimeString(region); ;
					}
					catch (Exception ex)
					{
						//ShowMessage(ex);
					}
				}
			}

			[HarmonyPostfix]
			[HarmonyPatch(typeof(Wnd_OpenOutsWindow), "UpRegionPolicy")]
			public static void ShowNextEventTime(Wnd_OpenOutsWindow __instance, OutspreadMgr.Region region)
			{
				try
				{
					var btn = __instance.UIMain.m_qingxiang;

					OutspreadMgr.Instance.Step(0.00001f);
					string next = PolicyEventString(region);
					btn.title = next;
					//ShowMessage($"{region.DisplayName} using {region.Policy} next story in  {nextStory} days");
				}
				catch (Exception)
				{
				}
			}

			private static string PolicyEventString(Region region, bool lineBreak = false)
			{
				string next = OutspreadMgr.Instance.GetPolicyDef(region.Policy)?.DisplayName;
				next += lineBreak ? "\r\n" : " ";
				next += GetTimeString(region);
				return next;
			}

			private static string GetTimeString(Region region)
			{
				var nextStory = (region.RegionPolicy.lastPolicyTime + GetPolicyInterval(region)) - World.Instance.TolSecondD;
				if (nextStory > 180)
				{
					nextStory /= 600;
					return $"{nextStory:N1}d";
				}
				else
					return $"{nextStory:N0}s";
			}

			private static float specFocusInterval;
			private static float Policy_Interval_Scale;
			private static Dictionary<string, float> PolicyInterval;

			private static float GetPolicyInterval(Region region)
			{
				float num = 0f;
				num = ((!region.SpecialFocus) ? PolicyInterval[region.Policy ?? string.Empty] : specFocusInterval);
				return num * Policy_Interval_Scale;
			}

			[HarmonyPostfix]
			[HarmonyPatch(typeof(OutspreadMgr), "OnStep")]
			public static void ShowRegion(OutspreadMgr __instance, ref Dictionary<string, float> ___PolicyInterval, float ___specFocusInterval, float dt)
			{
				specFocusInterval = ___specFocusInterval;
				Policy_Interval_Scale = __instance.Policy_Interval_Scale;
				PolicyInterval = ___PolicyInterval;
			}

		}
	}
}