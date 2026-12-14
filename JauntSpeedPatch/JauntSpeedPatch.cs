using System;
using System.Linq;
using System.Reflection;
using HarmonyLib;
using Vintagestory.API.Client;
using Vintagestory.API.Common;
using Vintagestory.API.Server;

namespace JauntSpeedPatch;

public class JauntSpeedSystem : ModSystem
{
    private int disposed;
    private Harmony? harmony;
    private ICoreServerAPI? sapi;
    private ICoreClientAPI? capi;
    private IServerNetworkChannel? serverChannel;
    private IClientNetworkChannel? clientChannel;

    public const string ModName = "jauntspeedpatch";
    public const string ChannelName = "jauntspeedpatch";
    public const string HarmonyId = $"com.furio.{ModName}";
    public const string TargetClassName = "Jaunt.Behaviors.EntityBehaviorJauntGait";
    public const string TargetMethodName = "Move";

    public static JauntSpeedConfig Config { get; set; } = null!;

    public override void Start(ICoreAPI api)
    {
        base.Start(api);
        LoadOrCreateConfig(api);
        TryApplyPatch(api);
    }

    public override void StartServerSide(ICoreServerAPI api)
    {
        base.StartServerSide(api);
        sapi = api;

        serverChannel = api.Network
            .RegisterChannel(ChannelName)
            .RegisterMessageType<ConfigSyncPacket>();

        api.Event.PlayerNowPlaying += OnPlayerNowPlaying;
    }

    public override void StartClientSide(ICoreClientAPI api)
    {
        base.StartClientSide(api);
        capi = api;

        clientChannel = api.Network
            .RegisterChannel(ChannelName)
            .RegisterMessageType<ConfigSyncPacket>()
            .SetMessageHandler<ConfigSyncPacket>(OnReceiveConfigFromServer);
    }

    private void OnPlayerNowPlaying(IServerPlayer byPlayer)
    {
        if (Config == null || serverChannel == null) return;

        serverChannel.SendPacket(new ConfigSyncPacket { Config = Config }, byPlayer);
        // sapi?.Logger.Notification($"[{ModName}] Sent server config to {byPlayer.PlayerName}.");
    }

    private void OnReceiveConfigFromServer(ConfigSyncPacket packet)
    {
        if (packet?.Config == null) return;

        Config = packet.Config;
        // capi?.Logger.Notification($"[{ModName}] Received server config: GlobalWalk={Config.GlobalDefaultWalkMultiplier}, GlobalFly={Config.GlobalDefaultFlyMultiplier}");
    }

    private static void LoadOrCreateConfig(ICoreAPI api)
    {
        string fileName = $"{ModName}Config.json";

        try
        {
            JauntSpeedConfig? loaded = api.LoadModConfig<JauntSpeedConfig>(fileName);
            if (loaded == null)
            {
                Config = JauntSpeedConfig.CreateDefaultConfig();
                api.StoreModConfig(Config, fileName);
            }
            else
            {
                Config = loaded;
            }
        }
        catch (Exception ex)
        {
            api.Logger.Error($"[{ModName}] Parsing error within configuration file. Resetting to defaults: {ex.Message}");
            Config = JauntSpeedConfig.CreateDefaultConfig();
        }
    }

    private void TryApplyPatch(ICoreAPI api)
    {
        try
        {
            Type? targetType = AppDomain.CurrentDomain.GetAssemblies()
                .Select(a => a.GetType(TargetClassName, throwOnError: false))
                .FirstOrDefault(t => t != null);

            if (targetType == null)
            {
                api.Logger.Warning($"[{ModName}] Could not find '{TargetClassName}' in any loaded assembly on {api.Side}.");
                return;
            }

            MethodInfo? originalMethod = AccessTools.Method(targetType, TargetMethodName, [typeof(float)]);
            if (originalMethod == null)
            {
                api.Logger.Error($"[{ModName}] Could not find {TargetClassName}.{TargetMethodName}(float) on {api.Side}.");
                return;
            }

            harmony ??= new Harmony($"{HarmonyId}.{api.Side}");
            MethodInfo? postfixMethod = AccessTools.Method(typeof(JauntMovePatch), nameof(JauntMovePatch.Postfix));
            harmony.Patch(originalMethod, postfix: new HarmonyMethod(postfixMethod));

            api.Logger.Notification($"[{ModName}] Successfully patched {TargetClassName}.{TargetMethodName} on {api.Side}.");
        }
        catch (Exception ex)
        {
            api.Logger.Error($"[{ModName}] Failed to apply patch on {api.Side}: {ex}");
        }
    }

    public override void Dispose()
    {
        if (System.Threading.Interlocked.Exchange(ref disposed, 1) == 1) return;

        if (sapi != null)
        {
            sapi.Event.PlayerNowPlaying -= OnPlayerNowPlaying;
        }

        harmony?.UnpatchAll($"{HarmonyId}.Client");
        harmony?.UnpatchAll($"{HarmonyId}.Server");
        harmony = null;

        base.Dispose();
    }
}