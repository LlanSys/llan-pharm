import { before, after, test } from 'node:test';
import assert from 'node:assert/strict';
import { randomUUID } from 'node:crypto';
import { createServer } from 'node:http';
import { readFile, mkdir, mkdtemp } from 'node:fs/promises';
import { createRequire } from 'node:module';
import path from 'node:path';
import { fileURLToPath } from 'node:url';

const require = createRequire(import.meta.url);
const { chromium } = process.env.LLANPHARM_NODE_MODULES
    ? require(path.join(process.env.LLANPHARM_NODE_MODULES, 'playwright'))
    : require('playwright');
const repository = path.resolve(path.dirname(fileURLToPath(import.meta.url)), '../..');
const root = path.resolve(process.env.LLANPHARM_TILL_ROOT || path.join(repository, 'artifacts/till/wwwroot'));
const output = path.join(repository, 'tmp/verification/till');
const contentTypes = {
    '.html': 'text/html', '.js': 'text/javascript', '.json': 'application/json',
    '.wasm': 'application/wasm', '.css': 'text/css', '.png': 'image/png',
    '.svg': 'image/svg+xml', '.webmanifest': 'application/manifest+json', '.dat': 'application/octet-stream'
};
let server;
let browser;
let origin;

before(async () => {
    await readFile(path.join(root, 'index.html'));
    await mkdir(output, { recursive: true });
    server = createServer(async (request, response) => {
        try {
            const url = new URL(request.url, 'http://localhost');
            if (url.pathname === '/storage-test-host') {
                response.writeHead(200, { 'Content-Type': 'text/html' });
                response.end('<!doctype html><html lang="en"><title>Local storage test host</title></html>');
                return;
            }
            if (url.pathname.startsWith('/api/')) {
                response.writeHead(404, { 'Content-Type': 'application/json' });
                response.end('{"error":"No API is exposed by this static test host"}');
                return;
            }
            const filename = path.resolve(root, '.' + decodeURIComponent(url.pathname === '/' ? '/index.html' : url.pathname));
            if (!filename.startsWith(root + path.sep)) {
                response.writeHead(403);
                response.end();
                return;
            }
            const bytes = await readFile(filename);
            response.writeHead(200, {
                'Content-Type': contentTypes[path.extname(filename)] || 'application/octet-stream',
                'Cache-Control': 'no-cache'
            });
            response.end(bytes);
        } catch {
            response.writeHead(404);
            response.end();
        }
    });
    await new Promise(resolve => server.listen(0, '127.0.0.1', resolve));
    origin = 'http://127.0.0.1:' + server.address().port;
    browser = await chromium.launch({
        headless: true,
        ...(process.env.LLANPHARM_BROWSER_CHANNEL ? { channel: process.env.LLANPHARM_BROWSER_CHANNEL } : {})
    });
}, { timeout: 120000 });

after(async () => {
    await browser?.close();
    await new Promise(resolve => server ? server.close(resolve) : resolve());
});

function fixture(quantity = 10) {
    const scope = { tenantId: randomUUID(), branchId: randomUUID(), deviceId: randomUUID(), installationId: randomUUID() };
    const grant = { id: randomUUID(), scope, productId: randomUUID(), batchId: randomUUID(), quantity };
    const sale = {
        operationId: randomUUID(), scope, actorId: randomUUID(), occurredAt: '2026-11-29T09:00:00.000Z',
        currency: 'KES', cashTenderedMinor: 10000, lines: [{ grantId: grant.id, quantity: 2, unitPriceMinor: 1250 }]
    };
    return { name: 'llanpharm-till-proof-' + randomUUID(), scope, grant, sale };
}

async function withStore(data, work) {
    const context = await browser.newContext();
    const page = await context.newPage();
    await page.goto(origin + '/storage-test-host');
    await page.evaluate(async data => {
        window.module = await import('/js/offline/till-store.js');
        window.store = await window.module.openTillStore(data.name);
    }, data);
    try {
        return await work(page, context);
    } finally {
        await context.close();
    }
}

async function prepare(page, data) {
    await page.evaluate(async data => {
        await window.store.bindInstallation(data.scope);
        await window.store.storeGrant(data.grant);
    }, data);
}

