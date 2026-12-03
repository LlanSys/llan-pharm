import assert from 'node:assert/strict';
import { createRequire } from 'node:module';
import path from 'node:path';
import { mkdir, mkdtemp } from 'node:fs/promises';

const require = createRequire(import.meta.url);
const { chromium } = process.env.LLANPHARM_NODE_MODULES
    ? require(path.join(process.env.LLANPHARM_NODE_MODULES, 'playwright')) : require('playwright');
const output = path.join(process.cwd(), 'tmp/verification/enrollment');
await mkdir(output, { recursive: true });
const profile = await mkdtemp(path.join(output, 'synthetic-profile-'));
const options = { headless: true,
    ...(process.env.LLANPHARM_BROWSER_CHANNEL ? { channel: process.env.LLANPHARM_BROWSER_CHANNEL } : {}) };
let context = await chromium.launchPersistentContext(profile, options);
try {
    let page = context.pages()[0] || await context.newPage();
    await page.goto(process.env.LP_TEST_TILL_ORIGIN);
    await page.getByText('Available', { exact: true }).waitFor();
    await page.evaluate(async () => { await navigator.serviceWorker.ready; });
    let intercepted = false;
    await page.route('**/api/v1/operations/pairing', async route => {
        if (!intercepted) {
            intercepted = true;
            const response = await route.fetch();
            assert.equal(response.status(), 200);
            // The actual API has committed; simulate a response lost before reaching the browser.
            await route.abort('connectionreset');
        } else await route.continue();
    });
    await page.getByLabel('Pairing code', { exact: true }).fill(process.env.LP_TEST_PAIRING_CODE);
    await page.getByRole('button', { name: 'Register this till' }).click();
    await page.getByRole('alert').filter({ hasText: 'Registration could not finish' }).waitFor();
    const before = await page.evaluate(async () => {
        const module = await import('/js/offline/till-store.js');
        const store = await module.openTillStore();
        try { return (await store.prepareEnrollment()).installationId; } finally { store.close(); }
    });
    // Restart the actual browser process before retrying: the key must survive beyond memory.
    await context.close();
    context = await chromium.launchPersistentContext(profile, options);
    page = context.pages()[0] || await context.newPage();
    await page.goto(process.env.LP_TEST_TILL_ORIGIN);
    await page.getByText('Available', { exact: true }).waitFor();
    await page.getByLabel('Pairing code', { exact: true }).fill(process.env.LP_TEST_PAIRING_CODE);
    await page.getByRole('button', { name: 'Register this till' }).click();
    await page.getByText('Registered locally', { exact: true }).waitFor();
    await page.getByText('Main pharmacy', { exact: true }).waitFor();
    assert.equal(await page.getByLabel('Pairing code', { exact: true }).count(), 0);
    const identity = await page.evaluate(async () => {
        const module = await import('/js/offline/till-store.js');
        const store = await module.openTillStore();
        try {
            const identity = await store.prepareEnrollment();
            let privateKeyExportable = true;
            try { await crypto.subtle.exportKey('pkcs8', identity.privateKey); }
            catch { privateKeyExportable = false; }
            return { installationId: identity.installationId, privateKeyExportable };
        } finally { store.close(); }
    });
    assert.equal(identity.installationId, before);
    assert.equal(identity.privateKeyExportable, false);
    await page.screenshot({ path: path.join(output, 'registered-till.png'), fullPage: true });
    await context.setOffline(true);
    await page.reload();
    await page.getByText('Registered locally', { exact: true }).waitFor();
    await page.getByText('Front till', { exact: true }).waitFor();
    await page.screenshot({ path: path.join(output, 'registered-till-offline.png'), fullPage: true });
    process.stdout.write(JSON.stringify(identity));
} finally { await context.close(); }
