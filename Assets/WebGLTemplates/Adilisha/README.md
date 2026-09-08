# Adilisha WebGL Template

Custom loading page + chrome for every experiment we ship. Replaces Unity's
default template so the browser never shows Unity branding.

## Files

```
Adilisha/
  index.html                      # markup + Unity loader bootstrap
  TemplateData/
    style.css                     # brand theme (CSS variables at the top)
    adilisha-logo.png             # white wordmark shown during load
    favicon.png                   # blue headset, browser tab icon
```

Unity substitutes `{{{ PRODUCT_NAME }}}`, `{{{ COMPANY_NAME }}}`,
`{{{ PRODUCT_VERSION }}}`, `{{{ LOADER_FILENAME }}}`,
`{{{ DATA_FILENAME }}}`, `{{{ FRAMEWORK_FILENAME }}}`, and
`{{{ CODE_FILENAME }}}` at build time.

## Selecting the template

Once, per Unity project:

1. **Edit > Project Settings > Player > Settings for Web, Facebook and Games**.
2. Expand **Resolution and Presentation**.
3. **WebGL Template** > pick **Adilisha**.
4. Save the project (`Cmd+S`).

Now every `Adilisha > Build > ... (WebGL)` uses this template automatically.

## Swapping the brand art

Canonical copies live in `Assets/_Shared/Art/Brand/`. The template copies
used by WebGL are:

- **Logo**: `TemplateData/adilisha-logo.png` (white wordmark on black)
- **Favicon**: `TemplateData/favicon.png` (blue headset)

Overwrite those two files (and the copies under `_Shared/Art/Brand/`) then
rebuild. The loader uses `mix-blend-mode: screen` so the black plate drops
out against the navy background.

## Rebranding across the project

Change the CSS variables at the top of `style.css`:

```css
:root {
  --adilisha-bg:       #0F172A;
  --adilisha-accent:   #3B82F6;
  --adilisha-accent-2: #60A5FA;
  ...
}
```

Every experiment build inherits the new palette on the next build.

## postMessage contract

`index.html` posts two events to the parent window on top of anything
`LaravelBridge.SendEvent` emits from Unity:

| type    | when                                                           |
|---------|----------------------------------------------------------------|
| `ready` | Unity instance has finished loading; safe to reveal the iframe |
| `error` | Loader failed; body contains a human-readable message          |

Both are wrapped in `{ source: "adilisha-lab", type, payload }` so Laravel
can filter with a single guard.

## About the Unity splash screen

The "Made with Unity" splash that plays *before* our loader is a Unity
engine feature, not part of this template. On Unity Personal it cannot be
removed. On Unity Pro, disable it in **Player Settings > Splash Image**.
