using BepInEx;
using HarmonyLib;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Text;
using UnityEngine;
using static MyLittleUI.MyLittleUI;

namespace MyLittleUI
{
    internal static class InventoryCharacterStats
    {
        private static UITooltip characterStatsTooltip;
        private static UITooltip characterEffectsTooltip;

        private static double totalSecondTooltipWasUpdated = double.NegativeInfinity;

        private static readonly StringBuilder sb = new StringBuilder();
        private static readonly Dictionary<Skills.SkillType, float> skills = new Dictionary<Skills.SkillType, float>();
        private static readonly Dictionary<HitData.DamageType, HitData.DamageModifier> mods = new Dictionary<HitData.DamageType, HitData.DamageModifier>();
        private static SE_Stats stats;

        private static GameObject effectsTooltip;

        private static void ClearStats(this SE_Stats statsEffect)
        {
            statsEffect.m_mods.Clear();
            statsEffect.m_jumpStaminaUseModifier = 0f;
            statsEffect.m_attackStaminaUseModifier = 0f;
            statsEffect.m_blockStaminaUseModifier = 0f;
            statsEffect.m_dodgeStaminaUseModifier = 0f;
            statsEffect.m_swimStaminaUseModifier = 0f;
            statsEffect.m_homeItemStaminaUseModifier = 0f;
            statsEffect.m_sneakStaminaUseModifier = 0f;
            statsEffect.m_runStaminaUseModifier = 0f;
            statsEffect.m_runStaminaDrainModifier = 0f;
            statsEffect.m_healthOverTime = 0f;
            statsEffect.m_staminaOverTime = 0f;
            statsEffect.m_eitrOverTime = 0f;
            statsEffect.m_healthRegenMultiplier = 1f;
            statsEffect.m_staminaRegenMultiplier = 1f;
            statsEffect.m_eitrRegenMultiplier = 1f;
            statsEffect.m_addMaxCarryWeight = 0f;
            statsEffect.m_noiseModifier = 0f;
            statsEffect.m_stealthModifier = 0f;
            statsEffect.m_speedModifier = 0f;
            statsEffect.m_maxMaxFallSpeed = 0f;
            statsEffect.m_fallDamageModifier = 0f;
            statsEffect.m_adrenalineModifier = 0f;
            statsEffect.m_staggerModifier = 0f;
            statsEffect.m_blockStaminaUseFlatValue = 0f;
            statsEffect.m_timedBlockBonus = 0f;
            statsEffect.m_swimSpeedModifier = 0f;
            statsEffect.m_addArmor = 0f;
            statsEffect.m_armorMultiplier = 0f;
        }

        public static void UpdateTooltipState()
        {
            if (characterStatsTooltip != null)
                characterStatsTooltip.enabled = modEnabled.Value && statsCharacterArmor.Value;

            if (characterEffectsTooltip != null)
                characterEffectsTooltip.enabled = modEnabled.Value && statsCharacterEffects.Value;
        }

        private static void InitEffectsTooltipPrefab(UITooltip prefabTooltip)
        {
            effectsTooltip = UnityEngine.Object.Instantiate(prefabTooltip.m_tooltipPrefab);
            effectsTooltip.name = "InventoryCharacterEffectsTooltip";
            effectsTooltip.GetComponentsInChildren<RectTransform>(includeInactive: true).Do(rt => rt.sizeDelta += new Vector2(150f, 0f));
        }

