//
// Copyright (c) 2026 7Bpencil
//
// This source code is licensed under the MIT license found in the
// LICENSE file in the root directory of this source tree.
//

using EFT;
using EFT.InventoryLogic;
using EFT.Visual;
using EFT.UI;
using EFT.UI.WeaponModding;
using SevenBoldPencil.Common;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace SevenBoldPencil.TargetDummies
{
	public struct LocalPlayer_Proxy(LocalPlayer instance)
	{
        private readonly LocalPlayer __instance = instance;

		private static TypedFieldInfo<LocalPlayer, OfflinePlayerCulling> _botPlayerCulling = new("botPlayerCulling");

		public OfflinePlayerCulling botPlayerCulling { get { return _botPlayerCulling.Get(__instance); } set { _botPlayerCulling.Set(__instance, value); } }
	}

	public struct Player_Proxy(Player instance)
	{
        private readonly Player __instance = instance;

		private static TypedFieldInfo<Player, List<ArmorComponent>> __preAllocatedArmorComponents = new("_preAllocatedArmorComponents");

		public List<ArmorComponent> _preAllocatedArmorComponents { get { return __preAllocatedArmorComponents.Get(__instance); } set { __preAllocatedArmorComponents.Set(__instance, value); } }
	}
}
