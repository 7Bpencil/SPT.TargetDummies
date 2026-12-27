//
// Copyright (c) 2026 7Bpencil
//
// This source code is licensed under the MIT license found in the
// LICENSE file in the root directory of this source tree.
//

using Comfort.Common;
using EFT;
using EFT.Interactive;
using EFT.Hideout;
using System;
using System.Linq;
using System.Reflection;
using SPTushonka.Reflection.Patching;
using HarmonyLib;
using UnityEngine;

namespace SevenBoldPencil.TargetDummies
{
	public class Patch_HideoutController_HideoutAwake : ModulePatch
	{
        protected override MethodBase GetTargetMethod()
        {
            return AccessTools.Method(typeof(HideoutController), nameof(HideoutController.HideoutAwake));
        }

        [PatchPostfix]
        public static void Postfix(HideoutController __instance)
		{
			Plugin.Instance.HideShootingRangeTargets(__instance);
		}
	}

	public class Patch_GameWorld_DestroyAllLoot : ModulePatch
	{
        protected override MethodBase GetTargetMethod()
        {
            return AccessTools.Method(typeof(GameWorld), nameof(GameWorld.DestroyAllLoot));
        }

        [PatchPrefix]
        public static bool Prefix(GameWorld __instance)
		{
			if (!Plugin.IsHideoutGame())
			{
				return true;
			}

			// quitting shooting range destroys all loot and corpses are considered loot too
			foreach (var lootItem in __instance.LootList.OfType<LootItem>().ToArray<LootItem>())
			{
				if (lootItem is not Corpse)
				{
					__instance.DestroyLoot(lootItem);
				}
			}

			return false;
		}
	}

	public class Patch_CorpseRagdoll_Start : ModulePatch
	{
        protected override MethodBase GetTargetMethod()
        {
            return AccessTools.Method(typeof(CorpseRagdoll), nameof(CorpseRagdoll.Start));
        }

        [PatchPrefix]
        public static void Prefix(CorpseRagdoll __instance)
		{
			if (!Plugin.IsHideoutGame())
			{
				return;
			}

			__instance._onRigidbodyStopped += new Action(() =>
			{
				if (__instance._owner.TryGetComponent<LocalPlayer>(out var localPlayer))
				{
					Plugin.Instance.OnBotDeath(localPlayer);
				}
			});
		}
	}

	// BSG doesnt check which collider exited shooting range, which means respawning
	// bots force player to exit shooting range, so add check if collider actually belongs to player
	public class Patch_HideoutAreaTrigger_OnTriggerExit : ModulePatch
	{
        protected override MethodBase GetTargetMethod()
        {
            return AccessTools.Method(typeof(HideoutAreaTrigger), nameof(HideoutAreaTrigger.OnTriggerExit));
        }

        [PatchPrefix]
        public static bool Prefix(HideoutAreaTrigger __instance, Collider col)
		{
			var ____area = __instance._area;
			if (____area == null)
			{
				return false;
			}

			var gameWorld = Singleton<GameWorld>.Instance;
			var colliderOwner = gameWorld.GetPlayerByCollider(col);
			if (colliderOwner == null)
			{
				return false;
			}
			if (colliderOwner != gameWorld.MainPlayer)
			{
				return false;
			}

			____area.Data.Template.AreaBehaviour.OnExitLocation();
			return false;
		}
	}

	public class Patch_TarkovApplication_HideoutController_UnloadHideout : ModulePatch
	{
        protected override MethodBase GetTargetMethod()
        {
            return AccessTools.Method(typeof(TarkovApplication.HideoutController), nameof(TarkovApplication.HideoutController.UnloadHideout));
        }

        [PatchPrefix]
        public static void Prefix()
		{
			Plugin.Instance.ClearBots();
		}
	}

	// Hazeofdream:
	// Since 5.0 every player needs CustomAudioSettings to be able to make voice sounds. For third person players
	// the game creates them only if SpatialAudioSystem exists, and hideout doesn't have one, so bots are left with null.
	// Any voice line then throws, and since the hurt voice line is played in the middle of damage calculation,
	// damage never gets applied. So give bots the same settings main player has, they don't need SpatialAudioSystem
	public class Patch_Player_SetCustomSettings : ModulePatch
	{
        protected override MethodBase GetTargetMethod()
        {
            return AccessTools.Method(typeof(Player), nameof(Player.SetCustomSettings));
        }

        [PatchPostfix]
        public static void Postfix(Player __instance)
		{
			if (__instance.CustomAudioSettings != null)
			{
				return;
			}
			if (!Plugin.IsHideoutGame())
			{
				return;
			}
			if (!MonoBehaviourSingleton<BetterAudio>.Exist(out var betterAudio))
			{
				return;
			}

			__instance.CustomAudioSettings = new ClientPlayerCustomAudioSettings(betterAudio, __instance.Cast<IPlayer>());
		}
	}
}
