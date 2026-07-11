using HarmonyLib;
using Vintagestory.API.Common;
using Vintagestory.API.Server;
using System.Reflection;
using System;

namespace JauntSpeedPatch;
public class JauntSpeedSystem : ModSystem
{
    private int disposed = 0;
    private Harmony harmony;
    public const string ModName = "jauntspeedpatch";
    public const string HarmonyId = $"com.furio.{ModName}";
    public const string TargetClassName = "Jaunt.Behaviors.EntityBehaviorJauntGait";
    public const string TargetMethodName = "Move";

    public static JauntSpeedConfig Config { get; private set; }

    public override bool ShouldLoad(EnumAppSide side) => side == EnumAppSide.Server;

    public override void StartServerSide(ICoreServerAPI api)
    {
        base.StartServerSide(api);

        try
        {
            Config = api.LoadModConfig<JauntSpeedConfig>($"{ModName}Config.json");
            if (Config == null)
            {
                Config = JauntSpeedConfig.CreateDefaultConfig();
                api.StoreModConfig(Config, $"{ModName}Config.json");
                api.Logger.Notification($"[{ModName}] Created fresh default configuration file.");
            }
        }
        catch (Exception ex)
        {
            api.Logger.Error($"[{ModName}] Parsing error within configuration file. Resetting to internal defaults: {ex.Message}");
            Config = JauntSpeedConfig.CreateDefaultConfig();
        }

        harmony = new Harmony(HarmonyId);

        try
        {
            Type targetType = Type.GetType($"{TargetClassName}, jaunt");

            if (targetType == null)
            {
                api.Logger.Warning($"[{ModName}] Jaunt assembly not found. Skipping speed patch.");
                return;
            }

            MethodInfo originalMethod = AccessTools.Method(targetType, TargetMethodName);

            if (originalMethod == null)
            {
                api.Logger.Error($"[{ModName}] Could not find the target method ({TargetMethodName}) in Jaunt to patch!");
                return;
            }

            MethodInfo postfixMethod = AccessTools.Method(typeof(JauntMovePatch), nameof(JauntMovePatch.Postfix));
            harmony.Patch(originalMethod, postfix: new HarmonyMethod(postfixMethod));
            
            api.Logger.Notification($"[{ModName}] Successfully applied patch to Jaunt riding gaits.");
        }
        catch (Exception ex)
        {
            api.Logger.Error($"[{ModName}] Failed to apply patch: {ex.Message}");
        }
    }

    public override void Dispose()
    {
        if (System.Threading.Interlocked.Exchange(ref disposed, 1) == 1) return;

        harmony?.UnpatchAll(HarmonyId);
        harmony = null;

        base.Dispose();
    }
}
