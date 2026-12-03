# Adilisha Simulations

Unity 6 (6000.6.8f1, URP) project that produces one WebGL build **per
experiment**, hosted at `lab.adilishastemlabs.com`. The main Laravel app at
`adilishastemlabs.com` owns users, access, and catalog; it opens each
experiment via its URL.

```
adilishastemlabs.com          ->  auth, catalog, "Open lab" links
lab.adilishastemlabs.com/
  sims/lab/                   ->  walkable 3D Adilisha lab
  sims/build-circuit/         ->  Build a Circuit experiment
  sims/<slug>/                ->  every future experiment
```

## Repository layout

```
Assets/
  WebGLTemplates/
    Adilisha/         # branded loading screen + favicon used by every WebGL build
  _Shared/            # code, art, and prefabs used by more than one experiment
    Scripts/
      Bridge/         # LaravelBridge.cs + LaravelBridge.jslib (Unity <-> JS)
      Navigation/     # ExperimentRegistry, ExperimentLauncher
      Loading/        # shared loading screen
      Editor/         # menu-driven builder (Adilisha > Build > ...)
  VirtualLab/         # generated science lab and experiment controls
    Editor/           # lab environment and experiment scene builders
    Scripts/          # circuit, reaction, camera, and experiment logic
    Textures/         # CC0 environment materials and sky
  Simulations/
    BuildCircuit/     # first experiment (its own WebGL build)
    ChemicalKinetics/ # indoor laboratory disappearing-cross practical
    _Template/        # copy-me starter for the next experiment
  Settings/
    BuildProfiles/    # optional Unity 6 Build Profile assets
Builds/               # gitignored; WebGL output lands here
```

See [Assets/VirtualLab/README.txt](Assets/VirtualLab/README.txt),
[Assets/Simulations/BuildCircuit/README.md](Assets/Simulations/BuildCircuit/README.md),
[Assets/Simulations/ChemicalKinetics/README.md](Assets/Simulations/ChemicalKinetics/README.md),
[Assets/Simulations/_Template/README.md](Assets/Simulations/_Template/README.md),
and [CONVENTIONS.md](CONVENTIONS.md).

## First-time setup

1. Install **Unity 6000.6.8f1** via Unity Hub (matches
   [ProjectSettings/ProjectVersion.txt](ProjectSettings/ProjectVersion.txt)).
2. In Unity Hub, add the **WebGL Build Support** module for that editor.
3. Open this folder in Unity Hub. First open compiles all asmdefs; wait for
   the spinner to finish.
4. **Tools > Virtual Lab > Build Lab Environment** (generates and saves
   `Assets/VirtualLab/Scenes/LabEnvironment.unity`).
5. Press **Play**. Use the view buttons to switch around the lab; hold the
   right mouse button and drag to rotate, and scroll to zoom.

## One-time WebGL settings

**Edit > Project Settings > Player > Settings for Web, Facebook and Games**:

1. **Company Name**: `Adilisha STEM Labs`
2. **Product Name**: name of the current build's experiment
   (e.g. `Adilisha Virtual Lab` or `Build Circuit`)
3. **Resolution and Presentation > WebGL Template**: **Adilisha**
   (kills Unity's default loader chrome; see
   [Assets/WebGLTemplates/Adilisha/README.md](Assets/WebGLTemplates/Adilisha/README.md))
4. **Publishing Settings > Compression Format**: **Disabled** for local
   testing (Python's simple HTTP server does not send the matching
   `Content-Encoding`). Switch to **Brotli** for production.

## Running an experiment in the browser (local)

Two supported paths.

### Option A - menu-driven (recommended)

1. In Unity: **Adilisha > Build > Build-Circuit (WebGL)**.
2. Output lands at `Builds/web/build-circuit/`.
3. Serve it (compression disabled by default keeps this simple):

   ```bash
   cd Builds/web/build-circuit
   python3 -m http.server 8091
   ```

4. Open <http://localhost:8091>.

Repeat with **Adilisha > Build > Lab (WebGL)** on port 8090 to walk the lab.

### Chemical kinetics laboratory practical

1. Select **Adilisha > Scenes > Build Chemical Kinetics Lab** to generate
   the one-bench practical using the indoor teaching-laboratory layout, with
   the rear counter simplified to its sink and cabinets and a visible set of
   practical apparatus.
2. Open `Assets/Simulations/ChemicalKinetics/Scenes/ChemicalKinetics.unity`
   and press **Play**.
3. Use the mouse to drag reagents into the measuring cylinders and transfer
   measured solutions to the beaker. Adding acid starts the stopwatch; drag
   the beaker to the water bath to change its temperature. Press **R** to reset
   or **C** to copy recorded results.
4. For WebGL, select **Adilisha > Build > Chemical-Kinetics (WebGL)**. The
   output lands at `Builds/web/chemical-kinetics/`; serve it locally on port
   8092 for testing.

### Option B - Unity's Build And Run

**File > Build Profiles**, select the WebGL profile you created (see
[Assets/Settings/BuildProfiles/README.md](Assets/Settings/BuildProfiles/README.md)),
then **Build And Run**. Unity picks the port and opens a browser.

## Adding a new experiment

1. Duplicate `Assets/Simulations/_Template` and rename it in **PascalCase**
   (for example `Pendulum`). Rename the `.asmdef` too and update its
   `name` and `rootNamespace`.
2. Delete the `defineConstraints` line in the new asmdef so it compiles.
3. Move / build the experiment scene into `Scenes/<PascalName>.unity`.
4. Register the slug and URL in
   [Assets/_Shared/Scripts/Navigation/ExperimentRegistry.cs](Assets/_Shared/Scripts/Navigation/ExperimentRegistry.cs).
5. Add an entry to `Experiments` in
   [Assets/_Shared/Scripts/Editor/AdilishaBuilder.cs](Assets/_Shared/Scripts/Editor/AdilishaBuilder.cs)
   and matching `[MenuItem]` methods (copy the existing pattern).
6. In `Lab.unity`, duplicate a `Station` and set its `slug` to the new
   experiment's kebab-case slug.
7. Fill in the new experiment's `README.md` with slug, title, and embed URL.

## Wiring it into Laravel

Each experiment is an iframe with a stable URL:

```html
<iframe
  src="https://lab.adilishastemlabs.com/sims/build-circuit/?uid={{ $user->id }}&token={{ $token }}"
  allow="fullscreen"
  style="width:100%;height:80vh;border:0">
</iframe>
```

Laravel listens for `window.postMessage` events shaped like:

```js
{ source: "adilisha-lab", type: "open-experiment", payload: { slug: "build-circuit" } }
```

Types the bridge currently emits:

| type                | when                                     |
|---------------------|------------------------------------------|
| `open-experiment`   | Player clicks a station in the lab       |
| `return-to-lab`     | Experiment calls `ReturnToLab`           |
| `<custom>`          | Any `LaravelBridge.SendEvent("...", ..)` |

See [Assets/_Shared/Scripts/Bridge/LaravelBridge.cs](Assets/_Shared/Scripts/Bridge/LaravelBridge.cs)
and [Assets/_Shared/Scripts/Bridge/LaravelBridge.jslib](Assets/_Shared/Scripts/Bridge/LaravelBridge.jslib).
