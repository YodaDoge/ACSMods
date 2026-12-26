using ACS_Yoda_Tweaks;
using FairyGUI;
using HarmonyLib;
using Light2D.Examples;
using System;
using System.Collections.Generic;
using UnityEngine;
using XiaWorld;
using XiaWorld.Fight;
using XiaWorld.Modifier;
using static ACS_Yoda_Tweaks.Mod;


public class NoClickSocial : Mod
{
	public override Meta Info => _info;
	private static Meta _info = new Meta("NoClickSocial", "Instant Favor & Interrogation", false);

	public NoClickSocial(bool defaultEnabled) : base(defaultEnabled)
	{
	}

	[HarmonyPatch]
	public static class Patch
	{
		private static Npc _target; //TODO: WeakReference

		[HarmonyPrefix]
		[HarmonyPatch(typeof(Wnd_JianghuTalk), "Talk")]
		public static void Postfix(Npc leftnpc, Npc rightnpc)
		{
			if (!_info.Enabled)
				return;
			try
			{
				_target = leftnpc;
				if (!leftnpc.IsSmartRace)
					return;

				JianghuMgr.Instance.KnowNpcAllData(leftnpc);
				var targetdata = JianghuMgr.Instance.GetKnowNpcData(leftnpc.JiangHuSeed);
				targetdata.favour = 100f;
				targetdata.UnlockHeart();

				foreach (KeyValuePair<int, JianghuMgr.JHNpcData> knowNpcDatum in JianghuMgr.Instance.KnowNpcData)
				{
					JianghuMgr.Instance.KnowNpcAllData(knowNpcDatum.Key);
				}
			}
			catch (Exception ex)
			{
				ShowMessage(ex);
			}
		}


		[HarmonyPostfix]
		[HarmonyPatch(typeof(Modifier_Vistor), "OnEnter")]
		public static void AddFiveMiracles(Modifier_Vistor __instance)
		{
			var npc = __instance.Mgr.me;
			npc.AddMood("NiceThing1", string.Empty);
			npc.AddMood("NiceThing1", string.Empty);
			npc.AddMood("NiceThing1", string.Empty);
			npc.AddMood("NiceThing1", string.Empty);
			npc.AddMood("NiceThing1", string.Empty);
		}

		public static void DropManual(Npc target)
		{
			JianghuNpcDef targetdef = JianghuMgr.Instance.GetJHNpcDataBySeed(_target.JiangHuSeed);
			if (targetdef.Esoterica != null)
			{
				ItemThing itemThing = null;
				if (!string.IsNullOrEmpty(targetdef.Esoterica.Name))
				{
					itemThing = ThingMgr.Instance.AddSysEsotericaItem(0, targetdef.Esoterica.Name, null);
				}
				else if (targetdef.Esoterica.Type != 0)
				{
					JianghuNpcSeed jianghuNpcSeed = JianghuMgr.JHNpcLocaltionSeed2Data(target.JiangHuSeed);
					g_emGongStageLevel gongLevel = (g_emGongStageLevel)Mathf.Max(1, jianghuNpcSeed.l - 2);
					itemThing = ThingMgr.Instance.AddEsotericaItemCustomize(0, (Map)null, target.PropertyMgr.SuffixName, target.PropertyMgr.Practice.Gong.ElementKind, targetdef.Esoterica.Type, (float)jianghuNpcSeed.l * 0.25f, gongLevel: gongLevel);
				}

				if (itemThing != null)
				{
					itemThing.SetCamp(g_emFightCamp.Player);
					World.Instance.map.DropItem(itemThing, target.Key, beFound: true, needcarry: true, noself: true, needclick: true, 30f);
					string key = $"{_target.JiangHuSeed}_{(int)g_emJHNpcDataType.Esoterica}";
					var targetData = JianghuMgr.Instance.GetKnowNpcData(target.JiangHuSeed);
					targetData.AddKnowKey(key);
				}
			}
		}

		[HarmonyPostfix]
		[HarmonyPatch(typeof(Wnd_JianghuTalk), "OnShowUpdate")]
		public static void ShowOrUpdate(Wnd_JianghuTalk __instance, object[] objs)
		{
			if (!_info.Enabled)
			{
				HideManualButton(__instance);
				return;
			}
			if (!_target.IsSmartRace)
				return;
			try
			{
				var npc = _target;
				if (npc.JiangHuSeed == 0 || (npc.IsPlayerThing && !npc.IsVistor) || npc.PropertyMgr?.Practice?.GongStateLevel < g_emGongStageLevel.Qi || npc.PropertyMgr?.Practice?.Gong?.GongKind != g_emGongKind.Dao )
				{
					HideManualButton(__instance);
					return;
				}

				var jnpc = JianghuMgr.Instance.GetKnowNpcData(npc.JiangHuSeed);
				if (jnpc == null || jnpc.KnowOther?.Contains(npc.JiangHuSeed + "_15") != true)
				{
					ShowManualButton(__instance);
				}
				else
					HideManualButton(__instance);
			}
			catch (Exception ex)
			{
				ShowMessage(ex);
			}

		}

		private const string DropManualButton = "btnGivManual";
		private static void ShowManualButton(Wnd_JianghuTalk instance)
		{
			var btn = instance.UIInfo.GetChild(DropManualButton) as GButton;
			if (btn == null)
			{
				btn = (GButton)UIPackage.CreateObjectFromURL("ui://ncbwb41mv9j6ah");
				btn.name = DropManualButton;
				btn.title = btn.text = "DropManual";
				instance.UIInfo.AddChild(btn);
				btn.onClick.Add(x =>
				{
					DropManual();
					btn.visible = false;
				});
			}
			btn.LeftBottom();
			btn.visible = true;
		}

		private static void DropManual() => DropManual(_target);
		private static void HideManualButton(Wnd_JianghuTalk instance)
		{
			var btn = instance.UIInfo.GetChild(DropManualButton) as GButton;
			if (btn == null)
				return;
			btn.visible = false;
		}
	}
}