test('An unbound till cannot record a sale', async () => {
    const data = fixture();
    await withStore(data, async page => {
        const code = await page.evaluate(async sale => {
            try { await window.store.commitCashSale(sale); } catch (error) { return error.code; }
        }, data.sale);
        assert.equal(code, 'not_enrolled');
        assert.equal((await page.evaluate(() => window.store.readPendingOperations())).length, 0);
    });
});

test('A local cash sale commits allocation, sequence, money and outbox together', async () => {
    const data = fixture();
    await withStore(data, async page => {
        await prepare(page, data);
        const sale = await page.evaluate(value => window.store.commitCashSale(value), data.sale);
        const grant = await page.evaluate(id => window.store.readGrant(id), data.grant.id);
        const pending = await page.evaluate(() => window.store.readPendingOperations());
        assert.equal(sale.totalMinor, 2500);
        assert.equal(sale.changeMinor, 7500);
        assert.equal(sale.sequence, 1);
        assert.equal(grant.remaining, 8);
        assert.equal(pending.length, 1);
        assert.equal(pending[0].payload.id, sale.id);
        assert.equal(pending[0].status, 'pending_upload');
    });
});

test('Completed work survives closing the page and reopening the same browser profile', async () => {
    const data = fixture();
    await withStore(data, async (page, context) => {
        await prepare(page, data);
        await page.evaluate(value => window.store.commitCashSale(value), data.sale);
        await page.close();
        const reopened = await context.newPage();
        await reopened.goto(origin + '/storage-test-host');
        const result = await reopened.evaluate(async data => {
            const module = await import('/js/offline/till-store.js');
            const store = await module.openTillStore(data.name);
            try { return { sale: await store.readSale(data.sale.operationId), pending: await store.readPendingOperations() }; }
            finally { store.close(); }
        }, data);
        assert.equal(result.sale.totalMinor, 2500);
        assert.equal(result.pending.length, 1);
    });
});

test('Ten identical retries have one local business effect', async () => {
    const data = fixture();
    await withStore(data, async page => {
        await prepare(page, data);
        const results = await page.evaluate(async sale => {
            const result = [];
            for (let i = 0; i < 10; i++) { result.push(await window.store.commitCashSale(sale)); }
            return result;
        }, data.sale);
        assert.ok(results.every(sale => sale.sequence === 1));
        assert.equal((await page.evaluate(id => window.store.readGrant(id), data.grant.id)).remaining, 8);
        assert.equal((await page.evaluate(() => window.store.readPendingOperations())).length, 1);
    });
});

test('Reusing an operation ID with different content cannot replace the original', async () => {
    const data = fixture();
    await withStore(data, async page => {
        await prepare(page, data);
        await page.evaluate(value => window.store.commitCashSale(value), data.sale);
        const code = await page.evaluate(async value => {
            try { await window.store.commitCashSale(value); } catch (error) { return error.code; }
        }, { ...data.sale, cashTenderedMinor: 20000 });
        assert.equal(code, 'operation_conflict');
        assert.equal((await page.evaluate(id => window.store.readSale(id), data.sale.operationId)).changeMinor, 7500);
    });
});

test('Two tabs competing for the last allocation cannot oversell it', async () => {
    const data = fixture(3);
    await withStore(data, async (page, context) => {
        await prepare(page, data);
        const other = await context.newPage();
        await other.goto(origin + '/storage-test-host');
        await other.evaluate(async name => {
            window.module = await import('/js/offline/till-store.js');
            window.store = await window.module.openTillStore(name);
        }, data.name);
        const commit = (target, sale) => target.evaluate(async value => {
            try { return { status: 'saved', sale: await window.store.commitCashSale(value) }; }
            catch (error) { return { status: error.code }; }
        }, sale);
        const result = await Promise.all([commit(page, data.sale), commit(other, { ...data.sale, operationId: randomUUID() })]);
        assert.deepEqual(result.map(item => item.status).sort(), ['insufficient_stock', 'saved']);
        assert.equal((await page.evaluate(id => window.store.readGrant(id), data.grant.id)).remaining, 1);
        assert.equal((await page.evaluate(() => window.store.readPendingOperations())).length, 1);
    });
});

