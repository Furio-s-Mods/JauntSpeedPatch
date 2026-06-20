# JauntSpeedPatch

A server-only utility mod for **Vintage Story (v1.22 / .NET 10)**. 

This mod dynamically hooks into the **Jaunt** mod's gait calculation mechanics using Harmony patches to seamlessly balance and throttle riding entity velocities (such as **Equus** horses) directly on the server-side, with zero client-side footprint.

## Features

* **Server-Only Execution:** Clients do not need to download or install this mod; all physics calculations are handled on the server.
* **Zero Tick Overhead:** Uses optimized Harmony field injection (`___eagent`), avoiding costly runtime reflection operations on entity movement frames.
* **Hierarchical Cascading Config:** Implements a strict fallback prioritization matrix (Specific Entity Override ➔ Domain Default Mapping ➔ Global Fallback Settings).
* **Startup Logging:** Diagnostics automatically log individual entity codes exactly once upon discovery to assist server owners in mapping configurations.

---

## Configuration

Upon the first server startup with this mod loaded, a configuration file named `jauntspeedpatchConfig.json` will be automatically generated inside the server's `ModConfig/` directory.

### Configuration Hierarchy Logic
1. **SpecificEntityOverrides**: Direct match on the full entity asset string (highest priority).
2. **DomainDefaults**: Mod-wide domain matches (e.g., handles every horse under the `equus` mod namespace).
3. **Global Defaults**: Fallback multipliers applied if an entity matches no customized parameters.

### Sample Configuration Layout (really slow!!!)
```json
{
  "GlobalDefaultWalkMultiplier": 0.1, // 1 = normal speed, 2 = double speeeed!
  "GlobalDefaultFlyMultiplier": 0.1,
  "DomainDefaults": {
    "equus": {
      "Walk": 0.15,
      "Fly": 0.15
    }
  },
  "SpecificEntityOverrides": {
    "equus:pegasus": {
      "Walk": 0.2,
      "Fly": 0.5
    }
  }
}
```

---

## Development & Building

The project project files utilize localized property sheets to prevent absolute system path pollution inside the repository.

### Prerequisites
* .NET 10 SDK
* Vintage Story v1.22 (Server or Game installations)

### Setup & Local Compilation
1. Clone the repository.
2. In the project root directory, locate or create a file named `Directory.Build.props.user`.
3. Populate the file with your local path pointing to the installation root directory of Vintage Story:

```xml
<Project>
  <PropertyGroup>
    <VINTAGE_STORY_PATH>C:\Users\YOUR_USERNAME\AppData\Roaming\Vintagestory</VINTAGE_STORY_PATH>
  </PropertyGroup>
</Project>
```

Alternatively, you can expose a system-wide environment variable named `VINTAGE_STORY` containing the path.

4. Run compilation via CLI or your IDE:
```bash
dotnet build -c Release
```

### Shipment / Distribution Structure
To share or upload this mod to a server, build the solution and extract only these target components into a `.zip` package:
* `modinfo.json`
* `JauntSpeedPatch.dll`

*(Note: `.pdb` debug symbols and `.deps.json` runtime metadata files are excluded from production releases by git defaults).*

---

## Dependencies
* **Vintage Story Core Engine** (v1.22)
* **Jaunt Mod** (Target assembly hookpoint)
