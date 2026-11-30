import { openTillStore, TillStorageError } from './till-store.js';
const keys = ['tenantId', 'branchId', 'deviceId', 'installationId'];
const purpose = 'stock-budget-only';
const maxWindow = 12 * 60 * 60 * 1000;
function fail(code, message) { throw new TillStorageError(code, message); }
function bytes(base64) {
    if (typeof base64 !== 'string' || base64.length > 1000000) fail('invalid_signature', 'Allocation evidence is invalid.');
    try { return Uint8Array.from(atob(base64), character => character.charCodeAt(0)); }
    catch { fail('invalid_signature', 'Allocation evidence is invalid.'); }
}
async function hash(value) {
    return [...new Uint8Array(await crypto.subtle.digest('SHA-256', value))]
        .map(value => value.toString(16).padStart(2, '0')).join('').toUpperCase();
}
async function verify(envelope, pins) {
    if (!envelope || typeof envelope.keyId !== 'string' || !pins[envelope.keyId])
        fail('unknown_key', 'An allocation verification key is unavailable. Reconnect to your administrator.');
    try {
        const key = await crypto.subtle.importKey('spki', bytes(pins[envelope.keyId]),
            { name: 'ECDSA', namedCurve: 'P-256' }, false, ['verify']);
        const payload = bytes(envelope.payload);
        const valid = await crypto.subtle.verify({ name: 'ECDSA', hash: 'SHA-256' }, key,
            bytes(envelope.signature), payload);
        if (!valid) fail('invalid_signature', 'Allocation verification failed.');
        return JSON.parse(new TextDecoder('utf-8', { fatal: true }).decode(payload));
    } catch (error) {
        if (error instanceof TillStorageError) throw error;
        fail('invalid_signature', 'Allocation verification failed.');
    }
}
function scopeMatches(payload, scope) { return keys.every(key => payload[key] === scope[key]); }
async function readPackets(context, pins, pages) {
    const scope = context.receipt;
    const identityHash = await hash(bytes(context.identity.publicKey));
    const found = new Map();
    for (const record of Object.values(pages)) {
        const delivery = await verify(record.delivery, pins);
        if (delivery.schemaVersion !== 1 || delivery.purpose !== 'stock-allocation-delivery'
            || !scopeMatches(delivery, scope) || !Array.isArray(delivery.items) || delivery.items.length > 50
            || !Number.isInteger(delivery.page) || delivery.page < 0 || !Number.isFinite(Date.parse(delivery.serverUtc)))
            fail('invalid_scope', 'Allocation delivery does not belong to this installation.');
        for (const item of delivery.items) {
            const grant = await verify(item.grant, pins);
            const issued = Date.parse(grant.issuedAt), expires = Date.parse(grant.expiresAt);
            if (grant.schemaVersion !== 1 || grant.purpose !== purpose || grant.policyVersion !== 'pilot-12h-v1'
                || !scopeMatches(grant, scope) || grant.deviceKeyHash !== identityHash
                || !Number.isSafeInteger(grant.quantity) || grant.quantity < 1 || grant.quantity > 1000000000
                || !Number.isFinite(issued) || !Number.isFinite(expires) || expires <= issued || expires - issued > maxWindow
                || !['Issued', 'ExpiredHeld', 'RevokedHeld', 'RestrictedHeld'].includes(item.state))
                fail('invalid_scope', 'An allocation does not match this till, policy or quantity limit.');
            const previous = found.get(grant.grantId);
            if (previous && JSON.stringify(previous.envelope) !== JSON.stringify(item.grant))
                fail('conflicting_grant', 'Conflicting allocation evidence was received.');
            if (!previous || Date.parse(delivery.serverUtc) >= previous.serverMs)
                found.set(grant.grantId, { grant, envelope: item.grant, state: item.state, serverMs: Date.parse(delivery.serverUtc) });
        }
    }
    return [...found.values()];
}
function effectiveTime(cache, clientMs) {
    if (!Number.isSafeInteger(clientMs) || clientMs < cache.lastClientMs || clientMs < cache.clientAnchorMs)
        fail('clock_rollback', 'The device clock moved backwards. Reconnect before using allocation information.');
    const now = Math.max(cache.lastEffectiveMs, cache.serverAnchorMs + clientMs - cache.clientAnchorMs);
    if (!Number.isSafeInteger(now)) fail('invalid_clock', 'The device clock could not be checked.');
    return now;
}
async function post(route, tenant, body) {
    const response = await fetch('/api/v1/operations/stock-allocations/' + route, {
        method: 'POST', credentials: 'omit', cache: 'no-store', redirect: 'error',
        headers: { 'Content-Type': 'application/json', 'X-Tenant-Id': tenant },
        body: JSON.stringify(body), signal: AbortSignal.timeout(20000)
    });
    if (!response.ok && (response.status >= 500 || response.status === 429 || response.status === 404))
        fail('server_unavailable', 'The server is temporarily unavailable. Saved allocation evidence has been retained.');
    if (!response.ok) fail('server_denied', 'The server could not verify this till or its allocation access.');
    const text = await response.text();
    if (text.length > 1000000) fail('invalid_delivery', 'Allocation delivery exceeds the supported size.');
    const result = JSON.parse(text);
    if (!result.isSuccess || !result.data) fail('server_denied', 'The server could not verify allocation access.');
    return result.data;
}
export async function refreshStockAllocations(page, clientMs, databaseName) {
    if (!navigator.onLine) fail('offline', 'Connect to refresh stock allocations.');
    if (!window.isSecureContext) fail('insecure_origin', 'A secure connection is required.');
    if (!Number.isInteger(page) || page < 0 || page >= 100) fail('page_limit', 'The supported allocation page limit was reached.');
    const store = await openTillStore(databaseName);
    try {
        const context = await store.readAuthorityContext();
        const scope = context.receipt;
        const request = { deviceId: scope.deviceId, installationId: scope.installationId, page };
        const challenge = await post('challenge', scope.tenantId, request);
        const message = `llanpharm-stock-read-v1\n${scope.tenantId}\n${scope.deviceId}\n${scope.installationId}\n${page}\n${challenge.challenge}`;
        const signature = btoa(String.fromCharCode(...new Uint8Array(await crypto.subtle.sign(
            { name: 'ECDSA', hash: 'SHA-256' }, context.identity.privateKey, new TextEncoder().encode(message)))));
        const response = await post('download', scope.tenantId, { ...request, challenge: challenge.challenge, signature });
        const pins = { ...(context.cache?.pins ?? {}) };
        if (!response.verificationKeys || Object.keys(response.verificationKeys).length > 100)
            fail('invalid_keys', 'The verification-key set is invalid.');
        for (const [id, key] of Object.entries(response.verificationKeys)) {
            if (pins[id] && pins[id] !== key) fail('changed_key', 'A verification-key identifier changed. Contact your administrator.');
            pins[id] = key;
        }
        const delivery = await verify(response.delivery, pins);
        if (delivery.requestHash !== await hash(new TextEncoder().encode(challenge.challenge))
            || delivery.page !== page || !scopeMatches(delivery, scope))
            fail('invalid_delivery', 'Allocation delivery does not match this request.');
        const serverMs = Date.parse(delivery.serverUtc);
        if (!Number.isFinite(serverMs) || (context.cache && serverMs < context.cache.serverAnchorMs))
            fail('old_delivery', 'An older server response cannot replace current allocation information.');
        const pages = { ...(context.cache?.pages ?? {}), [page]: { delivery: response.delivery } };
        await readPackets(context, pins, pages);
        const cache = { pins, pages, blocked: false, serverAnchorMs: serverMs, clientAnchorMs: clientMs,
            lastClientMs: clientMs, lastEffectiveMs: serverMs, page, hasMore: delivery.hasMore };
        await store.saveAuthorityCache(scope, context.cache?.revision ?? 0, cache);
    } catch (error) {
        if (error?.code === 'server_denied') {
            const current = await store.readAuthorityContext();
            if (current.cache) await store.saveAuthorityCache(current.receipt, current.cache.revision, { ...current.cache, blocked: true });
        }
        throw error;
    } finally { store.close(); }
    return await readStockAllocations(clientMs, databaseName);
}
export async function readStockAllocations(clientMs, databaseName) {
    const store = await openTillStore(databaseName);
    try {
        for (let attempt = 0; attempt < 2; attempt++) {
            const context = await store.readAuthorityContext();
            const cache = context.cache;
            if (!cache) return { cached: false, blocked: false, message: 'No verified allocations are cached.', items: [], page: 0, hasMore: false };
            const grants = await readPackets(context, cache.pins, cache.pages);
            const now = effectiveTime(cache, clientMs);
            try {
                await store.saveAuthorityCache(context.receipt, cache.revision, { ...cache, lastClientMs: clientMs, lastEffectiveMs: now });
            } catch (error) {
                if (error.code === 'cache_changed' && attempt === 0) continue;
                throw error;
            }
            return { cached: true, blocked: cache.blocked, page: cache.page, hasMore: cache.hasMore,
                lastContact: new Date(cache.serverAnchorMs).toISOString(),
                message: cache.blocked ? 'Server access was denied. Reconnect after administrator review.' : 'Verified stock budgets. Staff authorization and checkout remain separate.',
                items: grants.map(item => ({ id: item.grant.grantId, productName: item.grant.productName,
                    lot: item.grant.lot, quantity: item.grant.quantity, baseUnit: item.grant.baseUnit,
                    expiresAt: item.grant.expiresAt, state: cache.blocked ? 'Blocked' : now >= Date.parse(item.grant.expiresAt) ? 'ExpiredHeld' : item.state })) };
        }
    } finally { store.close(); }
}