        private static void InitCharacterTooltips(InventoryGui __instance, Player player)
        {
            if (!player || !__instance.m_containerGrid || !__instance.m_containerGrid.m_elementPrefab || !__instance.m_armor || !__instance.m_weight)
                return;
            UITooltip prefabTooltip = __instance.m_containerGrid.m_elementPrefab.GetComponent<UITooltip>();
            if (!prefabTooltip || !prefabTooltip.m_tooltipPrefab)
                return;

            if (effectsTooltip == null)
                InitEffectsTooltipPrefab(prefabTooltip);

            if (characterStatsTooltip == null)
                characterStatsTooltip = InitTooltip(prefabTooltip, prefabTooltip.m_tooltipPrefab, __instance.m_armor, player.GetPlayerName(), __instance.m_containerGrid.m_tooltipAnchor);

            if (characterEffectsTooltip == null)
                characterEffectsTooltip = InitTooltip(prefabTooltip, effectsTooltip, __instance.m_weight, "$inventory_activeeffects", __instance.m_containerGrid.m_tooltipAnchor);

            LogInfo("Character inventory stats patched");
        }

        private static UITooltip InitTooltip(UITooltip uiTooltip, GameObject tooltipPrefab, TMPro.TMP_Text text, string topic, RectTransform tooltipAnchor)
        {
            FieldInfo[] fields = uiTooltip.GetType().GetFields();

            UITooltip tooltip = text.transform.parent.gameObject.AddComponent<UITooltip>();

            foreach (FieldInfo field in fields)
                if (!field.IsStatic && !field.IsInitOnly)
                    field.SetValue(tooltip, field.GetValue(uiTooltip));

            tooltip.m_topic = topic;
            tooltip.m_anchor = tooltipAnchor;
            tooltip.m_gamepadFocusObject = null;
            tooltip.m_tooltipPrefab = tooltipPrefab;

            return tooltip;
        }

        private static void AddRegenStat(ref float stat, float multiplier)
        {
            if (multiplier > 1f)
                stat += multiplier - 1f;
            else
                stat *= multiplier;
        }

        private static bool ShouldOverride(HitData.DamageModifier a, HitData.DamageModifier b)
        {
            if (a == HitData.DamageModifier.Ignore)
                return false;

            if (b == HitData.DamageModifier.Immune)
                return true;

            if (a == HitData.DamageModifier.VeryResistant && b == HitData.DamageModifier.Resistant)
                return false;

            if (a == HitData.DamageModifier.VeryWeak && b == HitData.DamageModifier.Weak)
                return false;

            if ((a == HitData.DamageModifier.VeryResistant || a == HitData.DamageModifier.Resistant) && b == HitData.DamageModifier.SlightlyResistant)
                return false;
                
            if ((a == HitData.DamageModifier.VeryWeak || a == HitData.DamageModifier.Weak) && b == HitData.DamageModifier.SlightlyWeak)
                return false;
                
            if ((a == HitData.DamageModifier.Resistant || a == HitData.DamageModifier.VeryResistant || a == HitData.DamageModifier.SlightlyResistant || a == HitData.DamageModifier.Immune) && (b == HitData.DamageModifier.Weak || b == HitData.DamageModifier.VeryWeak || b == HitData.DamageModifier.SlightlyWeak))
                return false;

            return true;
        }

        static string TooltipModifierColored(int index, float value)
        {
            string tooltip = Player.s_equipmentModifierTooltips[index];
            bool staminaCost = index == 1 || (index >= 3 && index <= 9);
            bool beneficial = staminaCost ? value < 0f : value > 0f;
            string color = beneficial ? "#00FF00" : "#FF0000";
            return index >= 10 ? $"{tooltip}: <color={color}>{value}</color>\n" : $"{tooltip}: <color={color}>{value:P0}</color>\n";
        }