test('A repeated grant import cannot replenish consumed stock', async () => {
    const data = fixture();
    await withStore(data, async page => {
        await prepare(page, data);
        await page.evaluate(value => window.store.commitCashSale(value), data.sale);
        assert.equal((await page.evaluate(value => window.store.storeGrant(value), data.grant)).remaining, 8);
        const code = await page.evaluate(async value => {
            try { await window.store.storeGrant(value); } catch (error) { return error.code; }
        }, { ...data.grant, quantity: 50 });
        assert.equal(code, 'grant_conflict');
    });
});

test('A different installation or branch cannot use the existing local dataset', async () => {
    const data = fixture();
    await withStore(data, async page => {
        await prepare(page, data);
        const scope = { ...data.scope, branchId: randomUUID() };
        const codes = await page.evaluate(async value => {
            const result = [];
            try { await window.store.bindInstallation(value.scope); } catch (error) { result.push(error.code); }
            try { await window.store.commitCashSale(value.sale); } catch (error) { result.push(error.code); }
            return result;
        }, { scope, sale: { ...data.sale, scope } });
        assert.deepEqual(codes, ['scope_mismatch', 'scope_mismatch']);
    });
});

test('Invalid quantities, monetary overflow and unsupported currency do not create work', async () => {
    const data = fixture();
    await withStore(data, async page => {
        await prepare(page, data);
        const inputs = [
            { ...data.sale, lines: [{ ...data.sale.lines[0], quantity: -1 }] },
            { ...data.sale, lines: [{ ...data.sale.lines[0], quantity: 1.5 }] },
            { ...data.sale, lines: [{ ...data.sale.lines[0], unitPriceMinor: Number.MAX_SAFE_INTEGER }] },
            { ...data.sale, currency: 'USD' },
            { ...data.sale, occurredAt: '2026-02-30T09:00:00Z' },
            { ...data.sale, cashTenderedMinor: 1 },
            { ...data.sale, lines: [null] }
        ];
        const codes = await page.evaluate(async inputs => {
            const result = [];
            for (const input of inputs) {
                try { await window.store.commitCashSale(input); } catch (error) { result.push(error.code); }
            }
            return result;
        }, inputs);
        assert.deepEqual(codes, ['invalid_request', 'invalid_request', 'invalid_request',
            'invalid_request', 'invalid_request', 'insufficient_payment', 'invalid_request']);
        assert.equal((await page.evaluate(() => window.store.readPendingOperations())).length, 0);
    });
});

test('Repeated lines for a grant are aggregated before stock is consumed', async () => {
    const data = fixture(3);
    await withStore(data, async page => {
        await prepare(page, data);
        const code = await page.evaluate(async value => {
            try { await window.store.commitCashSale(value); } catch (error) { return error.code; }
        }, { ...data.sale, lines: [data.sale.lines[0], data.sale.lines[0]] });
        assert.equal(code, 'insufficient_stock');
        assert.equal((await page.evaluate(id => window.store.readGrant(id), data.grant.id)).remaining, 3);
    });
});

test('A write failure rolls back stock and the sale instead of acknowledging partial work', async () => {
    const data = fixture();
    await withStore(data, async page => {
        await prepare(page, data);
        await page.evaluate(async data => {
            const db = await new Promise((resolve, reject) => {
                const request = indexedDB.open(data.name);
                request.onsuccess = () => resolve(request.result);
                request.onerror = () => reject(request.error);
            });
            try {
                await new Promise((resolve, reject) => {
                    const transaction = db.transaction(['outbox'], 'readwrite');
                    transaction.objectStore('outbox').add({ id: data.sale.operationId, marker: 'failure-fixture' });
                    transaction.oncomplete = resolve;
                    transaction.onabort = () => reject(transaction.error);
                });
            } finally { db.close(); }
        }, data);
        const code = await page.evaluate(async value => {
            try { await window.store.commitCashSale(value); } catch (error) { return error.code; }
        }, data.sale);
        assert.equal(code, 'storage_failure');
        assert.equal((await page.evaluate(id => window.store.readGrant(id), data.grant.id)).remaining, 10);
        assert.equal(await page.evaluate(id => window.store.readSale(id), data.sale.operationId), undefined);
        const next = await page.evaluate(value => window.store.commitCashSale(value), { ...data.sale, operationId: randomUUID() });
        assert.equal(next.sequence, 1);
    });
});

