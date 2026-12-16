using FairyGUI;
using FairyGUI.Utils;
using HarmonyLib;
using Steamworks;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Net.Cache;
using System.Net.Mail;
using System.Security;
using UnityEngine;
using WebSocketSharp;
using XiaWorld;
using XiaWorld.Fight;
using XiaWorld.UI.InGame;

namespace ACS_Yoda_Tweaks
{
	public class SimulateAttainmentModifiers : Mod
	{
		public override Meta Info => _info;
		private static Meta _info = new Meta("SimulateAttainmentModifiers", "Simulate Attainment Gear for XP consumption", false);
		public SimulateAttainmentModifiers(bool defaultEnabled) : base(defaultEnabled)
		{
			_searchCache = new Dictionary<string, KeyValuePair<float, bool>>();
		}

		private static Dictionary<string, KeyValuePair<float, bool>> _searchCache = new Dictionary<string, KeyValuePair<float, bool>>();

		private const float CacheDuration = 2;
		public static bool HasThing(string name)
		{
			if (_searchCache.TryGetValue(name, out var cache))
			{
				if (cache.Key > World.Instance.TolSecond)
					return cache.Value;
			}
			var result = FindThingAnywhere(name).Any();
			_searchCache[name] = new KeyValuePair<float, bool>(World.Instance.TolSecond+ CacheDuration, result);
			return result;
		}

		protected static IEnumerable<ItemThing> FindThingAnywhere(string name, string spellName = null)
		{
			foreach (KeyValuePair<int, Thing> keyValuePair in ThingMgr.Instance.m_mapThingbyID)
			{
				Thing thing = keyValuePair.Value;
				if (thing != null && thing is ItemThing)
				{
					ItemThing itemThing = thing as ItemThing;
					if (itemThing.def.Name == name)
					{
						if(spellName != null && itemThing.m_spell != spellName)
							continue;

						if (itemThing.InWhoseBag <= 0)
							yield return itemThing;
						else 
						{
							Thing thingById = ThingMgr.Instance.FindThingByID(itemThing.InWhoseBag);
							if (thingById.Camp == g_emFightCamp.Player && thingById.IsValid && !thingById.IsHide && thingById as Npc == null)
							{
								yield return itemThing;
							}
						}
						
					}
				}
			}
		}

		private static string FormatString = "{0} Attainment gear found";
		private static string _text;
		private static string _tooltip;

		[HarmonyPatch]
		public static class Patch
		{
			private static string lblName = "lblSimulationOffSet";
			private static string AttainmentMod = "AbilityLvAddV";
			private static int lastVal = 0;

			[HarmonyPostfix]
			[HarmonyPatch(typeof(UI_WindowSkillTree), "ConstructFromXML")]
			public static void AddSimulationLabel(UI_WindowSkillTree __instance, XML xml)
			{
				AddLabel(__instance);
				//create form resource ult __instance.m_n155.resourceURL;
			}

			private static GObject AddLabel(GComponent __instance)
			{
				var lblSimulationOffSet = new GRichTextField();
				lblSimulationOffSet.name = lblName;
				lblSimulationOffSet.text = string.Empty;
				lblSimulationOffSet.fontsize = 13;
				__instance.AddChild(lblSimulationOffSet);
				lblSimulationOffSet.LeftBottom();
				lblSimulationOffSet.x += 45;
				lblSimulationOffSet.y -= 22;
				lblSimulationOffSet.width = 200f;
				lblSimulationOffSet.height = 20f;
				
				return lblSimulationOffSet;
			}

			private static void UpdateInfo(GObject lbl)
			{
				if (lbl != null)
				{
					lbl.text = _info.Enabled && OnSchoolMap ? _text : string.Empty;
					lbl.tooltips = _info.Enabled && OnSchoolMap ? _tooltip : string.Empty;
				}
			}

			[HarmonyPostfix]
			[HarmonyPatch(typeof(Wnd_SkillTree), "OnShowUpdate")]
			public static void AddSimulationLabel(Wnd_SkillTree __instance, object[] objs)
			{
				var lbl = __instance.UIInfo.GetChild(lblName);
				UpdateInfo(lbl);
			}

			[HarmonyPostfix]
			[HarmonyPatch(typeof(UI_CangJingGeWindow), "ConstructFromXML")]
			public static void AddScriptoriumLabel(UI_CangJingGeWindow __instance, XML xml)
			{
				var lbl = AddLabel(__instance);
				_lblScriptorium = new WeakReference(lbl);
				lbl.y -= 25;
				lbl.x += 15;
			}

			static WeakReference _lblScriptorium;