        private static string TooltipEffects(Player player, TextsDialog textsDialog)
        {
            sb.Clear();
            for (int i = 0; i < System.Math.Min(player.m_equipmentModifierValues.Length, Player.s_equipmentModifierTooltips.Length); i++)
                if (player.m_equipmentModifierValues[i] != 0f)
                    sb.Append(TooltipModifierColored(i, player.m_equipmentModifierValues[i]));

            skills.Clear();
            mods.Clear();

            if (!stats)
                stats = ScriptableObject.CreateInstance<SE_Stats>();
            stats.ClearStats();

            foreach (StatusEffect statusEffect in player.GetSEMan().GetStatusEffects().ToList())
            {
                if (statusEffect is SE_Stats se)
                {
                    stats.m_jumpStaminaUseModifier += se.m_jumpStaminaUseModifier;
                    stats.m_attackStaminaUseModifier += se.m_attackStaminaUseModifier;
                    stats.m_blockStaminaUseModifier += se.m_blockStaminaUseModifier;
                    stats.m_dodgeStaminaUseModifier += se.m_dodgeStaminaUseModifier;
                    stats.m_swimStaminaUseModifier += se.m_swimStaminaUseModifier;
                    stats.m_homeItemStaminaUseModifier += se.m_homeItemStaminaUseModifier;
                    stats.m_sneakStaminaUseModifier += se.m_sneakStaminaUseModifier;
                    stats.m_runStaminaUseModifier += se.m_runStaminaUseModifier;
                    stats.m_runStaminaDrainModifier += se.m_runStaminaDrainModifier;
                    stats.m_healthOverTime += se.m_healthOverTime;
                    stats.m_staminaOverTime += se.m_staminaOverTime;
                    stats.m_eitrOverTime += se.m_eitrOverTime;
                    AddRegenStat(ref stats.m_healthRegenMultiplier, se.m_healthRegenMultiplier);
                    AddRegenStat(ref stats.m_staminaRegenMultiplier, se.m_staminaRegenMultiplier);

                    if (player.GetMaxEitr() > 0)
                        AddRegenStat(ref stats.m_eitrRegenMultiplier, se.m_eitrRegenMultiplier);

                    stats.m_addMaxCarryWeight += se.m_addMaxCarryWeight;
                    stats.m_noiseModifier += se.m_noiseModifier;
                    stats.m_stealthModifier += se.m_stealthModifier;
                    stats.m_speedModifier += se.m_speedModifier;
                    stats.m_maxMaxFallSpeed += se.m_maxMaxFallSpeed;
                    stats.m_fallDamageModifier += se.m_fallDamageModifier;

                    stats.m_adrenalineModifier += se.m_adrenalineModifier;
                    stats.m_staggerModifier += se.m_staggerModifier;
                    stats.m_blockStaminaUseFlatValue += se.m_blockStaminaUseFlatValue;
                    stats.m_timedBlockBonus += se.m_timedBlockBonus;
                    stats.m_swimSpeedModifier += se.m_swimSpeedModifier;
                    stats.m_addArmor += se.m_addArmor;
                    stats.m_armorMultiplier += se.m_armorMultiplier;

                    if (skills.ContainsKey(se.m_skillLevel))
                        skills[se.m_skillLevel] += se.m_skillLevelModifier;
                    else
                        skills.Add(se.m_skillLevel, se.m_skillLevelModifier);

                    if (skills.ContainsKey(se.m_skillLevel2))
                        skills[se.m_skillLevel2] += se.m_skillLevelModifier2;
                    else
                        skills.Add(se.m_skillLevel2, se.m_skillLevelModifier2);

                    foreach (HitData.DamageModPair mod in se.m_mods)
                        if (mods.ContainsKey(mod.m_type))
                        {
                            if (ShouldOverride(mods[mod.m_type], mod.m_modifier))
                                mods[mod.m_type] = mod.m_modifier;
                        }
                        else
                            mods[mod.m_type] = mod.m_modifier;
                }
                else
                {
                    string tooltips = statusEffect.GetTooltipString();
                    
                    if (!statusEffect.m_tooltip.IsNullOrWhiteSpace())
                        tooltips = tooltips.Replace(statusEffect.m_tooltip, "");

                    if (tooltips.IsNullOrWhiteSpace())
                        continue;

                    sb.Append("\n");
                    sb.Append("<color=orange>" + statusEffect.m_name + "</color>");
                    sb.Append(tooltips);
                }
            }

            foreach (ItemDrop.ItemData item in player.GetInventory().GetEquippedItems())
            {
                if (item == null || item.m_shared.m_damageModifiers.Count == 0)
                    continue;

                foreach (HitData.DamageModPair mod in item.m_shared.m_damageModifiers)
                    if (mods.ContainsKey(mod.m_type))
                    {
                        if (ShouldOverride(mods[mod.m_type], mod.m_modifier))
                            mods[mod.m_type] = mod.m_modifier;
                    }
                    else
                        mods[mod.m_type] = mod.m_modifier;
            }

            foreach (KeyValuePair<HitData.DamageType, HitData.DamageModifier> mod in mods)
                stats.m_mods.Add(new HitData.DamageModPair { m_modifier = mod.Value, m_type = mod.Key });

            if (player.GetMaxEitr() > 0)
                stats.m_eitrRegenMultiplier += player.GetEquipmentEitrRegenModifier();

            string tooltip = stats.GetTooltipString();
            if (!tooltip.IsNullOrWhiteSpace())
            {
                sb.Append("\n");
                sb.Append(tooltip);
            }

            foreach (KeyValuePair<Skills.SkillType, float> skill in skills)
                if (skill.Value != 0)
                    sb.AppendFormat("\n{0} <color=orange>{1}</color>", "$skill_" + skill.Key.ToString().ToLower(), skill.Value.ToString("+0;-0"));

            return Localization.instance.Localize(sb.ToString()).Trim();
        }

