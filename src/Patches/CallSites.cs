// SPDX-License-Identifier: GPL-3.0-or-later
// Copyright (C) 2026 aspctt

//// Dependencies

using System;
using System.Collections.Generic;
using System.Reflection;
using System.Reflection.Emit;
using HarmonyLib;
using Verse;

namespace LockedAndLoaded.Patches;

/// <summary>
/// Finds the CE methods that read a given member, so a laser charge pack patch covers a
/// whole type without naming compiler-generated methods.
/// </summary>
internal static class CallSites
{
	//// Private Functions
	
	private static void Collect(Type type, MemberInfo member, List<MethodBase> methods)
	{
		foreach (MethodInfo method in AccessTools.GetDeclaredMethods(type))
		{
			if (method.IsAbstract || method.IsGenericMethodDefinition || method.GetMethodBody() == null)
			{
				continue;
			}
			foreach (KeyValuePair<OpCode, object> instruction in PatchProcessor.ReadMethodBody(method))
			{
				if (Equals(instruction.Value, member))
				{
					methods.Add(method);
					break;
				}
			}
		}
		
		// Lambdas and iterators live in nested types
		foreach (Type nested in type.GetNestedTypes(AccessTools.all))
		{
			if (!nested.IsGenericTypeDefinition)
			{
				Collect(nested, member, methods);
			}
		}
	}
	
	//// Public API
	
	public static List<MethodBase> In(MemberInfo member, params string[] typeNames)
	{
		List<MethodBase> methods = new();
		for (int i = 0; i < typeNames.Length; i++)
		{
			Type type = AccessTools.TypeByName(typeNames[i]);
			if (type == null)
			{
				Log.Warning("[Locked & Loaded] Could not find " + typeNames[i] + ", a laser charge pack patch was skipped.");
				continue;
			}
			int before = methods.Count;
			Collect(type, member, methods);
			if (methods.Count == before)
			{
				Log.Warning("[Locked & Loaded] " + typeNames[i] + " no longer reads " + member.Name + ", a laser charge pack patch was skipped.");
			}
		}
		return methods;
	}
	
	public static IEnumerable<CodeInstruction> Redirect(IEnumerable<CodeInstruction> instructions, MemberInfo member, MethodInfo replacement)
	{
		foreach (CodeInstruction instruction in instructions)
		{
			if (Equals(instruction.operand, member))
			{
				instruction.opcode = OpCodes.Call;
				instruction.operand = replacement;
			}
			yield return instruction;
		}
	}
}
