using HarmonyLib;
using Vintagestory.API.Common;
using Vintagestory.API.Server;
using System.Collections.Generic;
using System.Reflection;
using System;

namespace JauntSpeedPatch
{
    public class MovementSettings
    {
        public float Walk { get; set; }
        public float Fly { get; set; }
    }

    public class JauntSpeedConfig
    {
        public float GlobalDefaultWalkMultiplier { get; set; }
        public float GlobalDefaultFlyMultiplier { get; set; }
        public Dictionary<string, MovementSettings> DomainDefaults { get; set; } = [];
        public Dictionary<string, MovementSettings> SpecificEntityOverrides { get; set; } = [];

        public static JauntSpeedConfig CreateDefaultConfig()
        {
            return new JauntSpeedConfig
            {
                GlobalDefaultWalkMultiplier = 0.75f,
                GlobalDefaultFlyMultiplier = 0.75f,
                DomainDefaults = new Dictionary<string, MovementSettings>
                {
                    { "equus-fake", new MovementSettings { Walk = 0.1f, Fly = 0.1f } }
                },
                SpecificEntityOverrides = new Dictionary<string, MovementSettings>
                {
                    { "equus-fake:pegasus-fake", new MovementSettings { Walk = 0.2f, Fly = 0.5f } }
                }
            };
        }
    }

    public class JauntSpeedSystem : ModSystem
    {
        private Harmony harmony;
        public const string ModName = "jauntspeedpatch";
        public const string HarmonyId = $"com.furio.{ModName}";
        public const string TargetClassName = "Jaunt.Behaviors.EntityBehaviorJauntGait";
        public const string TargetMethodName = "Move";

        public static JauntSpeedConfig Config { get; private set; }
        public static ILogger ModLogger { get; private set; }

        public override bool ShouldLoad(EnumAppSide side) => side == EnumAppSide.Server;

        public override void StartServerSide(ICoreServerAPI api)
        {
            base.StartServerSide(api);
            ModLogger = api.Logger;

            try
            {
                Config = api.LoadModConfig<JauntSpeedConfig>($"{ModName}Config.json");
                if (Config == null)
                {
                    Config = JauntSpeedConfig.CreateDefaultConfig();
                    api.StoreModConfig(Config, $"{ModName}Config.json");
                    ModLogger.Notification($"[{ModName}] Created fresh default configuration file.");
                }
                else
                {
                    // ModLogger.Notification($"[{ModName}] Config file loaded successfully. Global Walk: {Config.GlobalDefaultWalkMultiplier}");
                }
            }
            catch (Exception ex)
            {
                ModLogger.Error($"[{ModName}] Parsing error within configuration file. Resetting to internal defaults: {ex.Message}");
                Config = JauntSpeedConfig.CreateDefaultConfig();
            }

            harmony = new Harmony(HarmonyId);

            try
            {
                Type targetType = Type.GetType($"{TargetClassName}, jaunt");

                if (targetType == null)
                {
                    ModLogger.Warning($"[{ModName}] Jaunt assembly not found. Skipping speed patch.");
                    return;
                }

                MethodInfo originalMethod = AccessTools.Method(targetType, TargetMethodName);

                if (originalMethod == null)
                {
                    ModLogger.Error($"[{ModName}] Could not find the target method ({TargetMethodName}) in Jaunt to patch!");
                    return;
                }

                MethodInfo postfixMethod = AccessTools.Method(typeof(JauntMovePatch), nameof(JauntMovePatch.Postfix));
                harmony.Patch(originalMethod, postfix: new HarmonyMethod(postfixMethod));
                
                ModLogger.Notification($"[{ModName}] Successfully applied patch to Jaunt riding gaits.");
            }
            catch (Exception ex)
            {
                ModLogger.Error($"[{ModName}] Failed to apply patch: {ex.Message}");
            }
        }

        public override void Dispose()
        {
            harmony?.UnpatchAll(HarmonyId);
            base.Dispose();
        }
    }

    public static class JauntMovePatch
    {
        // A HashSet stores unique values. It will track which entity codes have already been logged.
        private static readonly HashSet<string> loggedEntities = [];

        // Harmony automatically injects fields from the parent instance using the three underscores (___eagent) prefix.
        public static void Postfix(EntityAgent ___eagent)
        {
            if (___eagent?.Code == null || JauntSpeedSystem.Config == null) return;

            string fullCode = ___eagent.Code.ToString(); 
            string domain = ___eagent.Code.Domain;       

            float targetWalkMult = JauntSpeedSystem.Config.GlobalDefaultWalkMultiplier;
            float targetFlyMult = JauntSpeedSystem.Config.GlobalDefaultFlyMultiplier;
            // string matchSource = "Global Fallback";

            if (JauntSpeedSystem.Config.SpecificEntityOverrides != null && 
                JauntSpeedSystem.Config.SpecificEntityOverrides.TryGetValue(fullCode, out var specificSettings))
            {
                targetWalkMult = specificSettings.Walk;
                targetFlyMult = specificSettings.Fly;
                // matchSource = "Specific Entity Override";
            }
            else if (JauntSpeedSystem.Config.DomainDefaults != null && 
                     JauntSpeedSystem.Config.DomainDefaults.TryGetValue(domain, out var domainSettings))
            {
                targetWalkMult = domainSettings.Walk;
                targetFlyMult = domainSettings.Fly;
                // matchSource = "Domain Default Mapping";
            }

            // This guarantees each distinct horse variant prints EXACTLY ONCE per server execution.
            if (loggedEntities.Add(fullCode))
            {
                // JauntSpeedSystem.ModLogger.Notification($"[{JauntSpeedSystem.ModName}] Tracking entity: {fullCode} | Source: {matchSource} | Walk Mult: {targetWalkMult} | Fly Mult: {targetFlyMult}");
            }

            ___eagent.Controls.WalkVector.Mul(targetWalkMult);

            if (___eagent.Controls.IsFlying)
            {
                ___eagent.Controls.FlyVector.Set(___eagent.Controls.WalkVector);
                
                if (MathF.Abs(targetWalkMult - targetFlyMult) > 0.001f && targetWalkMult > 0f)
                {
                    ___eagent.Controls.FlyVector.Mul(targetFlyMult / targetWalkMult);
                }
            }
        }
    }
}