test('The published PWA opens offline and never substitutes its shell for an API request', { timeout: 120000 }, async () => {
    const context = await browser.newContext({ viewport: { width: 1280, height: 900 } });
    try {
        const page = await context.newPage();
        const errors = [];
        page.on('pageerror', error => errors.push(error.message));
        page.on('console', message => { if (message.type() === 'error') { console.error('PWA console:', message.text()); } });
        page.on('response', response => { if (response.status() >= 400) { console.error('PWA resource:', response.status(), response.url()); } });
        await page.goto(origin);
        await page.getByRole('heading', { name: 'Set up this till' }).waitFor({ timeout: 45000 });
        await page.getByText('Available', { exact: true }).waitFor();
        await page.evaluate(() => navigator.serviceWorker.ready);
        await page.reload();
        await page.waitForFunction(() => Boolean(navigator.serviceWorker.controller));
        await page.getByRole('heading', { name: 'Set up this till' }).waitFor();
        await page.screenshot({ path: path.join(output, 'device-readiness.png'), fullPage: true });
        await context.setOffline(true);
        await page.reload();
        await page.getByRole('heading', { name: 'Set up this till' }).waitFor({ timeout: 60000 });
        await page.getByText('Available', { exact: true }).waitFor();
        const api = await page.evaluate(async () => {
            try { const response = await fetch('/api/v1/private-data'); return { status: response.status, type: response.headers.get('content-type') }; }
            catch { return { networkFailed: true }; }
        });
        assert.equal(api.networkFailed, true);
        assert.deepEqual(errors, []);
        await page.screenshot({ path: path.join(output, 'device-readiness-offline.png'), fullPage: true });
    } finally { await context.close(); }
});

test('A strict local commit survives an actual browser process restart', { timeout: 90000 }, async () => {
    const data = fixture();
    const profile = await mkdtemp(path.join(output, 'restart-profile-'));
    const options = {
        headless: true,
        ...(process.env.LLANPHARM_BROWSER_CHANNEL ? { channel: process.env.LLANPHARM_BROWSER_CHANNEL } : {})
    };
    let context;
    try {
        context = await chromium.launchPersistentContext(profile, options);
        let page = await context.newPage();
        await page.goto(origin + '/storage-test-host');
        await page.evaluate(async data => {
            const module = await import('/js/offline/till-store.js');
            const store = await module.openTillStore(data.name);
            await store.bindInstallation(data.scope);
            await store.storeGrant(data.grant);
            await store.commitCashSale(data.sale);
            store.close();
        }, data);
        await context.close();
        context = await chromium.launchPersistentContext(profile, options);
        page = await context.newPage();
        await page.goto(origin + '/storage-test-host');
        const result = await page.evaluate(async data => {
            const module = await import('/js/offline/till-store.js');
            const store = await module.openTillStore(data.name);
            try { return { sale: await store.readSale(data.sale.operationId), pending: await store.readPendingOperations() }; }
            finally { store.close(); }
        }, data);
        assert.equal(result.sale.sequence, 1);
        assert.equal(result.pending.length, 1);
    } finally { await context?.close(); }
});

test('A quota fault during the outbox write rolls back safely and permits recovery', async () => {
    const data = fixture();
    await withStore(data, async page => {
        await prepare(page, data);
        const code = await page.evaluate(async sale => {
            const original = IDBObjectStore.prototype.add;
            IDBObjectStore.prototype.add = function (value, ...arguments_) {
                if (this.name === 'outbox' && value.id === sale.operationId) {
                    throw new DOMException('Injected quota fault', 'QuotaExceededError');
                }
                return original.call(this, value, ...arguments_);
            };
            try { await window.store.commitCashSale(sale); }
            catch (error) { return error.code; }
            finally { IDBObjectStore.prototype.add = original; }
        }, data.sale);
        assert.equal(code, 'storage_full');
        assert.equal((await page.evaluate(id => window.store.readGrant(id), data.grant.id)).remaining, 10);
        assert.equal(await page.evaluate(id => window.store.readSale(id), data.sale.operationId), undefined);
        assert.equal((await page.evaluate(() => window.store.readPendingOperations())).length, 0);
        const sale = await page.evaluate(value => window.store.commitCashSale(value), data.sale);
        assert.equal(sale.sequence, 1);
    });
});
