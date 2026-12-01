# _Template (copy-me starter for a new experiment)

Do not put real work here. Duplicate this folder to create a new experiment,
then rename it and edit the values below.

## How to create a new experiment

1. Duplicate `Assets/Simulations/_Template` and rename it to your experiment
   name in **PascalCase**, for example `Pendulum` or `WaveTank`.
2. Rename `Adilisha.Sim._Template.asmdef` to `Adilisha.Sim.<PascalName>.asmdef`
   and update the `"name"` and `"rootNamespace"` fields inside it.
3. Delete the `defineConstraints` entry (`ADILISHA_TEMPLATE_UNUSED`) so the
   assembly actually compiles.
4. Add your scene as `Scenes/<PascalName>.unity`.
5. Register the experiment slug and URL in
   `Assets/_Shared/Scripts/Navigation/ExperimentRegistry.cs`.
6. Add a station instance in `Assets/VirtualLab/Scenes/LabEnvironment.unity` and set
   its `slug` field to the new slug.
7. Create a matching Build Profile at
   `Assets/Settings/BuildProfiles/<PascalName>.asset` (see repository `README.md`).
8. Fill in this `README.md` with slug, title, embed URL.

## Metadata to fill in per experiment

| field      | value                                                    |
|------------|----------------------------------------------------------|
| slug       | `kebab-case-slug`                                        |
| title      | Human-readable title                                     |
| assembly   | `Adilisha.Sim.<PascalName>`                              |
| embed_url  | `https://lab.adilishastemlabs.com/sims/<slug>/`          |

Anything only used by this experiment stays inside this folder. Shared code
belongs in `Assets/_Shared`.
