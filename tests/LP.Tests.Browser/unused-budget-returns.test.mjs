import { before, after, test } from 'node:test';
import assert from 'node:assert/strict';
import { createServer } from 'node:http';
import { readFile } from 'node:fs/promises';
import { createRequire } from 'node:module';
import { fileURLToPath } from 'node:url';
import path from 'node:path';
const require = createRequire(import.meta.url);
const { chromium } = process.env.LLANPHARM_NODE_MODULES
    ? require(path.join(process.env.LLANPHARM_NODE_MODULES, 'playwright')) : require('playwright');
const root = path.resolve(path.dirname(fileURLToPath(import.meta.url)), '../..');
let browser, server, origin, fixture;
before(async () => {
    fixture = JSON.parse(await readFile(path.join(root, 'tmp/verification/budget-returns/browser-fixture.json'), 'utf8'));
    server = createServer(async (request, response) => {
        if (request.url === '/') {
            response.writeHead(200, { 'Content-Type': 'text/html' }); response.end('<!doctype html><title>Stock authority verification</title>'); return;
        }
        const name = request.url?.split('/').pop();
        if (!['till-store.js', 'stock-authority-client.js', 'inventory-fefo.js'].includes(name)) { response.writeHead(404); response.end(); return; }
        const text = await readFile(path.join(root, 'src/Frontend/Web/LP.UI.Till/wwwroot/js/offline', name));
        response.writeHead(200, { 'Content-Type': 'text/javascript' }); response.end(text);
    });
    await new Promise(resolve => server.listen(0, '127.0.0.1', resolve));
    origin = `http://127.0.0.1:${server.address().port}`;
    browser = await chromium.launch({ headless: true, ...(process.env.LLANPHARM_BROWSER_CHANNEL ? { channel: process.env.LLANPHARM_BROWSER_CHANNEL } : {}) });
});
after(async () => { if (browser) await browser.close(); if (server) await new Promise(resolve => server.close(resolve)); });
async function setup(work) {
    const context = await browser.newContext();
    const page = await context.newPage();
    await page.goto(origin);
    try {
        await page.evaluate(async fixture => {
            const module = await import('/js/offline/till-store.js');
            const store = await module.openTillStore('llanpharm-till-proof-budget-returns'); store.close();
            const decode = text => Uint8Array.from(atob(text), character => character.charCodeAt(0));
            const privateKey = await crypto.subtle.importKey('pkcs8', decode(fixture.devicePrivateKey),
                { name: 'ECDSA', namedCurve: 'P-256' }, false, ['sign']);
            const database = await new Promise(resolve => { const open = indexedDB.open('llanpharm-till-proof-budget-returns'); open.onsuccess = () => resolve(open.result); });
            await new Promise((resolve, reject) => {
                const transaction = database.transaction('metadata', 'readwrite');
                const meta = transaction.objectStore('metadata');
                meta.put({ key: 'pairing-identity', installationId: fixture.scope.installationId, publicKey: fixture.publicKey, privateKey });
                meta.put({ key: 'installation', scope: fixture.scope, lastSequence: 0 });
                meta.put({ key: 'registration', receipt: { ...fixture.scope, branchName: 'Synthetic branch', deviceName: 'Synthetic till' } });
                transaction.oncomplete = resolve; transaction.onabort = () => reject(transaction.error);
            });
            database.close();
            window.fixture = fixture;
            window.responseMode = 'ok';
            window.fetch = async (url, options) => {
                const request = JSON.parse(options.body);
                if (url.endsWith('/challenge') && window.failChallengeAt && ++window.challengeCalls === window.failChallengeAt) throw new TypeError('Synthetic network failure');
                if (url.endsWith('/challenge')) return { ok: true, text: async () => JSON.stringify({ isSuccess: true, data: { challenge: 'synthetic-challenge' } }) };
                const key = await crypto.subtle.importKey('spki', decode(fixture.publicKey), { name: 'ECDSA', namedCurve: 'P-256' }, false, ['verify']);
                const message = `llanpharm-stock-read-v1\n${fixture.scope.tenantId}\n${request.deviceId}\n${request.installationId}\n${request.page}\n${request.challenge}`;
                if (!await crypto.subtle.verify({ name: 'ECDSA', hash: 'SHA-256' }, key, decode(request.signature), new TextEncoder().encode(message))) throw new Error('Device proof is invalid');
                if (window.responseMode === 'denied') return { ok: false, status: 422 };
                if (window.responseMode === 'unavailable') return { ok: false, status: 503 };
                const response = structuredClone(window.responseMode === 'returned' ? fixture.returnResponse : fixture.response);
                if (window.responseMode === 'tampered') response.delivery.payload = btoa('{"quantity":400000}');
                if (window.responseMode === 'changed-key') response.verificationKeys[response.delivery.keyId] = btoa('changed');
                return { ok: true, text: async () => JSON.stringify({ isSuccess: true, data: response }) };
            };
            window.authority = await import('/js/offline/stock-authority-client.js');
        }, fixture);
        await work(page);
    } finally { await context.close(); }
}

