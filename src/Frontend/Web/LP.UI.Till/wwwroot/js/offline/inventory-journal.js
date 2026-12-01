import { selectFefo, usableGrant, validInventoryTerms } from './inventory-fefo.js';
import { openTillStore, TillStorageError } from './till-store.js';
import { refreshStockAllocations, verifiedInventoryContext } from './stock-authority-client.js';
const zero = '0'.repeat(64);
const encoder = new TextEncoder();
const scopeKeys = ['tenantId', 'branchId', 'deviceId', 'installationId'];
const storeNames = ['metadata', 'grants', 'entries', 'outbox', 'staff'];
let unlocked = null;
let challengeCache = null;
let onlineHandler = null;
function fail(code, message) { throw new TillStorageError(code, message); }
function sameScope(a, b) { return scopeKeys.every(key => a?.[key] === b?.[key]); }
function id(value) { if (typeof value !== 'string' || !/^[0-9a-f]{8}-[0-9a-f]{4}-[0-9a-f]{4}-[0-9a-f]{4}-[0-9a-f]{12}$/.test(value) || /^0{8}-0{4}-0{4}-0{4}-0{12}$/.test(value)) fail('invalid_request', 'A valid inventory identifier is required.'); return value; }
function bytes(value) { try { if (typeof value !== 'string' || value.length > 1000000) throw new Error(); return Uint8Array.from(atob(value), c => c.charCodeAt(0)); } catch { fail('invalid_signature', 'Signed inventory evidence is invalid.'); } }
function base64(value) { return btoa(Array.from(new Uint8Array(value), value => String.fromCharCode(value)).join('')); }
async function hash(value) { return Array.from(new Uint8Array(await crypto.subtle.digest('SHA-256', value)), x => x.toString(16).padStart(2, '0')).join('').toUpperCase(); }
async function textHash(value) { return await hash(encoder.encode(value)); }
async function verify(envelope, pins) {
    if (!envelope || !pins[envelope.keyId]) fail('unknown_key', 'Reconnect to obtain an inventory verification key.');
    try {
        const key = await crypto.subtle.importKey('spki', bytes(pins[envelope.keyId]), { name: 'ECDSA', namedCurve: 'P-256' }, false, ['verify']);
        const payload = bytes(envelope.payload);
        if (!await crypto.subtle.verify({ name: 'ECDSA', hash: 'SHA-256' }, key, bytes(envelope.signature), payload)) throw new Error();
        return JSON.parse(new TextDecoder('utf-8', { fatal: true }).decode(payload));
    } catch { fail('invalid_signature', 'Signed inventory evidence could not be verified.'); }
}
function request(value) { return new Promise((resolve, reject) => { value.onsuccess = () => resolve(value.result); value.onerror = () => reject(value.error); }); }
async function openJournal(name = 'llanpharm-inventory-journal-v1') {
    if (name !== 'llanpharm-inventory-journal-v1' && !/^llanpharm-journal-proof-[a-z0-9-]+$/.test(name)) fail('invalid_request', 'The inventory store name is invalid.');
    return await new Promise((resolve, reject) => {
        const opening = indexedDB.open(name, 2);
        opening.onupgradeneeded = () => {
            for (const name of storeNames) {
                const store = opening.result.objectStoreNames.contains(name) ? opening.transaction.objectStore(name) : opening.result.createObjectStore(name, { keyPath: 'id' });
                if (['grants', 'entries', 'outbox', 'staff'].includes(name) && !store.indexNames.contains('window')) store.createIndex('window', 'windowId');
                if (['entries', 'outbox'].includes(name) && !store.indexNames.contains('sequence')) store.createIndex('sequence', ['windowId', 'sequence'], { unique: true });
                if (name === 'entries' && !store.indexNames.contains('reference')) store.createIndex('reference', ['windowId', 'reference'], { unique: true });
            }
        };
        opening.onsuccess = () => { const db = opening.result; db.onversionchange = () => db.close(); resolve(db); };
        opening.onblocked = () => reject(new TillStorageError('storage_busy', 'Close other inventory windows before retrying.'));
        opening.onerror = () => reject(new TillStorageError('storage_unavailable', 'Inventory storage could not be opened.'));
    });
}
async function transact(db, mode, action) {
    const tx = db.transaction(storeNames, mode, mode === 'readwrite' ? { durability: 'strict' } : {});
    const done = new Promise((resolve, reject) => { tx.oncomplete = resolve; tx.onabort = () => reject(tx.error ?? new Error()); tx.onerror = () => {}; });
    try { const result = await action(tx); await done; return result; }
    catch (error) {
        try { tx.abort(); } catch { /* A finished transaction cannot be aborted again. */ }
        await done.catch(() => {});
        if (error instanceof TillStorageError) throw error;
        fail('storage_failed', 'Inventory storage could not commit. No completion was acknowledged.');
    }
}
function objects(tx, store, windowId) { return request(tx.objectStore(store).index('window').getAll(windowId)); }
function recentEntries(tx, windowId) {
    return new Promise((resolve, reject) => {
        const rows = []; const cursor = tx.objectStore('entries').index('sequence').openCursor(IDBKeyRange.bound([windowId, 0], [windowId, 10000]), 'prev');
        cursor.onerror = () => reject(cursor.error);
        cursor.onsuccess = () => { if (!cursor.result || rows.length === 20) { resolve(rows); return; } rows.push(cursor.result.value); cursor.result.continue(); };
    });
}
async function context(tillDatabase, journalDatabase) {
    const source = await verifiedInventoryContext(tillDatabase);
    const db = await openJournal(journalDatabase);
    try {
        const saved = await transact(db, 'readonly', async tx => {
            const meta = tx.objectStore('metadata');
            const binding = await request(meta.get('binding'));
            if (binding && !sameScope(binding.scope, source.receipt)) fail('scope_mismatch', 'The inventory journal belongs to another installation.');
            const selected = await request(meta.get('current'));
            const windows = await request(meta.getAll());
            const settled = new Set(windows.filter(w => w.receipt).map(w => w.id));
            const candidates = [...new Set(source.rows.filter(row => row.state !== 'Settled' && !settled.has(row.grant.windowId)).map(row => row.grant.windowId))];
            const windowId = candidates.length === 1 ? candidates[0] : selected?.windowId;
            if (!windowId) fail('not_ready', 'Download signed inventory grants for one working shift first.');
            const window = await request(meta.get(windowId));
            return { windowId, window, grants: await objects(tx, 'grants', windowId), staff: await objects(tx, 'staff', windowId),
                recent: await recentEntries(tx, windowId), pendingCount: await request(tx.objectStore('outbox').index('window').count(windowId)), actor: await request(meta.get('actor')) };
        });
        return { ...saved, source, db };
    } catch (error) { db.close(); throw error; }
}
function effectiveTime(window, clientMs) {
    if (!window || !Number.isSafeInteger(clientMs) || clientMs < window.lastClientMs || clientMs < window.clientAnchorMs)
        fail('clock_rollback', 'The device clock changed backwards. Reconnect for inventory review.');
    return Math.max(window.lastEffectiveMs, window.serverAnchorMs + clientMs - window.clientAnchorMs);
}
async function post(route, scope, body) {
    let response;
    try { response = await fetch('/api/v1/operations/' + route, { method: 'POST', credentials: 'omit', cache: 'no-store', redirect: 'error',
        headers: { 'Content-Type': 'application/json', 'X-Tenant-Id': scope.tenantId }, body: JSON.stringify(body), signal: AbortSignal.timeout(20000) }); }
    catch { fail('server_unavailable', 'Inventory synchronization is unavailable. Completed local work is retained.'); }
    if (!response.ok) fail(response.status >= 500 || response.status === 429 ? 'server_unavailable' : 'server_denied', 'Inventory synchronization could not finish. Keep local evidence and retry or request review.');
    const text = await response.text();
    if (text.length > 1000000) fail('invalid_delivery', 'Inventory evidence exceeds its supported limit.');
    let result;
    try { result = JSON.parse(text); } catch { fail('invalid_delivery', 'Inventory evidence is invalid.'); }
    if (!result.isSuccess || !result.data) fail('server_denied', 'The server requires inventory reconciliation. Local work is retained.');
    return result.data;
}
async function challenge(source, windowId, clientMs) {
    if (challengeCache?.windowId === windowId && challengeCache.tenantId === source.receipt.tenantId && clientMs >= challengeCache.at && clientMs - challengeCache.at < 90000) return challengeCache.value;
    const value = await post('stock-allocations/challenge', source.receipt, { deviceId: source.receipt.deviceId, installationId: source.receipt.installationId, page: 0, windowId });
    challengeCache = { windowId, tenantId: source.receipt.tenantId, at: clientMs, value: value.challenge };
    return value.challenge;
}
async function proof(source, windowId, action, digest, clientMs) {
    const scope = source.receipt;
    const token = await challenge(source, windowId, clientMs);
    const message = `llanpharm-inventory-${action}-v1\n${scope.tenantId}\n${scope.deviceId}\n${scope.installationId}\n${windowId}\n${digest}\n${token}`;
    const result = { windowId, deviceId: scope.deviceId, installationId: scope.installationId, challenge: token,
        signature: base64(await crypto.subtle.sign({ name: 'ECDSA', hash: 'SHA-256' }, source.identity.privateKey, encoder.encode(message))) };
    Object.defineProperty(result, 'requestHash', { value: await textHash(message), enumerable: false });
    return result;
}
function validateStaff(p, scope, windowId) {
    if (p.schemaVersion !== 1 || p.purpose !== 'offline-inventory-staff' || p.policyVersion !== 'inventory-12h-v1'
        || !sameScope(p, scope) || p.windowId !== windowId || typeof p.actorId !== 'string' || !p.actorId.length || p.actorId.length > 100
        || !Number.isFinite(Date.parse(p.expiresAt)) || !Number.isFinite(Date.parse(p.issuedAt))
        || Date.parse(p.expiresAt) <= Date.parse(p.issuedAt) || Date.parse(p.expiresAt) - Date.parse(p.issuedAt) > 43200000)
        fail('invalid_scope', 'Staff authority does not belong to this inventory shift.');
    id(p.id); id(p.assignmentId);
}
async function receiveState(ctx, response, clientMs, requestHash) {
    const pins = { ...ctx.source.cache.pins, ...ctx.window?.pins };
    if (!response.verificationKeys || Object.keys(response.verificationKeys).length > 100) fail('invalid_keys', 'Inventory verification keys are invalid.');
    for (const [key, value] of Object.entries(response.verificationKeys)) {
        if (pins[key] && pins[key] !== value) fail('changed_key', 'An inventory verification key changed. Request administrator review.');
        pins[key] = value;
    }
    const state = await verify(response.envelope, pins);
    if (state.schemaVersion !== 1 || state.purpose !== 'inventory-journal-watermark' || state.requestHash !== requestHash || !sameScope(state, ctx.source.receipt) || state.windowId !== ctx.windowId
        || !Number.isSafeInteger(state.acceptedSequence) || state.acceptedSequence < 0 || state.acceptedSequence > 10000 || !/^[0-9A-F]{64}$/.test(state.acceptedHash)
        || !Number.isFinite(Date.parse(state.serverUtc)) || !Array.isArray(state.authorities) || state.authorities.length > 50
        || !Array.isArray(state.grants) || state.grants.length > 5000 || new Set(state.grants.map(row => row.grantId)).size !== state.grants.length
        || state.grants.some(row => !['Issued', 'RevokedHeld', 'ExpiredHeld', 'RestrictedHeld', 'Settled'].includes(row.state)
            || (row.recalledAt != null && (!Number.isFinite(Date.parse(row.recalledAt))
                || Date.parse(row.recalledAt) > Date.parse(state.serverUtc) || row.state === 'Issued'))))
        fail('invalid_scope', 'The server journal watermark does not belong to this installation.');
    const authorities = [];
    for (const row of state.authorities) {
        const payload = await verify(row.authority, pins); validateStaff(payload, ctx.source.receipt, ctx.windowId);
        if (row.revokedAt && !Number.isFinite(Date.parse(row.revokedAt))) fail('invalid_scope', 'Staff revocation evidence is invalid.');
        authorities.push({ payload, envelope: row.authority, revokedAt: row.revokedAt });
    }
    let receipt = null;
    if (state.settlement) {
        receipt = await verify(state.settlement, pins);
        if (receipt.schemaVersion !== 1 || receipt.purpose !== 'inventory-window-settlement' || !sameScope(receipt, ctx.source.receipt) || receipt.windowId !== ctx.windowId
            || receipt.finalSequence !== state.acceptedSequence || receipt.finalHash !== state.acceptedHash || !/^[0-9A-F]{64}$/.test(receipt.manifestHash)
            || !Number.isSafeInteger(receipt.allocationCount) || receipt.allocationCount < 1 || receipt.allocationCount > 5000)
            fail('invalid_scope', 'The settlement receipt does not match the accepted journal.');
    }
    await transact(ctx.db, 'readwrite', async tx => {
        const meta = tx.objectStore('metadata'); const window = await request(meta.get(ctx.windowId));
        if (!window) fail('not_ready', 'Inventory grants must be saved before synchronization.');
        const entry = state.acceptedSequence === 0 ? null : await request(tx.objectStore('entries').index('sequence').get([ctx.windowId, state.acceptedSequence]));
        if (state.acceptedSequence < window.acceptedSequence || state.acceptedSequence > window.sequence || state.acceptedHash !== (entry?.hash ?? zero)
            || Date.parse(state.serverUtc) < window.serverAnchorMs)
            fail('recovery_required', 'Local and server journal history disagree. Keep all evidence and request recovery review.');
        const localGrants = await objects(tx, 'grants', ctx.windowId);
        const grantStates = new Map(state.grants.map(row => [row.grantId, row]));
        if (localGrants.some(row => !grantStates.has(row.id))) fail('recovery_required', 'The server is missing retained inventory grants.');
        for (const row of localGrants) {
            const next = grantStates.get(row.id);
            const recalledAt = row.recalledAt ?? next.recalledAt ?? null;
            if (row.state !== next.state || row.recalledAt !== recalledAt) {
                tx.objectStore('grants').put({ ...row, state: next.state, recalledAt });
            }
        }
        for (const row of authorities) {
            const previous = await request(tx.objectStore('staff').get(row.payload.id));
            if (previous?.envelope && JSON.stringify(previous.envelope) !== JSON.stringify(row.envelope)) fail('conflicting_authority', 'Staff evidence changed.');
            tx.objectStore('staff').put({ ...previous, id: row.payload.id, windowId: ctx.windowId, payload: row.payload, envelope: row.envelope, revokedAt: row.revokedAt });
        }
        const pending = await request(tx.objectStore('outbox').index('sequence').getAll(IDBKeyRange.bound([ctx.windowId, 0], [ctx.windowId, state.acceptedSequence])));
        for (const entry of pending) tx.objectStore('outbox').delete(entry.id);
        meta.put({ ...window, revision: window.revision + 1, complete: window.complete && state.grants.length === localGrants.length, pins, state: response.envelope, acceptedSequence: state.acceptedSequence, acceptedHash: state.acceptedHash,
            serverAnchorMs: Date.parse(state.serverUtc), clientAnchorMs: Math.max(clientMs, window.lastClientMs), lastClientMs: Math.max(clientMs, window.lastClientMs), lastEffectiveMs: Math.max(window.lastEffectiveMs, Date.parse(state.serverUtc)), blocked: false,
            receipt: state.settlement ?? window.receipt, frozen: receipt ? window.frozen ?? { operationId: receipt.id } : window.frozen });
    });
    ctx.window = await transact(ctx.db, 'readonly', tx => request(tx.objectStore('metadata').get(ctx.windowId)));
}

