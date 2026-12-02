using HarmonyLib;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using XiaWorld;
using static XiaWorld.ThingsBag;

namespace ACS_Yoda_Tweaks
{
	internal class Unfinished
	{
		//Not working, need use get remote via lables, and construct single getdata with missing stuff like in lables
		//[HarmonyPrefix]
		//[HarmonyPatch(typeof(BuildingProduce), "UpdateTaskBeg")]
		//public static bool AlchemyUseStorage(BuildingProduce __instance, BuildingProduce.BuildingProduceData task)
		//{
		//	try
		//	{
		//		if (__instance.Building.IsAlchemyBuilding())
		//		{
		//			bool instantComplete = true;
		//			for (int index = 0; index < task.thingDef.Item.BeMade.CostItems.Count; ++index)
		//			{
		//				ItemCostData costItem = task.thingDef.Item.BeMade.CostItems[index];
		//				ThingsBag.GetingData getingData = __instance.Building.Bag.AddBegItemByLables(costItem.name, costItem.rcount, ThingsBag.emBegType.None, costItem.tag, costItem.minlevel, costItem.maxlevel, GameDefine.ProdeceLinkWork[__instance.Building.def.Building.ProduceKind], task.ID);
		//				if (getingData != null)
		//				{
		//					getingData.cmd.BegType = emBegType.MakeItem;
		//					getingData.cmd.ActDisable = true;
		//					instantComplete = false;
		//				}
		//			}
		//			if (instantComplete)
		//			{
		//				__instance.Building.Bag.FinishBegByRemoteStorage();
		//				__instance.Building.Step(0.001f); //maybe speeds up reaction of alchemist
		//			}
		//			return false;
		//		}
		//	}
		//	catch (System.Exception ex)
		//	{
		//		ShowMessage(ex);
		//	}

		//	return true;
		//}
	}
}
