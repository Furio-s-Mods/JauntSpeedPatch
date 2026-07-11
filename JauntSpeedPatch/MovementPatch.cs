using System;
using System.Collections.Generic;
using Vintagestory.API.Common;

namespace JauntSpeedPatch;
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