export async function refreshInventory(page, clientMs, tillDatabase, journalDatabase) {
    if (!navigator.onLine) fail('offline', 'Connect to refresh inventory rights.');
    let selected = null;
    const db = await openJournal(journalDatabase);
    try { selected = await transact(db, 'readonly', async tx => { const current = await request(tx.objectStore('metadata').get('current')); const window = current && await request(tx.objectStore('metadata').get(current.windowId)); return window && !window.receipt ? current.windowId : null; }); }
    finally { db.close(); }
    await refreshStockAllocations(page, clientMs, tillDatabase, selected);
    const ctx = await context(tillDatabase, journalDatabase);
    try {
        const rows = ctx.source.rows.filter(row => row.grant.windowId === ctx.windowId);
        if (rows.length < 1 || rows.length > 5000) fail('not_ready', 'No supported inventory window is available.');
        await transact(ctx.db, 'readwrite', async tx => {
            const meta = tx.objectStore('metadata');
            const binding = await request(meta.get('binding'));
            if (binding && !sameScope(binding.scope, ctx.source.receipt)) fail('scope_mismatch', 'The journal belongs to another installation.');
            meta.put({ id: 'binding', scope: ctx.source.receipt }); meta.put({ id: 'current', windowId: ctx.windowId });
            const previous = await request(meta.get(ctx.windowId));
            const initial = previous ?? { id: ctx.windowId, sequence: 0, lastHash: zero, acceptedSequence: 0, acceptedHash: zero, revision: 0,
                lastClientMs: clientMs, lastEffectiveMs: ctx.source.cache.serverAnchorMs };
            if (clientMs < initial.lastClientMs) fail('clock_rollback', 'The device clock moved backwards.');
            for (const row of rows) {
                const previousGrant = await request(tx.objectStore('grants').get(row.grant.grantId));
                if (previousGrant && JSON.stringify(previousGrant.envelope) !== JSON.stringify(row.envelope)) fail('conflicting_grant', 'Inventory grant content changed.');
                tx.objectStore('grants').put({ ...previousGrant, id: row.grant.grantId, windowId: ctx.windowId, payload: row.grant,
                    envelope: row.envelope, state: row.state, remaining: previousGrant?.remaining ?? row.grant.quantity });
            }
            meta.put({ ...initial, revision: initial.revision + 1, pins: { ...initial.pins, ...ctx.source.cache.pins }, complete: !ctx.source.cache.hasMore,
                page: ctx.source.cache.page, hasMore: ctx.source.cache.hasMore, serverAnchorMs: Math.max(initial.serverAnchorMs ?? 0, ctx.source.cache.serverAnchorMs),
                clientAnchorMs: clientMs, lastClientMs: clientMs, blocked: false });
        });
        const inspection = await proof(ctx.source, ctx.windowId, 'inspect', 'inspect', clientMs);
        const response = await post('stock-journal/inspect', ctx.source.receipt, inspection);
        await receiveState(ctx, response, clientMs, inspection.requestHash);
    } finally { ctx.db.close(); }
    return await readInventory(clientMs, tillDatabase, journalDatabase);
}
async function verifiedContext(clientMs, tillDatabase, journalDatabase) {
    const ctx = await context(tillDatabase, journalDatabase);
    try {
        if (!ctx.window) fail('not_ready', 'Refresh inventory rights before using this workspace.');
        const pins = ctx.window.pins;
        const known = new Map(ctx.source.rows.map(row => [row.grant.grantId, row]));
        if (!ctx.window.receipt && ctx.source.rows.some(row => row.grant.windowId === ctx.windowId && row.state === 'Settled')) ctx.window.blocked = true;
        for (const grant of ctx.grants) {
            const contact = known.get(grant.id);
            if (contact && contact.serverMs >= ctx.window.serverAnchorMs && contact.state !== 'Issued') grant.effectiveState = contact.state;
            const payload = await verify(grant.envelope, pins);
            if (JSON.stringify(payload) !== JSON.stringify(grant.payload) || !sameScope(payload, ctx.source.receipt) || payload.windowId !== ctx.windowId
                || payload.purpose !== 'inventory-consumption' || !validInventoryTerms(payload)
                || !Number.isSafeInteger(grant.remaining) || grant.remaining < 0 || grant.remaining > payload.quantity) fail('invalid_scope', 'Stored inventory authority is inconsistent.');
        }
        for (const row of ctx.staff.filter(row => row.envelope)) { const payload = await verify(row.envelope, pins); validateStaff(payload, ctx.source.receipt, ctx.windowId); if (JSON.stringify(payload) !== JSON.stringify(row.payload)) fail('invalid_scope', 'Stored staff authority changed.'); }
        if (ctx.window.receipt) { const receipt = await verify(ctx.window.receipt, pins); if (receipt.purpose !== 'inventory-window-settlement' || receipt.windowId !== ctx.windowId || !sameScope(receipt, ctx.source.receipt)) fail('invalid_scope', 'Stored settlement evidence is invalid.'); }
        effectiveTime(ctx.window, clientMs);
        return ctx;
    } catch (error) { ctx.db.close(); throw error; }
}
export async function readInventory(clientMs, tillDatabase, journalDatabase) {
    const ctx = await verifiedContext(clientMs, tillDatabase, journalDatabase);
    try {
        const now = effectiveTime(ctx.window, clientMs);
        await transact(ctx.db, 'readwrite', async tx => {
            const meta = tx.objectStore('metadata'); const current = await request(meta.get(ctx.windowId));
            if (clientMs < current.lastClientMs) fail('clock_rollback', 'The device clock moved backwards.');
            meta.put({ ...current, lastClientMs: clientMs, lastEffectiveMs: Math.max(current.lastEffectiveMs, now) });
        });
        const active = ctx.actor && unlocked?.token === ctx.actor.token && unlocked?.windowId === ctx.windowId && unlocked.until > now ? ctx.staff.find(row => row.id === unlocked.authorityId && !row.revokedAt && now < Date.parse(row.payload.expiresAt)) : null;
        return { windowId: ctx.windowId, sequence: ctx.window.sequence, acceptedSequence: ctx.window.acceptedSequence,
            pending: ctx.pendingCount, frozen: Boolean(ctx.window.frozen), settled: Boolean(ctx.window.receipt), blocked: ctx.window.blocked || ctx.source.cache.blocked,
            actorId: active?.payload?.actorId ?? null, handoff: ctx.staff.find(row => row.handoff)?.handoff ?? null,
            page: ctx.window.page ?? 0, hasMore: Boolean(ctx.window.hasMore), grantManifestComplete: Boolean(ctx.window.complete),
            entries: ctx.recent.map(row => ({ id: row.id, sequence: row.sequence, reference: row.reference,
                occurredAt: JSON.parse(new TextDecoder().decode(bytes(row.payload))).occurredAt, acknowledged: row.sequence <= ctx.window.acceptedSequence })),
            staff: ctx.staff.filter(row => row.envelope && row.encrypted).map(row => ({ id: row.id, actorId: row.payload.actorId,
                expiresAt: row.payload.expiresAt, revoked: Boolean(row.revokedAt), available: !row.revokedAt && now < Date.parse(row.payload.expiresAt) })),
            grants: ctx.grants.map(row => ({ id: row.id, productId: row.payload.productId, productName: row.payload.productName,
                lot: row.payload.lot, baseUnit: row.payload.baseUnit, expiryDate: row.payload.expiryDate, remaining: row.remaining, supplyIncrement: row.payload.supplyIncrement ?? 1,
                canUse: ctx.window.complete && !ctx.window.receipt && !ctx.window.frozen && !ctx.window.blocked && !ctx.source.cache.blocked && usableGrant(row, now),
                state: ctx.window.receipt ? 'Settled' : row.recalledAt ? 'RecalledHeld' : ctx.window.frozen ? 'Frozen'
                    : now >= Date.parse(row.payload.expiresAt) ? 'ExpiredHeld' : row.effectiveState ?? row.state })) };
    } finally { ctx.db.close(); }
}
async function passwordKey(passphrase, salt, usage) {
    const material = await crypto.subtle.importKey('raw', encoder.encode(passphrase), 'PBKDF2', false, ['deriveKey']);
    return await crypto.subtle.deriveKey({ name: 'PBKDF2', salt, iterations: 600000, hash: 'SHA-256' }, material, { name: 'AES-GCM', length: 256 }, false, usage);
}
export async function prepareStaffKey(passphrase, clientMs, tillDatabase, journalDatabase) {
    if (typeof passphrase !== 'string' || passphrase.length < 12 || passphrase.length > 128) fail('invalid_request', 'Use a local passphrase of twelve to 128 characters.');
    if (!navigator.onLine) fail('offline', 'Connect before preparing a staff key.');
    const ctx = await verifiedContext(clientMs, tillDatabase, journalDatabase);
    try {
        if (ctx.window.frozen || ctx.window.receipt || ctx.window.blocked) fail('frozen', 'This inventory shift cannot accept staff keys.');
        const key = await crypto.subtle.generateKey({ name: 'ECDSA', namedCurve: 'P-256' }, true, ['sign', 'verify']);
        const privateBytes = new Uint8Array(await crypto.subtle.exportKey('pkcs8', key.privateKey));
        const publicKey = base64(await crypto.subtle.exportKey('spki', key.publicKey));
        const salt = crypto.getRandomValues(new Uint8Array(16)); const iv = crypto.getRandomValues(new Uint8Array(12));
        let encrypted;
        try { encrypted = base64(await crypto.subtle.encrypt({ name: 'AES-GCM', iv, additionalData: encoder.encode(ctx.windowId) }, await passwordKey(passphrase, salt, ['encrypt']), privateBytes)); }
        finally { privateBytes.fill(0); }
        const operationId = crypto.randomUUID();
        await transact(ctx.db, 'readwrite', async tx => {
            const staff = await objects(tx, 'staff', ctx.windowId);
            if (staff.length >= 50) fail('capacity', 'This shift reached its local staff-key capacity.');
            tx.objectStore('staff').put({ id: operationId, windowId: ctx.windowId, publicKey, encrypted, salt: base64(salt), iv: base64(iv), attempts: 0, nextAttemptMs: 0 });
        });
        await staffHandoff(ctx, operationId, publicKey, clientMs);
    } finally { ctx.db.close(); }
    return await readInventory(clientMs, tillDatabase, journalDatabase);
}
async function staffHandoff(ctx, operationId, publicKey, clientMs) {
    const scope = ctx.source.receipt; const token = await challenge(ctx.source, ctx.windowId, clientMs);
    const message = `llanpharm-staff-key-v1\n${scope.tenantId}\n${scope.deviceId}\n${scope.installationId}\n${ctx.windowId}\n${operationId}\n${await textHash(publicKey)}\n${token}`;
    const data = { operationId, windowId: ctx.windowId, deviceId: scope.deviceId, installationId: scope.installationId, publicKey, challenge: token,
        signature: base64(await crypto.subtle.sign({ name: 'ECDSA', hash: 'SHA-256' }, ctx.source.identity.privateKey, encoder.encode(message))) };
    const handoff = base64(encoder.encode(JSON.stringify(data)));
    await transact(ctx.db, 'readwrite', async tx => { const store = tx.objectStore('staff'); const row = await request(store.get(operationId)); store.put({ ...row, handoff }); });
}
export async function renewStaffKey(clientMs, tillDatabase, journalDatabase) {
    const ctx = await verifiedContext(clientMs, tillDatabase, journalDatabase);
    try { const row = ctx.staff.find(row => row.encrypted && !row.envelope); if (!row) fail('not_ready', 'Prepare a local staff key first.'); await staffHandoff(ctx, row.id, row.publicKey, clientMs); }
    finally { ctx.db.close(); }
    return await readInventory(clientMs, tillDatabase, journalDatabase);
}
export async function importStaffAuthority(handoff, clientMs, tillDatabase, journalDatabase) {
    const ctx = await verifiedContext(clientMs, tillDatabase, journalDatabase);
    try {
        let envelope; try { if (handoff.length > 20000) throw new Error(); envelope = JSON.parse(new TextDecoder('utf-8', { fatal: true }).decode(bytes(handoff))); } catch { fail('invalid_request', 'The signed staff response is invalid.'); }
        const payload = await verify(envelope, ctx.window.pins); validateStaff(payload, ctx.source.receipt, ctx.windowId);
        await transact(ctx.db, 'readwrite', async tx => {
            const store = tx.objectStore('staff'); const key = await request(store.get(payload.id));
            if (!key?.encrypted || key.publicKey !== payload.publicKey || key.windowId !== ctx.windowId) fail('scope_mismatch', 'This staff key was not prepared in this browser installation.');
            if (key.envelope && JSON.stringify(key.envelope) !== JSON.stringify(envelope)) fail('conflicting_authority', 'Staff evidence cannot be replaced.');
            store.put({ ...key, payload, envelope, handoff: null });
        });
    } finally { ctx.db.close(); }
    return await readInventory(clientMs, tillDatabase, journalDatabase);
}
export async function unlockStaff(authorityId, passphrase, clientMs, tillDatabase, journalDatabase) {
    unlocked = null;
    if (typeof passphrase !== 'string' || !passphrase.length || passphrase.length > 128) fail('reauthentication_denied', 'The local staff passphrase could not be verified.');
    const ctx = await verifiedContext(clientMs, tillDatabase, journalDatabase);
    try {
        const row = ctx.staff.find(row => row.id === authorityId && row.encrypted && row.envelope);
        const now = effectiveTime(ctx.window, clientMs);
        if (!row || row.revokedAt || now < Date.parse(row.payload.issuedAt) || now >= Date.parse(row.payload.expiresAt)
            || ctx.window.blocked || ctx.window.frozen || now < (row.nextAttemptMs ?? 0)) fail('reauthentication_denied', 'Staff access is unavailable, expired or temporarily locked.');
        let privateKey;
        try {
            const raw = new Uint8Array(await crypto.subtle.decrypt({ name: 'AES-GCM', iv: bytes(row.iv), additionalData: encoder.encode(ctx.windowId) }, await passwordKey(passphrase, bytes(row.salt), ['decrypt']), bytes(row.encrypted)));
            try { privateKey = await crypto.subtle.importKey('pkcs8', raw, { name: 'ECDSA', namedCurve: 'P-256' }, false, ['sign']); }
            finally { raw.fill(0); }
            const check = encoder.encode('llanpharm-staff-unlock-v1');
            const signature = await crypto.subtle.sign({ name: 'ECDSA', hash: 'SHA-256' }, privateKey, check);
            const publicKey = await crypto.subtle.importKey('spki', bytes(row.payload.publicKey), { name: 'ECDSA', namedCurve: 'P-256' }, false, ['verify']);
            if (!await crypto.subtle.verify({ name: 'ECDSA', hash: 'SHA-256' }, publicKey, signature, check)) throw new Error();
        } catch {
            await transact(ctx.db, 'readwrite', async tx => { const store = tx.objectStore('staff'); const current = await request(store.get(authorityId)); const attempts = (current.attempts ?? 0) + 1; store.put({ ...current, attempts: attempts % 5, nextAttemptMs: attempts >= 5 ? now + 300000 : current.nextAttemptMs }); });
            fail('reauthentication_denied', 'The local staff passphrase could not be verified.');
        }
        const token = crypto.randomUUID(); const until = Math.min(now + 300000, Date.parse(row.payload.expiresAt));
        await transact(ctx.db, 'readwrite', async tx => { const store = tx.objectStore('staff'); const current = await request(store.get(authorityId)); store.put({ ...current, attempts: 0, nextAttemptMs: 0 }); tx.objectStore('metadata').put({ id: 'actor', authorityId, token, until }); });
        unlocked = { authorityId, privateKey, token, windowId: ctx.windowId, until };
    } finally { ctx.db.close(); }
    return await readInventory(clientMs, tillDatabase, journalDatabase);
}
export async function lockStaff(clientMs, tillDatabase, journalDatabase) {
    unlocked = null;
    const ctx = await context(tillDatabase, journalDatabase);
    try { await transact(ctx.db, 'readwrite', async tx => { tx.objectStore('metadata').delete('actor'); }); }
    finally { ctx.db.close(); }
    return await readInventory(clientMs, tillDatabase, journalDatabase);
}

