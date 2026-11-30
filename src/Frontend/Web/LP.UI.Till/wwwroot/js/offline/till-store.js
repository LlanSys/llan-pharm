const defaultDatabase = 'llanpharm-till';
const stores = ['metadata', 'grants', 'sales', 'outbox'];
const scopeKeys = ['tenantId', 'branchId', 'deviceId', 'installationId'];
const guidPattern = /^[0-9a-f]{8}-[0-9a-f]{4}-[0-9a-f]{4}-[0-9a-f]{4}-[0-9a-f]{12}$/i;

export class TillStorageError extends Error {
    constructor(code, message) {
        super(message);
        this.name = 'TillStorageError';
        this.code = code;
    }
}

function fail(code, message) {
    throw new TillStorageError(code, message);
}

function identifier(value) {
    if (typeof value !== 'string' || !guidPattern.test(value)) {
        fail('invalid_request', 'A valid identifier is required.');
    }
    return value.toLowerCase();
}

function scopeOf(value) {
    if (!value || typeof value !== 'object') {
        fail('invalid_request', 'The installation scope is required.');
    }
    return Object.fromEntries(scopeKeys.map(key => [key, identifier(value[key])]));
}

function sameScope(left, right) {
    return scopeKeys.every(key => left[key] === right[key]);
}

function integer(value, minimum = 0) {
    if (!Number.isSafeInteger(value) || value < minimum) {
        fail('invalid_request', 'An exact nonnegative quantity or monetary amount is required.');
    }
    return value;
}

function requestResult(request) {
    return new Promise((resolve, reject) => {
        request.onsuccess = () => resolve(request.result);
        request.onerror = () => reject(request.error);
    });
}

function transactionResult(transaction) {
    return new Promise((resolve, reject) => {
        transaction.oncomplete = () => resolve();
        transaction.onabort = () => reject(transaction.error
            || new TillStorageError('transaction_aborted', 'The local transaction was not saved.'));
        transaction.onerror = () => {
            // Abort is the terminal event. Rejecting early could report a failure before rollback finishes.
        };
    });
}

async function transact(database, names, mode, work) {
    const transaction = database.transaction(names, mode, { durability: 'strict' });
    const completion = transactionResult(transaction);
    // Attach both observers immediately, including when a request fails before work returns.
    let result;
    const execution = (async () => {
        try {
            result = await work(transaction);
        } catch (error) {
            try {
                transaction.abort();
            } catch (abortError) {
                // An already aborted/completed transaction cannot be aborted a second time.
                if (abortError.name !== 'InvalidStateError') {
                    throw abortError;
                }
            }
            throw error;
        }
    })();

    try {
        await Promise.all([execution, completion]);
        return result;
    } catch (error) {
        // All rejections are observed; no acknowledgement is issued until commit or rollback has finished.
        await Promise.allSettled([execution, completion]);
        if (error instanceof TillStorageError) {
            throw error;
        }
        if (error?.name === 'QuotaExceededError') {
            fail('storage_full', 'Local storage is full. The transaction was not completed.');
        }
        fail('storage_failure', 'The local transaction could not be saved.');
    }
}

async function requireInstallation(transaction, scope) {
    const installation = await requestResult(transaction.objectStore('metadata').get('installation'));
    if (!installation) {
        fail('not_enrolled', 'This till has no local installation binding.');
    }
    if (!sameScope(installation.scope, scope)) {
        fail('scope_mismatch', 'The operation does not belong to this till installation.');
    }
    return installation;
}

function normalizedSale(value) {
    if (!value || !Array.isArray(value.lines) || value.lines.length < 1 || value.lines.length > 100) {
        fail('invalid_request', 'A sale must contain between one and one hundred lines.');
    }
    if (typeof value.occurredAt !== 'string'
        || !/^\d{4}-\d{2}-\d{2}T\d{2}:\d{2}:\d{2}(?:\.\d{1,7})?Z$/.test(value.occurredAt)
        || !Number.isFinite(Date.parse(value.occurredAt))
        || new Date(value.occurredAt).toISOString().slice(0, 19) !== value.occurredAt.slice(0, 19)) {
        fail('invalid_request', 'A captured UTC occurrence time is required.');
    }
    if (value.currency !== 'KES') {
        fail('invalid_request', 'The initial local journal supports KES only.');
    }
    return {
        operationId: identifier(value.operationId),
        scope: scopeOf(value.scope),
        actorId: identifier(value.actorId),
        occurredAt: value.occurredAt,
        currency: value.currency,
        cashTenderedMinor: integer(value.cashTenderedMinor),
        lines: value.lines.map(line => {
            if (!line || typeof line !== 'object') {
                fail('invalid_request', 'A valid sale line is required.');
            }
            return {
                grantId: identifier(line.grantId),
                quantity: integer(line.quantity, 1),
                unitPriceMinor: integer(line.unitPriceMinor)
            };
        })
    };
}

