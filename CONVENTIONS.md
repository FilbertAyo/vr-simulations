# Conventions

## Names and slugs

| Thing                             | Convention        | Example                       |
|-----------------------------------|-------------------|-------------------------------|
| Experiment folder under `Simulations/` | PascalCase   | `BuildCircuit`, `Pendulum`    |
| Scene file per experiment         | PascalCase.unity  | `BuildCircuit.unity`          |
| Assembly Definition               | `Adilisha.Sim.<Pascal>` | `Adilisha.Sim.BuildCircuit` |
| URL slug (Registry, Laravel, build folder) | kebab-case | `build-circuit`               |
| C# root namespace                 | matches asmdef `rootNamespace` | `Adilisha.Sim.BuildCircuit` |

The **slug is the source of truth**. It appears in:

- `ExperimentRegistry.cs`
- The `slug` field on each `Station`
- `AdilishaBuilder.cs` output directory
- The public URL under `lab.adilishastemlabs.com/sims/<slug>/`
- The Laravel catalog record

## Shared vs per-experiment

- Anything used by **only one** experiment lives inside that experiment's
  folder (`Assets/Simulations/<Name>/...`).
- Anything used by **two or more** experiments moves to `Assets/_Shared/...`.
- Anything used only by the lab shell lives in `Assets/LabEnvironment/...`.

Do not shortcut. It is cheaper to move an asset up later than to untangle a
shared folder that quietly grew per-experiment content.

## Assembly rules

- `Adilisha.Shared` has no in-project dependencies.
- `Adilisha.Lab` references `Adilisha.Shared` (and `Unity.InputSystem`).
- `Adilisha.Sim.*` references `Adilisha.Shared` only.
- No `Adilisha.Sim.A` may reference `Adilisha.Sim.B`. Experiments are isolated.
- Editor-only code goes in a nested `Editor/` folder with its own asmdef
  (`includePlatforms: ["Editor"]`).

## Bridge API (what every experiment can call)

From any script under `Adilisha.Sim.*` or `Adilisha.Lab`:

```csharp
using Adilisha.Shared.Bridge;
using Adilisha.Shared.Navigation;

// Read the Laravel-supplied context (userId, token, locale, returnUrl).
var ctx = LaravelBridge.Current;

// Send a custom event back to the host page.
LaravelBridge.SendEvent("progress", "{\"step\":3}");

// Open another experiment or come back to the lab.
ExperimentLauncher.Open("build-circuit");
ExperimentLauncher.ReturnToLab();
```

In the editor and standalone players the bridge falls back to a mock context
and log statements, so scenes still play without a browser host.

## URLs

- Dev URLs live in `ExperimentRegistry.s_devUrls`. Each experiment gets its
  own port; the Lab is always `8090`.
- Production URL is computed as `https://lab.adilishastemlabs.com/sims/<slug>/`
  by `ExperimentRegistry.GetProdUrl`. Do not hard-code URLs elsewhere.

## Scenes and Build settings

- Do **not** add every experiment scene to global
  `EditorBuildSettings.m_Scenes`. Each experiment is a single-scene build
  driven by `AdilishaBuilder` (or a Build Profile), so global scene list
  should stay minimal.

## Prefabs

- `LabPlayer.prefab` and `Stations/Station.prefab` are the canonical
  interaction pieces. Duplicate the Station prefab per experiment and set
  the `slug` field, do not copy-paste the script onto random GameObjects.

## Files that should never be committed

Already covered by [.gitignore](.gitignore):

- `Library/`, `Temp/`, `Logs/`, `UserSettings/`
- `Builds/` and any `Build/` directory
- IDE cruft (`*.csproj`, `*.sln`, `.idea/`, `.vs/`)

## New experiments checklist

- [ ] `Assets/Simulations/<PascalName>/` created from `_Template`
- [ ] `.asmdef` renamed and `defineConstraints` removed
- [ ] Scene at `Scenes/<PascalName>.unity`
- [ ] Slug added to `ExperimentRegistry`
- [ ] Entry + menu item added to `AdilishaBuilder`
- [ ] Station instance in `Lab.unity` set to the new slug
- [ ] `README.md` filled in (slug, title, embed URL)
- [ ] `Adilisha > Build > <Name> (WebGL)` produces `Builds/web/<slug>/`
- [ ] Laravel catalog row added
