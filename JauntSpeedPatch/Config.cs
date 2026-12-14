using System.Collections.Generic;
using ProtoBuf;

namespace JauntSpeedPatch;

[ProtoContract]
public class MovementSettings
{
    [ProtoMember(1)]
    public float Walk { get; set; }

    [ProtoMember(2)]
    public float Fly { get; set; }
}

[ProtoContract]
public class JauntSpeedConfig
{
    [ProtoMember(1)]
    public float GlobalDefaultWalkMultiplier { get; set; }

    [ProtoMember(2)]
    public float GlobalDefaultFlyMultiplier { get; set; }

    [ProtoMember(3)]
    public Dictionary<string, MovementSettings> DomainDefaults { get; set; } = [];

    [ProtoMember(4)]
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

[ProtoContract]
public class ConfigSyncPacket
{
    [ProtoMember(1)]
    public JauntSpeedConfig Config { get; set; } = new();
}