// Renders architecture.html to docs/images/architecture-light.png and
// docs/images/architecture-dark.png (800 CSS px wide at device scale factor 2),
// then compresses both with sharp's palette mode (libimagequant, as used by pngquant).
//
// Usage, from this folder:
//   npm install --no-save playwright sharp
//   npx playwright install chromium
//   node render.cjs

const path = require("path");
const { pathToFileURL } = require("url");
const { chromium } = require("playwright");
const sharp = require("sharp");

const source = path.join(__dirname, "architecture.html");
const outputDirectory = path.join(__dirname, "..", "images");
const maximumBytes = 400 * 1024;

/**
 * Fails when any text is wider than its card, the tags spill out of their panel,
 * or the browser cannot trim text boxes (pill and tag text would then sit low).
 */
async function assertNothingOverflows(page) {
  const problems = await page.evaluate(() => {
    const found = [];
    if (!CSS.supports("text-box", "trim-both cap alphabetic") ||
        !CSS.supports("text-box", "trim-both ex alphabetic")) {
      found.push("this Chromium does not support text-box trimming; update Playwright");
    }
    for (const card of document.querySelectorAll(".card")) {
      const cardBox = card.getBoundingClientRect();
      for (const line of card.querySelectorAll(".title, .subtitle")) {
        const lineBox = line.getBoundingClientRect();
        if (line.scrollWidth > line.clientWidth + 1 || lineBox.right > cardBox.right - 10) {
          found.push(`text too wide: "${line.textContent}"`);
        }
      }
    }
    const coreGroup = document.querySelector('[data-group="core"]').getBoundingClientRect();
    for (const tags of document.querySelectorAll(".tags")) {
      const last = tags.lastElementChild.getBoundingClientRect();
      if (last.bottom > coreGroup.bottom - 12) {
        found.push(`tags end at ${last.bottom}px, too close to the panel edge at ${coreGroup.bottom}px`);
      }
    }
    return found;
  });

  if (problems.length > 0) {
    throw new Error("Layout problems:\n" + problems.join("\n"));
  }
}

async function main() {
  const browser = await chromium.launch();
  try {
    for (const colorScheme of ["light", "dark"]) {
      const page = await browser.newPage({
        viewport: { width: 800, height: 1042 },
        deviceScaleFactor: 2,
        colorScheme,
      });
      await page.goto(pathToFileURL(source).href);
      await page.evaluate(() => document.fonts.ready);
      await assertNothingOverflows(page);

      const raw = await page.locator("#diagram").screenshot({ type: "png" });
      const output = path.join(outputDirectory, `architecture-${colorScheme}.png`);
      const info = await sharp(raw)
        .png({ palette: true, quality: 90, effort: 10, compressionLevel: 9 })
        .toFile(output);

      if (info.size > maximumBytes) {
        throw new Error(`${output} is ${info.size} bytes, over the ${maximumBytes}-byte limit.`);
      }

      console.log(`${output}: ${info.width}x${info.height}, ${info.size} bytes`);
      await page.close();
    }

    // GitHub social preview: 1280 x 640, under 1 MB, built around ../images/hero.png.
    const preview = await browser.newPage({ viewport: { width: 1280, height: 640 }, deviceScaleFactor: 1 });
    await preview.goto(pathToFileURL(path.join(__dirname, "social-preview.html")).href);
    await preview.evaluate(async () => {
      await document.fonts.ready;
      await Promise.all([...document.images].map((image) => image.decode()));
    });
    const previewRaw = await preview.locator("#preview").screenshot({ type: "png" });
    const previewOutput = path.join(outputDirectory, "social-preview.png");
    const previewInfo = await sharp(previewRaw)
      .png({ palette: true, quality: 92, effort: 10, compressionLevel: 9 })
      .toFile(previewOutput);
    if (previewInfo.size > 1024 * 1024) {
      throw new Error(`${previewOutput} is ${previewInfo.size} bytes, over the 1 MB limit.`);
    }
    console.log(`${previewOutput}: ${previewInfo.width}x${previewInfo.height}, ${previewInfo.size} bytes`);
    await preview.close();
  } finally {
    await browser.close();
  }
}

main().catch((error) => {
  console.error(error);
  process.exit(1);
});