export async function openTillStore(name = defaultDatabase) {
    if (typeof indexedDB === 'undefined') {
        fail('storage_unavailable', 'Transactional browser storage is unavailable.');
    }
    if (name !== defaultDatabase && !/^llanpharm-till-proof-[a-z0-9-]+$/.test(name)) {
        fail('invalid_request', 'The local database name is invalid.');
    }
    const database = await new Promise((resolve, reject) => {
        let blocked = false;
        const opening = indexedDB.open(name, 1);
        opening.onupgradeneeded = () => {
            const db = opening.result;
            for (const store of stores) {
                db.createObjectStore(store, { keyPath: store === 'metadata' ? 'key' : 'id' });
            }
        };
        opening.onblocked = () => {
            blocked = true;
            reject(new TillStorageError('storage_busy', 'Close other till windows before updating local storage.'));
        };
        opening.onerror = () => reject(new TillStorageError('storage_unavailable', 'Local storage could not be opened.'));
        opening.onsuccess = () => {
            if (blocked) {
                opening.result.close();
                return;
            }
            resolve(opening.result);
        };
    });
    database.onversionchange = () => database.close();

    return {
        close() {
            database.close();
        },

        // Persistence primitives only. Trusted enrollment, signed authority and policy verification
        // must be implemented by the application boundary before these methods are connected to sales UI.
        async bindInstallation(value) {
            const scope = scopeOf(value);
            return transact(database, ['metadata'], 'readwrite', async transaction => {
                const metadata = transaction.objectStore('metadata');
                const existing = await requestResult(metadata.get('installation'));
                if (existing && !sameScope(existing.scope, scope)) {
                    fail('scope_mismatch', 'This browser is already bound to a different installation.');
                }
                if (!existing) {
                    metadata.add({ key: 'installation', scope, lastSequence: 0 });
                }
                return scope;
            });
        },

        async storeGrant(value) {
            const scope = scopeOf(value?.scope);
            const descriptor = {
                id: identifier(value?.id),
                scope,
                productId: identifier(value?.productId),
                batchId: identifier(value?.batchId),
                quantity: integer(value?.quantity, 1)
            };
            const canonical = JSON.stringify(descriptor);
            return transact(database, ['metadata', 'grants'], 'readwrite', async transaction => {
                await requireInstallation(transaction, scope);
                if (await requestResult(transaction.objectStore('metadata').get('stock-budget-returns')))
                    fail('return_frozen', 'This installation has frozen stock budgets. The prototype sale writer cannot be used.');
                const grants = transaction.objectStore('grants');
                const existing = await requestResult(grants.get(descriptor.id));
                if (existing) {
                    if (existing.canonical !== canonical) {
                        fail('grant_conflict', 'An existing stock allocation cannot be replaced.');
                    }
                    return existing;
                }
                const grant = { ...descriptor, canonical, remaining: descriptor.quantity };
                grants.add(grant);
                return grant;
            });
        },

        async commitCashSale(value) {
            const request = normalizedSale(value);
            const canonical = JSON.stringify(request);
            let totalMinor = 0;
            const required = new Map();
            for (const line of request.lines) {
                totalMinor = integer(totalMinor + integer(line.quantity * line.unitPriceMinor));
                required.set(line.grantId, integer((required.get(line.grantId) || 0) + line.quantity, 1));
            }
            if (request.cashTenderedMinor < totalMinor) {
                fail('insufficient_payment', 'Cash tendered does not cover this sale.');
            }

            return transact(database, stores, 'readwrite', async transaction => {
                const installation = await requireInstallation(transaction, request.scope);
                if (await requestResult(transaction.objectStore('metadata').get('stock-budget-returns')))
                    fail('return_frozen', 'This installation has frozen stock budgets. The prototype sale writer cannot be used.');
                const sales = transaction.objectStore('sales');
                const existing = await requestResult(sales.get(request.operationId));
                if (existing) {
                    if (existing.canonical !== canonical) {
                        fail('operation_conflict', 'This operation identifier already belongs to another transaction.');
                    }
                    return existing;
                }

                const grants = transaction.objectStore('grants');
                const allocated = new Map();
                for (const [grantId, quantity] of required) {
                    const grant = await requestResult(grants.get(grantId));
                    if (!grant || !sameScope(grant.scope, request.scope) || grant.remaining < quantity) {
                        fail('insufficient_stock', 'The requested stock exceeds this till allocation.');
                    }
                    allocated.set(grantId, grant);
                }

                const sequence = integer(installation.lastSequence + 1, 1);
                const sale = {
                    id: request.operationId,
                    ...request,
                    canonical,
                    sequence,
                    totalMinor,
                    changeMinor: request.cashTenderedMinor - totalMinor,
                    status: 'locally_committed',
                    lines: request.lines.map(line => ({
                        ...line,
                        productId: allocated.get(line.grantId).productId,
                        batchId: allocated.get(line.grantId).batchId
                    }))
                };
                for (const [grantId, quantity] of required) {
                    const grant = allocated.get(grantId);
                    grants.put({ ...grant, remaining: grant.remaining - quantity });
                }
                transaction.objectStore('metadata').put({ ...installation, lastSequence: sequence });
                sales.add(sale);
                transaction.objectStore('outbox').add({
                    id: sale.id,
                    sequence,
                    schemaVersion: 1,
                    type: 'cash_sale',
                    status: 'pending_upload',
                    scope: request.scope,
                    payload: sale
                });
                return sale;
            });
        },

        async readGrant(id) {
            return transact(database, ['grants'], 'readonly',
                transaction => requestResult(transaction.objectStore('grants').get(identifier(id))));
        },

        async readSale(id) {
            return transact(database, ['sales'], 'readonly',
                transaction => requestResult(transaction.objectStore('sales').get(identifier(id))));
        },

        async readPendingOperations(limit = 100) {
            integer(limit, 1);
            if (limit > 100) {
                fail('invalid_request', 'Read at most one hundred pending operations at a time.');
            }
            return transact(database, ['outbox'], 'readonly',
                transaction => requestResult(transaction.objectStore('outbox').getAll(undefined, limit)));
        },

        async prepareEnrollment() {
            const existing = await transact(database, ['metadata'], 'readonly',
                transaction => requestResult(transaction.objectStore('metadata').get('pairing-identity')));
            if (existing) return existing;
            const keys = await crypto.subtle.generateKey({ name: 'ECDSA', namedCurve: 'P-256' }, false, ['sign', 'verify']);
            const identity = { key: 'pairing-identity', installationId: crypto.randomUUID(), privateKey: keys.privateKey,
                publicKey: btoa(String.fromCharCode(...new Uint8Array(await crypto.subtle.exportKey('spki', keys.publicKey)))) };
            return transact(database, ['metadata'], 'readwrite', async transaction => {
                const metadata = transaction.objectStore('metadata');
                const concurrent = await requestResult(metadata.get('pairing-identity'));
                if (concurrent) return concurrent;
                const installation = await requestResult(metadata.get('installation'));
                if (installation) fail('already_bound', 'This browser already has a till installation. Contact your administrator.');
                metadata.add(identity);
                return identity;
            });
        },

        async saveEnrollment(receipt) {
            const scope = scopeOf(receipt);
            return transact(database, ['metadata'], 'readwrite', async transaction => {
                const metadata = transaction.objectStore('metadata');
                const identity = await requestResult(metadata.get('pairing-identity'));
                if (!identity || identity.installationId !== scope.installationId)
                    fail('scope_mismatch', 'This registration does not belong to this browser installation.');
                const existing = await requestResult(metadata.get('installation'));
                if (existing && !sameScope(existing.scope, scope))
                    fail('scope_mismatch', 'This browser is already registered to a different till.');
                if (!existing) metadata.add({ key: 'installation', scope, lastSequence: 0 });
                metadata.put({ key: 'registration', receipt });
                return receipt;
            });
        },

        async readAuthorityContext() {
            return transact(database, ['metadata'], 'readonly', async transaction => {
                const metadata = transaction.objectStore('metadata');
                const registration = await requestResult(metadata.get('registration'));
                const identity = await requestResult(metadata.get('pairing-identity'));
                const cache = await requestResult(metadata.get('stock-authority'));
                if (!registration || !identity) fail('not_registered', 'Register this till before obtaining stock allocations.');
                await requireInstallation(transaction, scopeOf(registration.receipt));
                const returns = await requestResult(metadata.get('stock-budget-returns'));
                return { receipt: registration.receipt, identity, cache: cache ?? null, returns: returns?.windows ?? {} };
            });
        },

        async saveAuthorityCache(scope, expectedRevision, cache) {
            return transact(database, ['metadata'], 'readwrite', async transaction => {
                await requireInstallation(transaction, scopeOf(scope));
                const metadata = transaction.objectStore('metadata');
                const previous = await requestResult(metadata.get('stock-authority'));
                if ((previous?.revision ?? 0) !== expectedRevision)
                    fail('cache_changed', 'Allocation data changed in another window. Check it again.');
                metadata.put({ ...cache, key: 'stock-authority', revision: expectedRevision + 1 });
            });
        },

        async freezeBudgetReturn(scope, expectedRevision, windowId, candidateId, manifestHash, allocationIds) {
            scope = scopeOf(scope); windowId = identifier(windowId); candidateId = identifier(candidateId);
            if (!/^[0-9A-F]{64}$/.test(manifestHash) || !Array.isArray(allocationIds)
                || allocationIds.length < 1 || allocationIds.length > 5000)
                fail('invalid_request', 'A complete bounded allocation manifest is required.');
            allocationIds = allocationIds.map(identifier).sort();
            if (new Set(allocationIds).size !== allocationIds.length)
                fail('invalid_request', 'Allocation identifiers cannot repeat.');
            return transact(database, stores, 'readwrite', async transaction => {
                const installation = await requireInstallation(transaction, scope);
                const metadata = transaction.objectStore('metadata');
                const cache = await requestResult(metadata.get('stock-authority'));
                if (!cache || cache.revision !== expectedRevision)
                    fail('cache_changed', 'Allocation information changed. Refresh before preparing a return.');
                if (installation.lastSequence !== 0
                    || await requestResult(transaction.objectStore('grants').count()) !== 0
                    || await requestResult(transaction.objectStore('sales').count()) !== 0
                    || await requestResult(transaction.objectStore('outbox').count()) !== 0)
                    fail('local_activity', 'Local activity exists. This unused-budget return cannot reconcile sales or consumption.');
                const registry = await requestResult(metadata.get('stock-budget-returns')) ?? { key: 'stock-budget-returns', windows: {} };
                const previous = registry.windows[windowId];
                if (previous?.receipt) fail('already_returned', 'The server already confirmed this return.');
                if (!previous && Object.keys(registry.windows).length >= 5000)
                    fail('return_capacity', 'This installation reached its supported return-history capacity. Contact your administrator.');
                const frozen = previous?.manifestHash === manifestHash ? previous : {
                    windowId, returnId: candidateId, manifestHash, allocationCount: allocationIds.length,
                    allocationIds, handoff: null, receipt: null
                };
                metadata.put({ ...registry, windows: { ...registry.windows, [windowId]: frozen } });
                return frozen;
            });
        },

        async saveBudgetReturnHandoff(scope, windowId, returnId, handoff) {
            return transact(database, ['metadata'], 'readwrite', async transaction => {
                await requireInstallation(transaction, scopeOf(scope));
                const metadata = transaction.objectStore('metadata');
                const registry = await requestResult(metadata.get('stock-budget-returns'));
                const frozen = registry?.windows[identifier(windowId)];
                if (!frozen || frozen.returnId !== identifier(returnId) || frozen.receipt)
                    fail('cache_changed', 'The return changed. Check saved allocations before retrying.');
                if (typeof handoff !== 'string' || handoff.length > 6000)
                    fail('invalid_request', 'The return handoff exceeds the supported size.');
                metadata.put({ ...registry, windows: { ...registry.windows, [windowId]: { ...frozen, handoff } } });
            });
        },

        async saveBudgetReturnReceipt(scope, windowId, envelope) {
            return transact(database, ['metadata'], 'readwrite', async transaction => {
                await requireInstallation(transaction, scopeOf(scope));
                const metadata = transaction.objectStore('metadata');
                const registry = await requestResult(metadata.get('stock-budget-returns')) ?? { key: 'stock-budget-returns', windows: {} };
                const previous = registry.windows[identifier(windowId)] ?? { windowId };
                // The verified receipt is compact retained evidence, never permission to reopen the old window.
                metadata.put({ ...registry, windows: { ...registry.windows,
                    [windowId]: { windowId, returnId: previous.returnId, manifestHash: previous.manifestHash,
                        allocationCount: previous.allocationCount, handoff: null, receipt: envelope } } });
            });
        },

        async readReadiness() {
            const persistent = await persistentState();
            return transact(database, ['metadata', 'outbox'], 'readonly', async transaction => {
                const installation = await requestResult(transaction.objectStore('metadata').get('installation'));
                const pending = await requestResult(transaction.objectStore('outbox').count());
                const registration = await requestResult(transaction.objectStore('metadata').get('registration'));
                return {
                    storageAvailable: true,
                    persistentStorage: persistent,
                    enrolled: Boolean(installation),
                    registered: Boolean(registration),
                    branchName: registration?.receipt?.branchName ?? null,
                    deviceName: registration?.receipt?.deviceName ?? null,
                    pendingOperations: pending,
                    networkAvailable: navigator.onLine
                };
            });
        }
    };
}

async function persistentState() {
    return Boolean(navigator.storage?.persisted && await navigator.storage.persisted());
}

export async function readReadiness() {
    const store = await openTillStore();
    try {
        return await store.readReadiness();
    } finally {
        store.close();
    }
}

export async function requestPersistence() {
    if (navigator.storage?.persist) {
        await navigator.storage.persist();
    }
    return readReadiness();
}
