using System.Collections.Generic;
using Vintagestory.API.Common;

namespace JauntSpeedPatch;

public static class JauntMovePatch
{
    // Tracks unique "${side}:${fullCode}" pairs so each entity code logs once per side.
    private static readonly HashSet<string> loggedEntities = [];

    // Harmony injects instance fields using the ___ prefix (eagent on EntityBehaviorGait/EntityBehaviorJauntGait).
    public static void Postfix(EntityAgent ___eagent)
    {
        if (___eagent?.Code == null || ___eagent.Controls == null || JauntSpeedSystem.Config == null) return;

        string fullCode = ___eagent.Code.ToString();
        string domain = ___eagent.Code.Domain;
        EnumAppSide side = ___eagent.Api?.Side ?? EnumAppSide.Universal;

        float targetWalkMult = JauntSpeedSystem.Config.GlobalDefaultWalkMultiplier;
        float targetFlyMult = JauntSpeedSystem.Config.GlobalDefaultFlyMultiplier;
        string matchSource = "Global";

        if (JauntSpeedSystem.Config.SpecificEntityOverrides != null &&
            JauntSpeedSystem.Config.SpecificEntityOverrides.TryGetValue(fullCode, out MovementSettings? specificSettings) &&
            specificSettings != null)
        {
            targetWalkMult = specificSettings.Walk;
            targetFlyMult = specificSettings.Fly;
            matchSource = "SpecificOverride";
        }
        else if (JauntSpeedSystem.Config.DomainDefaults != null &&
                 JauntSpeedSystem.Config.DomainDefaults.TryGetValue(domain, out MovementSettings? domainSettings) &&
                 domainSettings != null)
        {
            targetWalkMult = domainSettings.Walk;
            targetFlyMult = domainSettings.Fly;
            matchSource = "DomainDefault";
        }

        bool shouldLog;
        lock (loggedEntities)
        {
            shouldLog = loggedEntities.Add($"{side}:{fullCode}");
        }

        if (shouldLog)
        {
            // ___eagent.Api?.Logger.Notification(
            //     $"[{JauntSpeedSystem.ModName}] Postfix hit on {side} | Entity={fullCode} | Source={matchSource} | Walk={targetWalkMult} | Fly={targetFlyMult}");
        }

        var controls = ___eagent.Controls;

        if (controls.IsFlying)
        {
            controls.FlyVector.Mul(targetFlyMult);
            controls.WalkVector.Mul(targetWalkMult);
            return;
        }

        controls.WalkVector.Mul(targetWalkMult);

        if (___eagent.Swimming)
        {
            double swimY = controls.FlyVector.Y;
            controls.FlyVector.Set(controls.WalkVector);
            controls.FlyVector.Y = swimY;
        }
    }
}