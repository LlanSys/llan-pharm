import assert from 'node:assert/strict';
import { createRequire } from 'node:module';
import path from 'node:path';
import { mkdir, mkdtemp } from 'node:fs/promises';
const require = createRequire(import.meta.url);
const { chromium } = process.env.LLANPHARM_NODE_MODULES
    ? require(path.join(process.env.LLANPHARM_NODE_MODULES, 'playwright')) : require('playwright');
const output = path.join(process.cwd(), 'tmp/verification/budget-returns');
await mkdir(output, { recursive: true });
const profile = await mkdtemp(path.join(output, 'synthetic-return-profile-'));
const options = { headless: true, ...(process.env.LLANPHARM_BROWSER_CHANNEL ? { channel: process.env.LLANPHARM_BROWSER_CHANNEL } : {}) };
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
    await page.getByRole('button', { name: 'Freeze unused budgets', exact: true }).click();
    const handoff = page.getByLabel('Return handoff for your manager', { exact: true });
    await handoff.waitFor();
    const code = await handoff.inputValue();
    assert.ok(code.length > 100);
    await page.getByText(/Frozen — Return Pending/).waitFor();
    await page.screenshot({ path: path.join(output, 'return-frozen-online.png'), fullPage: true });
    const response = await page.evaluate(async code => {
        const response = await fetch('/test/complete-unused-return', { method: 'POST', headers: { 'Content-Type': 'application/json' },
            body: JSON.stringify(JSON.parse(atob(code))) });
        return response.status;
    }, code);
    assert.equal(response, 503);
    await context.close();
    context = await chromium.launchPersistentContext(profile, options);
    await context.setOffline(true);
    page = context.pages()[0] || await context.newPage();
    await page.goto(process.env.LP_TEST_TILL_ORIGIN);
    await page.getByText('Registered locally', { exact: true }).waitFor();
    await page.getByRole('button', { name: 'Check saved allocations', exact: true }).click();
    await page.getByText(/Frozen — Return Pending/).waitFor();
    await page.screenshot({ path: path.join(output, 'return-frozen-offline.png'), fullPage: true });
    await context.setOffline(false);
    await page.getByRole('button', { name: 'Refresh first page', exact: true }).click();
    await page.getByText(/Returned — Reservation Released/).waitFor();
    assert.equal(await page.getByLabel('Return handoff for your manager', { exact: true }).count(), 0);
    await context.close();
    context = await chromium.launchPersistentContext(profile, options);
    await context.setOffline(true);
    page = context.pages()[0] || await context.newPage();
    await page.goto(process.env.LP_TEST_TILL_ORIGIN);
    await page.getByText('Registered locally', { exact: true }).waitFor();
    await page.getByRole('button', { name: 'Check saved allocations', exact: true }).click();
    await page.getByText(/Returned — Reservation Released/).waitFor();
    const legacyFence = await page.evaluate(async () => {
        const store = await (await import('/js/offline/till-store.js')).openTillStore();
        try {
            const state = await store.readAuthorityContext();
            try { await store.storeGrant({ id: crypto.randomUUID(), scope: state.receipt,
                productId: crypto.randomUUID(), batchId: crypto.randomUUID(), quantity: 1 }); }
            catch (error) { return error.code; }
        } finally { store.close(); }
    });
    assert.equal(legacyFence, 'return_frozen');
    await page.screenshot({ path: path.join(output, 'return-confirmed-offline.png'), fullPage: true });
    process.stdout.write(JSON.stringify({ frozenAfterLostReply: true, returnedOffline: true, legacyFence }));
} finally { await context.close(); }
