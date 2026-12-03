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
    fixture = JSON.parse(await readFile(path.join(root, 'tmp/verification/authority/browser-fixture.json'), 'utf8'));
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
            const store = await module.openTillStore('llanpharm-till-proof-authority'); store.close();
            const decode = text => Uint8Array.from(atob(text), character => character.charCodeAt(0));
            const privateKey = await crypto.subtle.importKey('pkcs8', decode(fixture.devicePrivateKey),
                { name: 'ECDSA', namedCurve: 'P-256' }, false, ['sign']);
            const database = await new Promise(resolve => { const open = indexedDB.open('llanpharm-till-proof-authority'); open.onsuccess = () => resolve(open.result); });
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
                if (url.endsWith('/challenge')) return { ok: true, text: async () => JSON.stringify({ isSuccess: true, data: { challenge: 'synthetic-challenge' } }) };
                const key = await crypto.subtle.importKey('spki', decode(fixture.publicKey), { name: 'ECDSA', namedCurve: 'P-256' }, false, ['verify']);
                const message = `llanpharm-stock-read-v1\n${fixture.scope.tenantId}\n${request.deviceId}\n${request.installationId}\n${request.page}\n${request.challenge}`;
                if (!await crypto.subtle.verify({ name: 'ECDSA', hash: 'SHA-256' }, key, decode(request.signature), new TextEncoder().encode(message))) throw new Error('Device proof is invalid');
                if (window.responseMode === 'denied') return { ok: false, status: 422 };
                if (window.responseMode === 'unavailable') return { ok: false, status: 503 };
                const response = structuredClone(fixture.response);
                if (window.responseMode === 'tampered') response.delivery.payload = btoa('{"quantity":400000}');
                if (window.responseMode === 'changed-key') response.verificationKeys[response.delivery.keyId] = btoa('changed');
                return { ok: true, text: async () => JSON.stringify({ isSuccess: true, data: response }) };
            };
            window.authority = await import('/js/offline/stock-authority-client.js');
        }, fixture);
        await work(page);
    } finally { await context.close(); }
}
test('verifies .NET P1363 signatures, persists the budget and keeps it outside consumable journal grants', async () => {
    await setup(async page => {
        const result = await page.evaluate(async () => {
            const status = await authority.refreshStockAllocations(0, fixture.serverMs, 'llanpharm-till-proof-authority');
            const store = await (await import('/js/offline/till-store.js')).openTillStore('llanpharm-till-proof-authority');
            const primitiveGrant = await store.readGrant(status.items[0].id); store.close();
            return { status, primitiveGrant: primitiveGrant ?? null };
        });
        assert.equal(result.status.items[0].quantity, 40);
        assert.equal(result.status.items[0].state, 'Issued');
        assert.equal(result.primitiveGrant, null);
        await page.reload();
        const saved = await page.evaluate(async now => (await import('/js/offline/stock-authority-client.js')).readStockAllocations(now, 'llanpharm-till-proof-authority'), fixture.serverMs + 1000);
        assert.equal(saved.items[0].quantity, 40);
    });
});
test('rejects tampered delivery and retains the original cached evidence', async () => {
    await setup(async page => {
        const result = await page.evaluate(async () => {
            await authority.refreshStockAllocations(0, fixture.serverMs, 'llanpharm-till-proof-authority');
            responseMode = 'tampered';
            let code;
            try { await authority.refreshStockAllocations(0, fixture.serverMs + 1000, 'llanpharm-till-proof-authority'); } catch (error) { code = error.code; }
            return { code, status: await authority.readStockAllocations(fixture.serverMs + 1000, 'llanpharm-till-proof-authority') };
        });
        assert.equal(result.code, 'invalid_signature'); assert.equal(result.status.items[0].quantity, 40);
    });
});
test('rejects key identifier replacement and backwards clock movement', async () => {
    await setup(async page => {
        const result = await page.evaluate(async () => {
            await authority.refreshStockAllocations(0, fixture.serverMs, 'llanpharm-till-proof-authority');
            responseMode = 'changed-key'; let keyError, clockError;
            try { await authority.refreshStockAllocations(0, fixture.serverMs + 1000, 'llanpharm-till-proof-authority'); } catch (error) { keyError = error.code; }
            await authority.readStockAllocations(fixture.serverMs + 60000, 'llanpharm-till-proof-authority');
            try { await authority.readStockAllocations(fixture.serverMs + 30000, 'llanpharm-till-proof-authority'); } catch (error) { clockError = error.code; }
            return { keyError, clockError };
        });
        assert.equal(result.keyError, 'changed_key'); assert.equal(result.clockError, 'clock_rollback');
    });
});
test('expiry stops active status and transient server failures preserve cached budgets', async () => {
    await setup(async page => {
        const result = await page.evaluate(async () => {
            await authority.refreshStockAllocations(0, fixture.serverMs, 'llanpharm-till-proof-authority');
            responseMode = 'unavailable'; let code;
            try { await authority.refreshStockAllocations(0, fixture.serverMs + 1000, 'llanpharm-till-proof-authority'); } catch (error) { code = error.code; }
            return { code, status: await authority.readStockAllocations(fixture.serverMs + 12 * 60 * 60 * 1000, 'llanpharm-till-proof-authority') };
        });
        assert.equal(result.code, 'server_unavailable'); assert.equal(result.status.blocked, false);
        assert.equal(result.status.items[0].state, 'ExpiredHeld'); assert.equal(result.status.items[0].quantity, 40);
    });
});
test('known server denial blocks the cached view without deleting evidence', async () => {
    await setup(async page => {
        const result = await page.evaluate(async () => {
            await authority.refreshStockAllocations(0, fixture.serverMs, 'llanpharm-till-proof-authority');
            responseMode = 'denied';
            try { await authority.refreshStockAllocations(0, fixture.serverMs + 1000, 'llanpharm-till-proof-authority'); } catch { }
            return await authority.readStockAllocations(fixture.serverMs + 1000, 'llanpharm-till-proof-authority');
        });
        assert.equal(result.blocked, true); assert.equal(result.items[0].state, 'Blocked'); assert.equal(result.items[0].quantity, 40);
    });
});
