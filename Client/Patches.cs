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
using System.Reflection;
using SPTushonka.Reflection.Il2Cpp;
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
			if (!Plugin.IsHideoutWorld(__instance))
			{
				return true;
			}

			// quitting shooting range destroys all loot and corpses are considered loot too
			foreach (var loot in __instance.LootList.ToManagedList())
			{
				var lootItem = loot?.TryCast<LootItem>();
				if (lootItem != null && lootItem.TryCast<Corpse>() == null)
				{
					__instance.DestroyLoot(loot);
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
			if (!Plugin.IsHideoutWorld(Singleton<GameWorld>.Instance))
			{
				return;
			}

			var localPlayer = __instance._owner.GetComponent<LocalPlayer>();
			if (localPlayer == null)
			{
				return;
			}

			// capture only the pointer: capturing game objects here would make a reference cycle
			// between the il2cpp and .NET heaps, which neither garbage collector can free
			var botPointer = localPlayer.Pointer;
			Il2CppSystem.Action onStopped = new Action(() => Plugin.Instance.OnBotDeath(botPointer));
			__instance._onRigidbodyStopped = Il2CppSystem.Delegate.Combine(__instance._onRigidbodyStopped, onStopped).Cast<Il2CppSystem.Action>();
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
			var area = __instance._area;
			if (area == null)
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

			area.Data.Template.AreaBehaviour.OnExitLocation();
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

			if (!Plugin.IsHideoutWorld(__instance.GameWorld))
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