export function commitFefoInventoryUse(operationId, reference, productId, lines, clientMs, tillDatabase, journalDatabase) {
    id(productId);
    return commitInventoryUse(operationId, reference, lines, clientMs, tillDatabase, journalDatabase, productId);
}

export async function commitInventoryUse(operationId, reference, lines, clientMs, tillDatabase, journalDatabase, productId = null) {
    id(operationId);
    if (typeof reference !== 'string' || !reference.trim() || reference.length > 100 || !Array.isArray(lines) || lines.length < 1 || lines.length > 20) fail('invalid_request', 'Supply a reviewable reference and up to twenty stock lines.');
    const ctx = await verifiedContext(clientMs, tillDatabase, journalDatabase);
    try {
        const old = await transact(ctx.db, 'readonly', tx => request(tx.objectStore('entries').get(operationId)));
        if (old) {
            if (old.reference !== reference.trim() || (old.productId ?? null) !== productId || JSON.stringify(old.lines) !== JSON.stringify(lines))
                fail('conflicting_operation', 'This inventory identity already has different content.');
            return await readInventory(clientMs, tillDatabase, journalDatabase);
        }
        const now = effectiveTime(ctx.window, clientMs); const access = unlocked;
        const staff = ctx.staff.find(row => row.id === access?.authorityId);
        if (!access || access.windowId !== ctx.windowId || !staff?.envelope || staff.revokedAt || access.token !== ctx.actor?.token || now >= access.until
            || now < Date.parse(staff.payload.issuedAt) || now >= Date.parse(staff.payload.expiresAt)) fail('reauthentication_required', 'Unlock your own current staff authority before recording stock use.');
        if (ctx.window.frozen || ctx.window.receipt || ctx.window.blocked || ctx.source.cache.blocked || ctx.window.sequence >= 10000) fail('frozen', 'This inventory journal cannot accept new work.');
        const totals = new Map();
        for (const line of lines) { id(line.grantId); if (!Number.isSafeInteger(line.quantity) || line.quantity < 1 || line.quantity > 1000000000) fail('invalid_request', 'A positive bounded whole-unit quantity is required.'); totals.set(line.grantId, (totals.get(line.grantId) ?? 0) + line.quantity); }
        for (const [grantId, quantity] of totals) {
            const grant = ctx.grants.find(row => row.id === grantId);
            if (!grant || !usableGrant(grant, now) || quantity > grant.remaining || quantity % (grant.payload.supplyIncrement ?? 1) !== 0)
                fail('insufficient_authority', 'Use only eligible stock within this till\'s remaining signed authority.');
        }
        if (productId !== null) {
            if (!ctx.window.complete) fail('incomplete_manifest', 'Refresh and download all assigned inventory pages before picking stock.');
            const requested = lines.reduce((sum, row) => sum + row.quantity, 0);
            const current = requested <= 1000000000 ? selectFefo(ctx.grants, productId, requested, now) : null;
            if (current === null || current.length !== lines.length || current.some((row, index) =>
                row.grantId !== lines[index].grantId || row.quantity !== lines[index].quantity))
                fail('fefo_changed', 'The available batch order changed. Review the current pick before committing.');
        }
        const scope = ctx.source.receipt;
        const payload = { schemaVersion: 1, purpose: 'inventory-quantity-use', operationId, tenantId: scope.tenantId, branchId: scope.branchId, deviceId: scope.deviceId,
            installationId: scope.installationId, windowId: ctx.windowId, authorityId: access.authorityId, sequence: ctx.window.sequence + 1, previousHash: ctx.window.lastHash,
            occurredAt: new Date(now).toISOString(), reference: reference.trim(), lines };
        const encoded = encoder.encode(JSON.stringify(payload)); const digest = await hash(encoded);
        const entry = { id: operationId, windowId: ctx.windowId, sequence: payload.sequence, hash: digest, reference: reference.trim(), lines, productId,
            payload: base64(encoded), signature: base64(await crypto.subtle.sign({ name: 'ECDSA', hash: 'SHA-256' }, access.privateKey, encoded)) };
        await transact(ctx.db, 'readwrite', async tx => {
            const meta = tx.objectStore('metadata'); const window = await request(meta.get(ctx.windowId)); const actor = await request(meta.get('actor'));
            const currentStaff = await request(tx.objectStore('staff').get(access.authorityId));
            effectiveTime(window, clientMs);
            if (await request(tx.objectStore('entries').index('reference').get([ctx.windowId, reference.trim()]))) fail('duplicate_reference', 'This use reference is already committed. Check recent entries.');
            if (window.revision !== ctx.window.revision || actor?.token !== access.token || currentStaff.revokedAt || window.frozen || window.receipt || window.blocked)
                fail('journal_changed', 'Inventory or staff state changed. Check saved work before retrying.');
            for (const [grantId, quantity] of totals) { const row = await request(tx.objectStore('grants').get(grantId)); if (!row || row.recalledAt || quantity > row.remaining || row.state !== 'Issued') fail('insufficient_authority', 'This till has insufficient remaining authority.'); tx.objectStore('grants').put({ ...row, remaining: row.remaining - quantity }); }
            tx.objectStore('entries').add(entry); tx.objectStore('outbox').add(entry);
            meta.put({ ...window, sequence: entry.sequence, lastHash: digest, revision: window.revision + 1, lastClientMs: clientMs, lastEffectiveMs: now });
        });
    } finally { ctx.db.close(); }
    return await readInventory(clientMs, tillDatabase, journalDatabase);
}
export async function syncInventory(clientMs, tillDatabase, journalDatabase) {
    if (!navigator.onLine) fail('offline', 'Reconnect to synchronize completed inventory work.');
    const ctx = await verifiedContext(clientMs, tillDatabase, journalDatabase);
    try {
        const inspection = await proof(ctx.source, ctx.windowId, 'inspect', 'inspect', clientMs);
        await receiveState(ctx, await post('stock-journal/inspect', ctx.source.receipt, inspection), clientMs, inspection.requestHash);
        for (let batch = 0; batch < 20; batch++) {
            const entries = await transact(ctx.db, 'readonly', tx => request(tx.objectStore('outbox').index('sequence').getAll(IDBKeyRange.bound([ctx.windowId, 0], [ctx.windowId, 10000]), 50)));
            if (!entries.length) break;
            const wire = entries.map(row => ({ payload: row.payload, signature: row.signature }));
            const digest = await textHash(entries.map(row => row.hash).join('\n'));
            const uploadProof = await proof(ctx.source, ctx.windowId, 'upload', digest, clientMs);
            const result = await post('stock-journal/upload', ctx.source.receipt, { proof: uploadProof, entries: wire });
            await receiveState(ctx, result, clientMs, uploadProof.requestHash);
        }
        const window = await transact(ctx.db, 'readonly', tx => request(tx.objectStore('metadata').get(ctx.windowId)));
        if (window.frozen && !window.receipt && window.acceptedSequence === window.sequence) {
            const f = window.frozen;
            const digest = await textHash(`${f.operationId}\n${f.manifestHash}\n${f.allocationCount}\n${f.finalSequence}\n${f.finalHash}`);
            const settleProof = await proof(ctx.source, ctx.windowId, 'settle', digest, clientMs);
            const result = await post('stock-journal/settle', ctx.source.receipt, { operationId: f.operationId,
                proof: settleProof, manifestHash: f.manifestHash, allocationCount: f.allocationCount, finalSequence: f.finalSequence, finalHash: f.finalHash });
            await receiveState(ctx, result, clientMs, settleProof.requestHash);
        }
    } catch (error) {
        if (['server_denied', 'recovery_required', 'invalid_signature', 'invalid_scope', 'changed_key'].includes(error?.code)) {
            await transact(ctx.db, 'readwrite', async tx => { const meta = tx.objectStore('metadata'); const window = await request(meta.get(ctx.windowId)); meta.put({ ...window, blocked: true, revision: window.revision + 1 }); });
        }
        throw error;
    } finally { ctx.db.close(); }
    return await readInventory(clientMs, tillDatabase, journalDatabase);
}
export async function inspectConnectedInventory(clientMs, tillDatabase, journalDatabase) {
    if (!navigator.onLine) return await readInventory(clientMs, tillDatabase, journalDatabase);
    const ctx = await verifiedContext(clientMs, tillDatabase, journalDatabase);
    try {
        const inspection = await proof(ctx.source, ctx.windowId, 'inspect', 'inspect', clientMs);
        await receiveState(ctx, await post('stock-journal/inspect', ctx.source.receipt, inspection), clientMs, inspection.requestHash);
    } finally { ctx.db.close(); }
    return await readInventory(clientMs, tillDatabase, journalDatabase);
}