			[HarmonyPostfix]
			[HarmonyPatch(typeof(Wnd_CangJingGeWindow), "OnShowUpdate")]
			public static void ShowScriptoriumLabel(Wnd_CangJingGeWindow __instance, ref object[] objs)
			{
				var lbl = _lblScriptorium.IsAlive ? _lblScriptorium.Target as GObject : null;
				UpdateInfo(lbl);
			}

			[HarmonyPrefix]
			[HarmonyPatch(typeof(NpcPractice), nameof(NpcPractice.GetTreeExpNeed), new System.Type[] { typeof(int), typeof(int) })]
			public static bool GetTreeExpNeed(NpcPractice __instance, int dif, int yinyang, ref float __result)
			{
				if (!_info.Enabled || !OnSchoolMap)
					return true;
				try
				{
					var npc = ThingMgr.Instance.NpcList.FirstOrDefault(x => x.PropertyMgr?.Practice == __instance);
					if (npc == null || !npc.IsRealPlayerThing)
						return true;

					int num = 0;
					num = (__instance.Gong.YinYang == 0 || __instance.LogicStage < 10) ? __instance.GetDaoHang() :
						yinyang == -1 ? __instance.GetYinDaoHang() :
						yinyang == 1 ? __instance.GetYangDaoHang()
						: Mathf.Min(__instance.GetYinDaoHang(), __instance.GetYangDaoHang());

					int simulationModifier = 0;
					bool hasAttainmentTalisman = Talisman.GetEquipped(npc).Any(x => x.Key.EquptData?.Any(e => e.name == AttainmentMod) == true);
					if (!hasAttainmentTalisman)
					{
						var shroudingValue = FindShroudingTalisman(npc);
						simulationModifier += shroudingValue;
						mods[0] =  $"{shroudingValue} Heavenshrouding Talisman" ;
					}

					simulationModifier += FindAttainmentItems(npc);
					if (simulationModifier != 0 && simulationModifier != lastVal)
					{
						lastVal = simulationModifier;
						_text = string.Format(FormatString, simulationModifier);
						_tooltip = string.Join("\n", mods.Where(x => !string.IsNullOrEmpty(x)).ToArray());
					}

					num += simulationModifier;
					num = Mathf.Max(0, num);
					float cangJingGeLearnBuff = CangJingGeMgr.Instance.GetCangJingGeLearnBuff();
					__result = 1f * (float)dif * (400f + (float)(2 * num * num)) * (1f + GameEventMgr.Instance.GetCurDriver().TreeExpAddtion) * (1f - cangJingGeLearnBuff);
					return false;
				}
				catch (Exception ex)
				{
					ShowMessage(ex);
					return true;
				}
			}

			static string[] mods = new string[4];
			private static int FindAttainmentItems(Npc npc)
			{
				mods[1] = mods[2] = mods[3] = null;
				int itemMods = 0;
				if (npc.Sex == g_emNpcSex.Male)
				{
					if (HasThing("Item_SP_Clothes4")) // Shroud tunic
					{
						itemMods -= 8;
						mods[2]= "-8 Shroud Tunic";
					}

					if (HasThing("Item_SP_Trousers4")) // Shroud pants
					{
						itemMods -= 8;
						mods[3]= "-8 Shroud Pants";
					}
				}
				else
				{
					if (HasThing("Item_SP_Clothes8")) //Flow Tunic
					{
						itemMods -= 8;
						mods[2]= "-8 Flow Tunic";
					}

					if (HasThing("Item_SP_Trousers8")) //Flow pants
					{
						itemMods -= 8;
						mods[3]= "-8 Flow pants";
					}
				}

				if (HasThing("Item_Dan_LingYuanZhong"))
				{
					itemMods -= 25;
					mods[1] = "-25 Spirit Seed";
				}

				return itemMods;
			}

			private static float lastCheck = 0;
			private static int cachedVal = 0;
			const float checkInterval = 2f;
			private static int FindShroudingTalisman(Npc npc)
			{
				if (World.Instance.TolSecond - lastCheck < checkInterval)
					return cachedVal;

				lastCheck = World.Instance.TolSecond;

				string heavenShroudingSpellName = "Spell_TongTian2";
				var fu = new List<ItemThing>();
				fu.AddRange(FindThingAnywhere("Item_SpellLv3", heavenShroudingSpellName));
				fu.AddRange(FindThingAnywhere("Item_SpellLv2", heavenShroudingSpellName));
				fu.AddRange(FindThingAnywhere("Item_Spell", heavenShroudingSpellName));

				var mod = fu.Any() ? fu.Min(x => (int)Math.Round((x.EquptData?.FirstOrDefault(f => f.name == AttainmentMod)?.addv * x.GetQualityEquipValue()) ?? 0)) : 0;

				cachedVal = mod;
				return cachedVal;
			}
		}
	}
}
