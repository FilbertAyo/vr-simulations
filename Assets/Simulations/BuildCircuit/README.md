# Build a Circuit

**Slug:** `build-circuit`
**Title:** Build a Circuit
**Assembly:** `Adilisha.Sim.BuildCircuit`

## What this experiment does

Placeholder. Interactive electronics workbench where the student wires up
components (batteries, bulbs, resistors, switches) and observes current flow.

## Layout

```
BuildCircuit/
  Scenes/BuildCircuit.unity   # the experiment scene (single-scene build)
  Scripts/                    # code lives inside Adilisha.Sim.BuildCircuit asmdef
  Prefabs/                    # components, workbench props
  Art/                        # textures, materials, models specific to this lab
  UI/                         # experiment-specific HUD / panels
```

Anything used by more than one experiment belongs in `Assets/_Shared`, not here.

## Local URL

- Dev build served from `Builds/web/build-circuit/` -> `http://localhost:8080/`
- Prod: `https://lab.adilishastemlabs.com/sims/build-circuit/`

## Registering in Laravel

Add a catalog entry with:

| field      | value                                                         |
|------------|---------------------------------------------------------------|
| slug       | `build-circuit`                                               |
| title      | Build a Circuit                                               |
| embed_url  | `https://lab.adilishastemlabs.com/sims/build-circuit/`        |

## Build

Use the `BuildCircuit` Build Profile (see repository `README.md`).