export async function freezeInventory(clientMs, tillDatabase, journalDatabase) {
    const ctx = await verifiedContext(clientMs, tillDatabase, journalDatabase);
    try {
        if (!ctx.window.complete || !ctx.grants.length || ctx.grants.length > 5000 || ctx.window.receipt) fail('incomplete_manifest', 'Download every allocation page before freezing the inventory shift.');
        const manifestHash = await textHash(ctx.grants.map(row => row.id).sort().join('\n'));
        await transact(ctx.db, 'readwrite', async tx => {
            const meta = tx.objectStore('metadata'); const window = await request(meta.get(ctx.windowId));
            if (window.revision !== ctx.window.revision) fail('journal_changed', 'Inventory changed while preparing settlement.');
            const frozen = window.frozen?.manifestHash === manifestHash ? window.frozen : { operationId: crypto.randomUUID(), manifestHash,
                allocationCount: ctx.grants.length, finalSequence: window.sequence, finalHash: window.lastHash };
            meta.put({ ...window, frozen, revision: window.revision + 1 }); meta.delete('actor');
        });
        unlocked = null;
    } finally { ctx.db.close(); }
    return await readInventory(clientMs, tillDatabase, journalDatabase);
}
export function watchInventoryOnline(reference) { stopInventoryOnline(); onlineHandler = () => { reference.invokeMethodAsync('InventoryConnected').catch(() => {}); }; window.addEventListener('online', onlineHandler); }
export function stopInventoryOnline() { if (onlineHandler) window.removeEventListener('online', onlineHandler); onlineHandler = null; unlocked = null; }

export async function inventoryPendingForCurrentTill() {
    const source = await openTillStore();
    try {
        const current = await source.readAuthorityContext();
        const db = await openJournal();
        try {
            return await transact(db, 'readonly', async tx => {
                const binding = await request(tx.objectStore('metadata').get('binding'));
                const pending = await request(tx.objectStore('outbox').count());
                if ((binding && !sameScope(binding.scope, current.receipt)) || (!binding && pending > 0))
                    fail('recovery_required', 'Pending inventory belongs to an unresolved installation. Keep its data for review.');
                return pending;
            });
        } finally { db.close(); }
    } finally { source.close(); }
}
