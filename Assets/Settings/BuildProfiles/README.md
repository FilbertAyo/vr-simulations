# Build Profiles

## Primary path: menu-driven builder

Prefer the pre-wired menu items. They pick the right scene, output folder, and
target for each experiment and do not depend on any Unity 6 Build Profile
asset existing on disk.

- **Adilisha > Build > Lab (WebGL)** -> `Builds/web/lab/`
- **Adilisha > Build > Build-Circuit (WebGL)** -> `Builds/web/build-circuit/`
- **Adilisha > Build > All WebGL** -> builds every registered experiment

Source: [Assets/_Shared/Scripts/Editor/AdilishaBuilder.cs](../../_Shared/Scripts/Editor/AdilishaBuilder.cs)

## Optional: Unity 6 Build Profile assets

If you want the visual `File > Build Profiles` window instead:

1. **File > Build Profiles**.
2. Click **+ Add Build Profile** > **WebGL**.
3. Save it here as `Lab.asset`.
4. In the profile:
   - **Scene List**: only `Assets/VirtualLab/Scenes/LabEnvironment.unity`
   - **Player Settings > Publishing Settings > Compression**: `Disabled` for
     the first local run (so Python's simple HTTP server can serve it);
     switch to `Brotli` for production.
5. Repeat for each experiment (`BuildCircuit.asset`,
   `Assets/Simulations/BuildCircuit/Scenes/BuildCircuit.unity`).

Either path produces the same output layout under `Builds/web/<slug>/`.