        private static string TooltipStats(Player player)
        {
            sb.Clear();
            sb.AppendFormat("$item_armor: <color=orange>{0}</color>", player.GetBodyArmor());

            ItemDrop.ItemData weapon = player.GetCurrentWeapon();
            if (weapon != null)
            {
                HitData.DamageTypes damage = weapon.GetDamage(weapon.m_quality, Game.m_worldLevel);

                if (player.GetAmmoItem() is ItemDrop.ItemData ammo && weapon.m_shared.m_skillType == ammo.m_shared.m_skillType 
                        && (weapon.m_shared.m_skillType == Skills.SkillType.Bows || weapon.m_shared.m_skillType == Skills.SkillType.Crossbows))
                    damage.Add(player.GetAmmoItem().GetDamage());

                sb.Append("\n");
                ItemDrop.ItemData.AddHandedTip(weapon, sb);
                sb.Append($"{damage.GetTooltipString(weapon.m_shared.m_skillType)}");
                sb.Append($"\n$item_knockback: <color=orange>{weapon.m_shared.m_attackForce}</color>");
                sb.Append($"\n$item_backstab: <color=orange>{weapon.m_shared.m_backstabBonus}x</color>");
            }

            ItemDrop.ItemData shield = player.GetCurrentBlocker();
            if (shield != null)
            {
                int qualityLevel = shield.m_quality;

                sb.Append("\n");
                sb.Append($"\n$item_blockpower: <color=orange>{shield.GetBlockPowerTooltip(qualityLevel):0}</color>");
                if (shield.m_shared.m_timedBlockBonus > 1f)
                {
                    sb.Append($"\n$item_blockforce: <color=orange>{shield.GetDeflectionForce(qualityLevel)}</color>");
                    sb.Append($"\n$item_parrybonus: <color=orange>{shield.m_shared.m_timedBlockBonus}x</color>");
                }

                string damageModifiersTooltipString = SE_Stats.GetDamageModifiersTooltipString(shield.m_shared.m_damageModifiers);
                if (damageModifiersTooltipString.Length > 0)
                {
                    sb.Append(damageModifiersTooltipString);
                }
            }

            return Localization.instance.Localize(sb.ToString()).Trim();
        }

