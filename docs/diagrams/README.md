# Diagram and preview sources

`architecture.html` is the source of the architecture diagram in the main README. It is plain HTML, CSS and inline SVG. Light and dark colours come from `prefers-color-scheme`, so opening the file in a browser shows the version that matches your system theme.

`social-preview.html` is the source of `../images/social-preview.png`, the 1280 x 640 image for GitHub's social preview (Settings, General, Social preview). It uses `../images/hero.png`, so update the screenshots first.

The screenshots and `demo.gif` in `../images/` were captured from Rhino 8.37 on Windows at 100% scaling. They show a demo vase model and a reference image of it rendered with RhinoFrame.

## Render

Requires Node.js 18 or later. From this folder:

```powershell
npm install --no-save playwright sharp
npx playwright install chromium
node render.cjs
```

`render.cjs` opens the diagram in Chromium at 800 CSS px wide with a device scale factor of 2. It saves `../images/architecture-light.png` and `../images/architecture-dark.png` (1600 px wide), compressed with sharp's palette mode (libimagequant, the library pngquant uses). It stops with an error if any text overflows its card, a PNG is larger than 400 KB, or the browser can't trim text boxes (`text-box`, which keeps pill and tag text vertically centred). It then renders `social-preview.html` to `../images/social-preview.png` and checks that it stays under 1 MB.

When the code changes, update the boxes and arrows in `architecture.html` to match it, render again, and commit the HTML and both PNGs together.

## Credits

Icons are from [Lucide](https://lucide.dev) (lucide-static 1.86.0), pasted as inline SVG: `plug`, `square-terminal`, `panel-right`, `image`, `circle-play`, `picture-in-picture-2`, `braces` and `globe`.

```text
ISC License

Copyright (c) 2026 Lucide Icons and Contributors

Permission to use, copy, modify, and/or distribute this software for any
purpose with or without fee is hereby granted, provided that the above
copyright notice and this permission notice appear in all copies.

THE SOFTWARE IS PROVIDED "AS IS" AND THE AUTHOR DISCLAIMS ALL WARRANTIES
WITH REGARD TO THIS SOFTWARE INCLUDING ALL IMPLIED WARRANTIES OF
MERCHANTABILITY AND FITNESS. IN NO EVENT SHALL THE AUTHOR BE LIABLE FOR
ANY SPECIAL, DIRECT, INDIRECT, OR CONSEQUENTIAL DAMAGES OR ANY DAMAGES
WHATSOEVER RESULTING FROM LOSS OF USE, DATA OR PROFITS, WHETHER IN AN
ACTION OF CONTRACT, NEGLIGENCE OR OTHER TORTIOUS ACTION, ARISING OUT OF
OR IN CONNECTION WITH THE USE OR PERFORMANCE OF THIS SOFTWARE.
```
