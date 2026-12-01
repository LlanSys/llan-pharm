import assert from 'node:assert/strict';
import { createRequire } from 'node:module';
import path from 'node:path';
import { mkdir, mkdtemp } from 'node:fs/promises';
const require = createRequire(import.meta.url);
const { chromium } = process.env.LLANPHARM_NODE_MODULES ? require(path.join(process.env.LLANPHARM_NODE_MODULES, 'playwright')) : require('playwright');
const output = path.join(process.cwd(), 'tmp/verification/inventory-journal');
await mkdir(output, { recursive: true });
const scenario = process.env.LP_JOURNAL_SCENARIO;
const profile = await mkdtemp(path.join(output, 'synthetic-' + scenario + '-'));
const options = { headless: true, ...(process.env.LLANPHARM_BROWSER_CHANNEL ? { channel: process.env.LLANPHARM_BROWSER_CHANNEL } : {}) };
const origin = process.env.LP_TEST_TILL_ORIGIN;
const passphrase = 'Synthetic inventory passphrase';
const browserErrors = [];
function monitorPage(page) {
    page.on('pageerror', error => browserErrors.push(error.message.slice(0,4000)));
    page.on('console', message => { if (message.type() === 'error') browserErrors.push(message.text().slice(0,4000)); });
}
let context = await chromium.launchPersistentContext(profile, options);
context.pages().forEach(monitorPage); context.on('page', monitorPage);
async function count(page, label) { return Number(await page.locator('dl > div').filter({ has: page.getByText(label, { exact: true }) }).locator('dd').innerText()); }
async function waitCount(page, label, value) { await page.waitForFunction(({ label, value }) => [...document.querySelectorAll('dl > div')].some(row => row.querySelector('dt')?.textContent === label && row.querySelector('dd')?.textContent === String(value)), { label, value }); }
async function unlock(page) {
    await page.getByLabel('Staff account', { exact: true }).selectOption({ index: 1 });
    await page.getByLabel('Local staff passphrase', { exact: true }).fill(passphrase);
    await page.getByRole('button', { name: 'Unlock staff access', exact: true }).click();
    await page.waitForFunction(() => [...document.querySelectorAll('dl > div')].some(row => row.querySelector('dt')?.textContent === 'Current staff account' && row.querySelector('dd')?.textContent !== 'Locked'));
}
try {
    let page = context.pages()[0] || await context.newPage();
    await page.goto(origin);
    await page.getByText('Available', { exact: true }).waitFor();
    await page.evaluate(async () => { await navigator.serviceWorker.ready; });
    await page.getByLabel('Pairing code', { exact: true }).fill(process.env.LP_TEST_PAIRING_CODE);
    await page.getByRole('button', { name: 'Register this till', exact: true }).click();
    await page.getByText('Registered locally', { exact: true }).waitFor();
    await page.goto(origin + '/inventory-use');
    await page.getByRole('button', { name: 'Refresh inventory rights', exact: true }).click();
    await page.getByText('40 each remaining', { exact: false }).waitFor();
    await page.getByLabel('New local staff passphrase', { exact: true }).fill(passphrase);
    await page.getByRole('button', { name: 'Prepare staff key', exact: true }).click();
    const handoff = page.getByLabel('Staff key handoff', { exact: true });
    await handoff.waitFor();
    const code = await handoff.inputValue();
    const envelope = await page.evaluate(async code => {
        const response = await fetch('/test/authorize-inventory-staff', { method: 'POST', headers: { 'Content-Type': 'application/json' }, body: JSON.stringify(JSON.parse(atob(code))) });
        if (!response.ok) throw new Error('Test staff authorization failed: ' + response.status);
        return btoa(JSON.stringify(await response.json()));
    }, code);
    await page.getByLabel('Signed staff response', { exact: true }).fill(envelope);
    await page.getByRole('button', { name: 'Save signed staff access', exact: true }).click();
    await page.getByLabel('Staff account', { exact: true }).locator('option').nth(1).waitFor({ state: 'attached' });
    await page.getByLabel('Staff account', { exact: true }).selectOption({ index: 1 });
    await page.getByLabel('Local staff passphrase', { exact: true }).fill('wrong synthetic passphrase');
    await page.getByRole('button', { name: 'Unlock staff access', exact: true }).click();
    await page.getByRole('alert').filter({ hasText: 'could not unlock' }).waitFor();
    await unlock(page);
    const keyStorage = await page.evaluate(async () => {
        const db = await new Promise((resolve, reject) => { const opening = indexedDB.open('llanpharm-inventory-journal-v1', 2); opening.onsuccess = () => resolve(opening.result); opening.onerror = reject; });
        try {
            const rows = await new Promise((resolve, reject) => { const request = db.transaction('staff', 'readonly').objectStore('staff').getAll(); request.onsuccess = () => resolve(request.result); request.onerror = reject; });
            return { count: rows.length, encrypted: rows.every(row => typeof row.encrypted === 'string' && row.encrypted.length > 100), plain: rows.some(row => row.privateKey || row.passphrase) };
        } finally { db.close(); }
    });
    assert.equal(keyStorage.count, 1); assert.equal(keyStorage.encrypted, true); assert.equal(keyStorage.plain, false);
    await context.setOffline(true);
    if (scenario === 'storage') {
        await page.evaluate(() => { window.restoreInventoryAdd = IDBObjectStore.prototype.add; IDBObjectStore.prototype.add = function(value) { if (this.name === 'outbox') throw new DOMException('Synthetic quota fault', 'QuotaExceededError'); return window.restoreInventoryAdd.call(this, value); }; });
    }
    await page.getByLabel('Assigned stock', { exact: true }).selectOption({ index: 1 });
    await page.getByLabel('Quantity in base units', { exact: true }).fill(scenario === 'catalog-policy' ? '3' : '5');
    await page.getByLabel('Use reference', { exact: true }).fill('SYNTHETIC-USE-1');
    const picks = page.getByRole('heading', { name: 'Pick earliest-expiring assigned stock' }).locator('xpath=following-sibling::ul[1]').getByRole('listitem');
    if (scenario === 'catalog-policy') {
        assert.equal(await page.getByRole('button', { name: 'Commit inventory use', exact: true }).isDisabled(), true);
        await page.getByLabel('Quantity in base units', { exact: true }).fill('45');
        assert.match(await picks.nth(0).innerText(), /LOT-A.*40 each/);
        assert.match(await picks.nth(1).innerText(), /LOT-UNDATED.*expiry not applicable.*5 each/);
    }
    if (scenario === 'recall-fefo') {
        assert.match(await picks.nth(0).innerText(), /LOT-EARLY.*3 each/);
        assert.match(await picks.nth(1).innerText(), /LOT-A.*2 each/);
    }
    await page.getByRole('button', { name: 'Commit inventory use', exact: true }).click();
    if (scenario === 'storage') {
        await page.getByRole('alert').filter({ hasText: 'was not confirmed' }).waitFor();
        assert.equal(await count(page, 'Locally committed'), 0);
        await page.evaluate(() => { IDBObjectStore.prototype.add = window.restoreInventoryAdd; delete window.restoreInventoryAdd; });
        await page.getByRole('button', { name: 'Commit inventory use', exact: true }).click();
    }
    await waitCount(page, 'Locally committed', 1);
    assert.equal(await count(page, 'Awaiting synchronization'), 1);
    assert.equal(await count(page, 'Accepted by server'), 0);
    await page.screenshot({ path: path.join(output, scenario + '-committed-offline.png'), fullPage: true });
    if (scenario === 'recall-fefo') {
        const response = await fetch(origin + '/test/recall-inventory-batch', { method: 'POST' });
        assert.equal(response.ok, true);
        await context.setOffline(false);
        await waitCount(page, 'Accepted by server', 1);
        await page.getByText(/LOT-A.*RecalledHeld/).waitFor();
        await context.close();
        context = await chromium.launchPersistentContext(profile, options);
        await context.setOffline(true);
        page = context.pages()[0] || await context.newPage();
        await page.goto(origin + '/inventory-use');
        await page.getByText(/LOT-A.*RecalledHeld/).waitFor();
        assert.equal(await page.getByLabel('Assigned stock', { exact: true }).locator('option').count(), 1);
        assert.equal(await page.getByRole('button', { name: 'Commit inventory use', exact: true }).isDisabled(), true);
        await page.screenshot({ path: path.join(output, 'recall-fefo-retained-offline.png'), fullPage: true });
        process.stdout.write(JSON.stringify({ passed: true, scenario }));
    } else if (scenario === 'expiry') {
        const result = await page.evaluate(async () => {
            const journal = await import('/js/offline/inventory-journal.js');
            const future = Date.now() + 13 * 60 * 60 * 1000;
            const status = await journal.readInventory(future);
            let denied = null;
            try { await journal.commitInventoryUse(crypto.randomUUID(), 'EXPIRED', [{ grantId: status.grants[0].id, quantity: 1 }], future); }
            catch (error) { denied = error.code; }
            return { pending: status.pending, actorId: status.actorId, state: status.grants[0].state, denied };
        });
        assert.equal(result.pending, 1); assert.equal(result.actorId, null); assert.equal(result.state, 'ExpiredHeld'); assert.equal(result.denied, 'reauthentication_required');
        process.stdout.write(JSON.stringify({ passed: true, scenario }));
    } else {
        if (scenario === 'recovery') {
            await page.goto(origin);
            await page.getByText('Registered locally', { exact: true }).waitFor();
            assert.equal(await count(page, 'Transactions awaiting upload'), 1);
            await page.goto(origin + '/inventory-use');
            await waitCount(page, 'Locally committed', 1);
        }
        if (scenario === 'storage') {
            const duplicate = await page.evaluate(async () => {
                const journal = await import('/js/offline/inventory-journal.js'); const state = await journal.readInventory(Date.now());
                try { await journal.commitInventoryUse(crypto.randomUUID(), 'SYNTHETIC-USE-1', [{ grantId: state.grants[0].id, quantity: 5 }], Date.now()); }
                catch (error) { return error.code; }
            });
            assert.equal(duplicate, 'duplicate_reference');
            const race = await page.evaluate(async () => {
                const journal = await import('/js/offline/inventory-journal.js'); const state = await journal.readInventory(Date.now());
                const results = await Promise.allSettled([1, 2].map(index => journal.commitInventoryUse(crypto.randomUUID(), 'RACE-' + index, [{ grantId: state.grants[0].id, quantity: 35 }], Date.now())));
                return results.map(row => row.status);
            });
            assert.equal(race.filter(value => value === 'fulfilled').length, 1);
            await page.getByRole('button', { name: 'Check saved inventory', exact: true }).click();
            await waitCount(page, 'Locally committed', 2);
        }
        await context.close();
        context = await chromium.launchPersistentContext(profile, options); await context.setOffline(true);
        page = context.pages()[0] || await context.newPage(); await page.goto(origin + '/inventory-use');
        await page.getByText('Locked', { exact: true }).waitFor();
        await waitCount(page, 'Locally committed', scenario === 'storage' ? 2 : 1);
        const lostUpload = scenario === 'recovery' ? page.waitForResponse(response => response.url().endsWith('/stock-journal/upload') && response.status() === 503) : null;
        await context.setOffline(false);
        if (lostUpload) {
            await lostUpload;
            await page.getByRole('alert').filter({ hasText: 'synchronization could not finish' }).waitFor();
        }
        await page.getByRole('button', { name: 'Synchronize inventory', exact: true }).click();
        await waitCount(page, 'Awaiting synchronization', 0);
        await waitCount(page, 'Accepted by server', scenario === 'storage' ? 2 : 1);
        await page.getByRole('button', { name: 'Freeze inventory shift', exact: true }).click();
        await page.getByText('Frozen — Settlement Pending', { exact: true }).waitFor();
        await page.getByRole('button', { name: 'Synchronize inventory', exact: true }).click();
        if (scenario === 'recovery') {
            await page.getByRole('alert').filter({ hasText: 'synchronization could not finish' }).waitFor();
            await context.close(); context = await chromium.launchPersistentContext(profile, options); await context.setOffline(true);
            page = context.pages()[0] || await context.newPage(); await page.goto(origin + '/inventory-use');
            await page.getByText('Frozen — Settlement Pending', { exact: true }).waitFor();
            await page.screenshot({ path: path.join(output, 'settlement-lost-reply-offline.png'), fullPage: true });
            await context.setOffline(false);
        }
        await page.getByText('Settled — Reservation Released', { exact: true }).waitFor();
        await context.close(); context = await chromium.launchPersistentContext(profile, options); await context.setOffline(true);
        page = context.pages()[0] || await context.newPage(); await page.goto(origin + '/inventory-use');
        await page.getByText('Settled — Reservation Released', { exact: true }).waitFor();
        await page.screenshot({ path: path.join(output, scenario + '-settled-offline.png'), fullPage: true });
        await page.setViewportSize({ width: 390, height: 844 });
        assert.equal(await page.evaluate(() => document.documentElement.scrollWidth <= innerWidth), true);
        await page.screenshot({ path: path.join(output, scenario + '-settled-narrow.png'), fullPage: true });
        process.stdout.write(JSON.stringify({ passed: true, scenario }));
    }
} catch (error) {
    const page = context.pages()[0];
    await page?.screenshot({ path: path.join(output, scenario + '-failure.png'), fullPage: true }).catch(() => {});
    const diagnostic = await page?.evaluate(() => ({ alerts: [...document.querySelectorAll('[role=alert]')].map(row => row.textContent),
        selects: [...document.querySelectorAll('select')].map(row => ({ label: row.getAttribute('aria-label'), options: row.options.length })),
        state: [...document.querySelectorAll('dl > div')].map(row => row.textContent) })).catch(() => null);
    throw new Error(error.message + '\nSafe UI diagnostic: ' + JSON.stringify(diagnostic) + '\nBrowser errors: ' + JSON.stringify(browserErrors.slice(-5)));
} finally { await context.close(); }