        [HarmonyPatch(typeof(InventoryGui), nameof(InventoryGui.UpdateCharacterStats))]
        private class InventoryGui_UpdateCharacterStats_CharacterStats
        {
            private static void Postfix(InventoryGui __instance, Player player, TextsDialog ___m_textsDialog)
            {
                if (!modEnabled.Value)
                    return;

                if (!statsCharacterArmor.Value && !statsCharacterEffects.Value)
                    return;

                if (statsCharacterArmor.Value && characterStatsTooltip == null || statsCharacterEffects.Value && characterEffectsTooltip == null)
                    InitCharacterTooltips(__instance, player);

                if (!player || !ZNet.instance)
                    return;

                if (ZNet.instance.GetTimeSeconds() < totalSecondTooltipWasUpdated
                    || ZNet.instance.GetTimeSeconds() - totalSecondTooltipWasUpdated > 3)
                {
                    totalSecondTooltipWasUpdated = ZNet.instance.GetTimeSeconds();

                    if (statsCharacterArmor.Value && characterStatsTooltip)
                        characterStatsTooltip.m_text = TooltipStats(player);

                    if (statsCharacterEffects.Value && characterEffectsTooltip)
                        characterEffectsTooltip.m_text = TooltipEffects(player, ___m_textsDialog);
                }
            }
        }

        [HarmonyPatch]
        public static class Humanoid_TooltipUpdate
        {
            private static IEnumerable<MethodBase> TargetMethods()
            {
                yield return AccessTools.Method(typeof(Humanoid), nameof(Humanoid.EquipItem));
                yield return AccessTools.Method(typeof(Humanoid), nameof(Humanoid.UnequipItem));
            }

            private static void Postfix(Humanoid __instance)
            {
                if (__instance == Player.m_localPlayer)
                    totalSecondTooltipWasUpdated = double.NegativeInfinity;
            }
        }

        [HarmonyPatch(typeof(SEMan), nameof(SEMan.RemoveAllStatusEffects))]
        private class SEMan_RemoveAllStatusEffects_TooltipUpdate
        {
            private static void Postfix(SEMan __instance)
            {
                if (!modEnabled.Value)
                    return;

                if (!statsCharacterArmor.Value && !statsCharacterEffects.Value)
                    return;

                if (__instance == Player.m_localPlayer?.GetSEMan())
                    totalSecondTooltipWasUpdated = double.NegativeInfinity;
            }
        }

        [HarmonyPatch(typeof(SEMan), nameof(SEMan.AddStatusEffect), new[] { typeof(StatusEffect), typeof(bool), typeof(int), typeof(float), typeof(short) })]
        private class SEMan_AddStatusEffect_TooltipUpdate
        {
            private static void Postfix(SEMan __instance, StatusEffect __result)
            {
                if (!modEnabled.Value)
                    return;

                if (!statsCharacterArmor.Value && !statsCharacterEffects.Value)
                    return;

                if (__result != null && __instance == Player.m_localPlayer?.GetSEMan())
                    totalSecondTooltipWasUpdated = double.NegativeInfinity;
            }
        }

        [HarmonyPatch(typeof(SEMan), nameof(SEMan.RemoveStatusEffect), new[] { typeof(int), typeof(bool) })]
        private class SEMan_RemoveStatusEffect_TooltipUpdate
        {
            private static void Postfix(SEMan __instance, bool __result)
            {
                if (!modEnabled.Value)
                    return;

                if (!statsCharacterArmor.Value && !statsCharacterEffects.Value)
                    return;

                if (__result && __instance == Player.m_localPlayer?.GetSEMan())
                    totalSecondTooltipWasUpdated = double.NegativeInfinity;
            }
        }

        [HarmonyPatch(typeof(InventoryGui), nameof(InventoryGui.OnDestroy))]
        private static class InventoryGui_OnDestroy_ClearTooltips
        {
            private static void Postfix()
            {
                characterStatsTooltip = null;
                characterEffectsTooltip = null;
                if (effectsTooltip)
                    Object.Destroy(effectsTooltip);
                effectsTooltip = null;
                if (stats)
                    Object.Destroy(stats);
                stats = null;
                skills.Clear();
                mods.Clear();
                totalSecondTooltipWasUpdated = double.NegativeInfinity;
            }
        }
    }
}
