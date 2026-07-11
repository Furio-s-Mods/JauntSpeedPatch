using System.Collections.Generic;

namespace JauntSpeedPatch;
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