const database = 'llanpharm-till-proof-budget-returns';
async function initial(page) {
    await page.evaluate(async database => { await authority.refreshStockAllocations(0, fixture.serverMs, database); }, database);
}
test('freeze persists before handoff, signs the complete manifest and fences legacy writers', async () => {
    await setup(async page => {
        await initial(page);
        const result = await page.evaluate(async database => {
            const status = await authority.prepareUnusedBudgetReturn(fixture.returnId, fixture.serverMs + 1000, database);
            const proof = JSON.parse(atob(status.returnHandoff));
            const bytes = value => Uint8Array.from(atob(value), character => character.charCodeAt(0));
            const key = await crypto.subtle.importKey('spki', bytes(fixture.publicKey), { name: 'ECDSA', namedCurve: 'P-256' }, false, ['verify']);
            const frame = ['llanpharm-unused-budget-return-v1', fixture.scope.tenantId, proof.deviceId, proof.installationId,
                proof.windowId, proof.returnId, proof.manifestHash, String(proof.allocationCount), proof.challenge].join('\n');
            const valid = await crypto.subtle.verify({ name: 'ECDSA', hash: 'SHA-256' }, key, bytes(proof.signature), new TextEncoder().encode(frame));
            const store = await (await import('/js/offline/till-store.js')).openTillStore(database);
            try {
                let code;
                try { await store.storeGrant({ id: crypto.randomUUID(), scope: fixture.scope,
                    productId: crypto.randomUUID(), batchId: crypto.randomUUID(), quantity: 1 }); }
                catch (error) { code = error.code; }
                return { status, proof, valid, code, frozen: (await store.readAuthorityContext()).returns[fixture.windowId] };
            } finally { store.close(); }
        }, database);
        assert.equal(result.proof.manifestHash, fixture.manifestHash);
        assert.equal(result.proof.allocationCount, 1);
        assert.equal(result.valid, true); assert.equal(result.code, 'return_frozen');
        assert.equal(result.status.items[0].state, 'Frozen');
        assert.equal(result.frozen.returnId, fixture.returnId);
        await page.reload();
        const restored = await page.evaluate(async ({ now, database }) => (await import('/js/offline/stock-authority-client.js')).readStockAllocations(now, database),
            { now: fixture.serverMs + 2000, database });
        assert.equal(restored.items[0].state, 'Frozen'); assert.equal(restored.returnHandoff, result.status.returnHandoff);
    });
});
test('failed proof delivery leaves the durable source frozen and no handoff', async () => {
    await setup(async page => {
        await initial(page);
        const result = await page.evaluate(async database => {
            challengeCalls = 0; failChallengeAt = 1;
            let error;
            try { await authority.prepareUnusedBudgetReturn(fixture.returnId, fixture.serverMs + 1000, database); }
            catch (failure) { error = failure.name; }
            return { error, status: await authority.readStockAllocations(fixture.serverMs + 2000, database) };
        }, database);
        assert.equal(result.error, 'TypeError'); assert.equal(result.status.items[0].state, 'Frozen');
        assert.equal(result.status.returnHandoff, null);
    });
});
test('local grants prevent zero-use surrender and do not create a freeze', async () => {
    await setup(async page => {
        await initial(page);
        const result = await page.evaluate(async database => {
            const store = await (await import('/js/offline/till-store.js')).openTillStore(database);
            try { await store.storeGrant({ id: crypto.randomUUID(), scope: fixture.scope,
                productId: crypto.randomUUID(), batchId: crypto.randomUUID(), quantity: 1 }); } finally { store.close(); }
            let code;
            try { await authority.prepareUnusedBudgetReturn(fixture.returnId, fixture.serverMs + 1000, database); }
            catch (error) { code = error.code; }
            const read = await (await import('/js/offline/till-store.js')).openTillStore(database);
            try { return { code, returns: (await read.readAuthorityContext()).returns }; } finally { read.close(); }
        }, database);
        assert.equal(result.code, 'local_activity'); assert.deepEqual(result.returns, {});
    });
});
test('signed receipt recovers a lost manager acknowledgement and dominates stale issued pages', async () => {
    await setup(async page => {
        await initial(page);
        const result = await page.evaluate(async database => {
            await authority.prepareUnusedBudgetReturn(fixture.returnId, fixture.serverMs + 1000, database);
            responseMode = 'returned';
            const received = await authority.refreshStockAllocations(0, fixture.serverMs + 11000, database);
            const store = await (await import('/js/offline/till-store.js')).openTillStore(database);
            try {
                const context = await store.readAuthorityContext();
                await store.saveAuthorityCache(fixture.scope, context.cache.revision, { ...context.cache,
                    pages: { 0: { delivery: fixture.response.delivery } } });
            } finally { store.close(); }
            return { received, stale: await authority.readStockAllocations(fixture.serverMs + 12000, database) };
        }, database);
        assert.equal(result.received.items[0].state, 'Returned'); assert.equal(result.received.returnPending, false);
        assert.equal(result.received.returnHandoff, null); assert.equal(result.stale.items[0].state, 'Returned');
    });
});
test('retrying preparation renews proof without changing the immutable return identity', async () => {
    await setup(async page => {
        await initial(page);
        const result = await page.evaluate(async database => {
            const first = await authority.prepareUnusedBudgetReturn(fixture.returnId, fixture.serverMs + 1000, database);
            const second = await authority.prepareUnusedBudgetReturn(crypto.randomUUID(), fixture.serverMs + 2000, database);
            return [JSON.parse(atob(first.returnHandoff)).returnId, JSON.parse(atob(second.returnHandoff)).returnId];
        }, database);
        assert.deepEqual(result, [fixture.returnId, fixture.returnId]);
    });
});
test('quota failure while freezing rolls back and issues no handoff', async () => {
    await setup(async page => {
        await initial(page);
        const result = await page.evaluate(async database => {
            const original = IDBObjectStore.prototype.put;
            IDBObjectStore.prototype.put = function(value, ...rest) {
                if (this.name === 'metadata' && value.key === 'stock-budget-returns') throw new DOMException('Synthetic quota fault', 'QuotaExceededError');
                return original.call(this, value, ...rest);
            };
            let code;
            try { await authority.prepareUnusedBudgetReturn(fixture.returnId, fixture.serverMs + 1000, database); }
            catch (error) { code = error.code; }
            finally { IDBObjectStore.prototype.put = original; }
            const store = await (await import('/js/offline/till-store.js')).openTillStore(database);
            try { return { code, returns: (await store.readAuthorityContext()).returns }; } finally { store.close(); }
        }, database);
        assert.equal(result.code, 'storage_full'); assert.deepEqual(result.returns, {});
    });
});
