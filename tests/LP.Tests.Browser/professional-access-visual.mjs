import assert from 'node:assert/strict';
import { createRequire } from 'node:module';
import { readFile, mkdir, access } from 'node:fs/promises';
import path from 'node:path';
import { fileURLToPath } from 'node:url';
const require = createRequire(import.meta.url);
const { chromium } = process.env.LLANPHARM_NODE_MODULES ? require(path.join(process.env.LLANPHARM_NODE_MODULES, 'playwright')) : require('playwright');
const root = path.resolve(path.dirname(fileURLToPath(import.meta.url)), '../..');
// Local verification only: no artifact upload or external destination is configured by this script.
const output = path.join(root, 'tmp/verification/professional-access');
await mkdir(output, { recursive: true });
const project = path.join(root, 'src/Frontend/Web/LP.UI.Blazor');
const assets = JSON.parse(await readFile(path.join(project, 'obj/project.assets.json'), 'utf8'));
const library = Object.entries(assets.libraries).find(([key]) => key.startsWith('MudBlazor/'))?.[1];
assert.ok(library, 'The restored MudBlazor dependency is required.');
let mudCss;
for (const folder of Object.keys(assets.packageFolders)) {
    const candidate = path.join(folder, library.path, 'staticwebassets/MudBlazor.min.css');
    try { await access(candidate); mudCss = candidate; break; } catch { /* Another restored package folder may own it. */ }
}
assert.ok(mudCss, 'Restored MudBlazor styles were not found.');
const css = (await Promise.all([mudCss, path.join(project, 'wwwroot/css/app.css'), path.join(project, 'obj/Release/net10.0/scopedcss/bundle/LP.UI.Blazor.styles.css')].map(file => readFile(file, 'utf8')))).join('\n');
const browser = await chromium.launch({ headless: true, ...(process.env.LLANPHARM_BROWSER_CHANNEL ? { channel: process.env.LLANPHARM_BROWSER_CHANNEL } : {}) });
const results = [];
try {
    for (const [name, expectedPanels] of [['management', 6], ['self-review', 2]]) {
        const html = await readFile(path.join(output, name + '.html'), 'utf8');
        for (const width of [1440, 390]) {
            const page = await browser.newPage({ viewport: { width, height: 1000 } });
            await page.route('**/*', route => route.abort());
            await page.setContent('<!doctype html><html><head><meta charset="utf-8"><style>' + css + '</style></head><body><main style="padding:24px;max-width:1440px;margin:auto">' + html + '</main></body></html>');
            assert.equal(await page.locator('[role=tabpanel]').count(), expectedPanels, name + ' rendered panels');
            for (let index = 0; index < expectedPanels; index++) {
                await page.evaluate(active => document.querySelectorAll('[role=tabpanel]').forEach((panel, current) => {
                    panel.style.display = current === active ? 'block' : 'none'; panel.hidden = current !== active;
                    panel.classList.toggle('mud-tab-panel-active', current === active);
                    if (current === active) panel.querySelectorAll('details').forEach(item => item.open = true);
                }), index);
                await page.evaluate(active => document.querySelectorAll('[role=tab]').forEach((tab, current) => { tab.classList.toggle('mud-tab-active', current === active); tab.setAttribute('aria-selected', String(current === active)); }), index);
                const defects = await page.locator('[role=tabpanel]:visible').evaluateAll(panels => {
                    const tables = panels.flatMap(panel => [...panel.querySelectorAll('table')]);
                    return {
                        mismatch: tables.some(table => {
                            const headings = table.querySelectorAll('thead tr:first-child th').length;
                            return [...table.querySelectorAll('tbody tr')].some(row => row.querySelectorAll('td').length > 1 && row.querySelectorAll('td').length !== headings);
                        }),
                        clipped: panels.flatMap(panel => [...panel.querySelectorAll('.mud-table-cell')]).some(cell => cell.scrollWidth > cell.clientWidth + 1)
                    };
                });
                assert.equal(defects.mismatch, false, name + ' panel ' + index + ' column mismatch');
                assert.equal(defects.clipped, false, name + ' panel ' + index + ' clipped cell');
                const overflow = await page.evaluate(() => document.body.scrollWidth > innerWidth);
                if (overflow) {
                    process.stdout.write(JSON.stringify(await page.locator('body *').evaluateAll(items => items.filter(item => item.getBoundingClientRect().right > innerWidth + 1).slice(-12).map(item => ({ tag: item.tagName, class: item.className, width: item.getBoundingClientRect().width, text: item.textContent?.slice(0, 80) })))));
                    await page.screenshot({ path: path.join(output, name + '-overflow-' + width + '.png'), fullPage: true });
                }
                assert.equal(overflow, false, name + ' panel ' + index + ' page overflow at ' + width);
                if ((name === 'management' && [1, 4, 5].includes(index)) || (name === 'self-review' && index === 1)) {
                    await page.screenshot({ path: path.join(output, name + '-panel-' + index + '-' + width + '.png'), fullPage: true });
                }
            }
            results.push({ name, width, panels: expectedPanels, overflow: false, clipped: false });
            await page.close();
        }
    }
    process.stdout.write(JSON.stringify({ passed: true, results }));
} finally { await browser.close(); }
