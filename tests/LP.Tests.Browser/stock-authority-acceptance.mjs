import assert from 'node:assert/strict';
import { createRequire } from 'node:module';
import path from 'node:path';
import { mkdir, mkdtemp } from 'node:fs/promises';
const require = createRequire(import.meta.url);
const { chromium } = process.env.LLANPHARM_NODE_MODULES
    ? require(path.join(process.env.LLANPHARM_NODE_MODULES, 'playwright')) : require('playwright');
const output = path.join(process.cwd(), 'tmp/verification/authority');
await mkdir(output, { recursive: true });
const profile = await mkdtemp(path.join(output, 'synthetic-browser-profile-'));
const options = { headless: true,
    ...(process.env.LLANPHARM_BROWSER_CHANNEL ? { channel: process.env.LLANPHARM_BROWSER_CHANNEL } : {}) };
let context = await chromium.launchPersistentContext(profile, options);
try {
    let page = context.pages()[0] || await context.newPage();
    await page.goto(process.env.LP_TEST_TILL_ORIGIN);
    await page.getByText('Available', { exact: true }).waitFor();
    await page.evaluate(async () => { await navigator.serviceWorker.ready; });
    await page.getByLabel('Pairing code', { exact: true }).fill(process.env.LP_TEST_PAIRING_CODE);
    await page.getByRole('button', { name: 'Register this till', exact: true }).click();
    await page.getByText('Registered locally', { exact: true }).waitFor();
    await page.getByRole('button', { name: 'Refresh first page', exact: true }).click();
    await page.getByText('Synthetic stock', { exact: true }).waitFor();
    const online = await page.evaluate(async () => {
        const authority = await import('/js/offline/stock-authority-client.js');
        const status = await authority.readStockAllocations(Date.now());
        const store = await (await import('/js/offline/till-store.js')).openTillStore();
        try {
            const grant = status.items[0];
            const context = await store.readAuthorityContext();
            let privateKeyExportable = true;
            try { await crypto.subtle.exportKey('pkcs8', context.identity.privateKey); }
            catch { privateKeyExportable = false; }
            return { quantity: grant.quantity, primitiveGrant: (await store.readGrant(grant.id)) ?? null, privateKeyExportable };
        } finally { store.close(); }
    });
    assert.equal(online.quantity, 40);
    assert.equal(online.primitiveGrant, null);
    assert.equal(online.privateKeyExportable, false);
    await page.screenshot({ path: path.join(output, 'signed-allocation-online.png'), fullPage: true });
    await context.close();
    context = await chromium.launchPersistentContext(profile, options);
    await context.setOffline(true);
    page = context.pages()[0] || await context.newPage();
    await page.goto(process.env.LP_TEST_TILL_ORIGIN);
    await page.getByText('Registered locally', { exact: true }).waitFor();
    await page.getByRole('button', { name: 'Check saved allocations', exact: true }).click();
    await page.getByText('Synthetic stock', { exact: true }).waitFor();
    await page.screenshot({ path: path.join(output, 'signed-allocation-offline.png'), fullPage: true });
    process.stdout.write(JSON.stringify({ ...online, reopenedOffline: true }));
} finally { await context.close(); }
