//
// Copyright (c) 2026 7Bpencil
//
// This source code is licensed under the MIT license found in the
// LICENSE file in the root directory of this source tree.
//

using Il2CppInterop.Runtime.Attributes;
using SPTushonka.Reflection.Il2Cpp;
using System;
using System.Collections;
using UnityEngine;

namespace SevenBoldPencil.TargetDummies
{
	// BepInEx 6 plugins are not MonoBehaviours, so something else has to run coroutines
	public class CoroutineRunner : MonoBehaviour
	{
		public CoroutineRunner(IntPtr pointer) : base(pointer)
		{
		}

		[HideFromIl2Cpp]
		public void Run(IEnumerator routine)
		{
			StartCoroutine(routine.ToIl2Cpp());
		}
	}
}
