import { openTillStore, TillStorageError } from './till-store.js';

const guid = /^[0-9a-f]{8}-[0-9a-f]{4}-[0-9a-f]{4}-[0-9a-f]{4}-[0-9a-f]{12}$/i;

export async function pairTill(code) {
    const parts = typeof code === 'string' ? code.trim().split('.') : [];
    if (parts.length !== 3 || !guid.test(parts[0]) || !guid.test(parts[1]) || !/^[A-Fa-f0-9]{64}$/.test(parts[2]))
        throw new TillStorageError('invalid_code', 'Enter the complete pairing code from your administrator.');
    if (!navigator.onLine) throw new TillStorageError('offline', 'Connect to the internet to register this till.');
    const [tenantId, deviceId, token] = [parts[0].toLowerCase(), parts[1].toLowerCase(), parts[2]];
    const store = await openTillStore();
    try {
        const identity = await store.prepareEnrollment();
        const message = `llanpharm-enrollment-v1\n${tenantId}\n${deviceId}\n${identity.installationId}\n${token}`;
        const signature = btoa(String.fromCharCode(...new Uint8Array(await crypto.subtle.sign(
            { name: 'ECDSA', hash: 'SHA-256' }, identity.privateKey, new TextEncoder().encode(message)))));
        // Same-origin routing is deployment-owned; the user never supplies a destination for this secret.
        const response = await fetch('/api/v1/operations/pairing', {
            method: 'POST', cache: 'no-store', credentials: 'omit', redirect: 'error',
            headers: { 'Content-Type': 'application/json', 'X-Tenant-Id': tenantId },
            body: JSON.stringify({ deviceId, installationId: identity.installationId, token, publicKey: identity.publicKey, signature }),
            signal: AbortSignal.timeout(20000)
        });
        if (!response.ok) throw new TillStorageError('pairing_failed', 'Pairing could not be completed. Check the code with your administrator and retry.');
        const result = await response.json();
        const receipt = result?.data;
        if (!result.isSuccess || !receipt || receipt.tenantId !== tenantId || receipt.deviceId !== deviceId
            || receipt.installationId !== identity.installationId || !guid.test(receipt.branchId)
            || typeof receipt.branchName !== 'string' || typeof receipt.deviceName !== 'string')
            throw new TillStorageError('invalid_receipt', 'The registration response could not be verified. Contact your administrator.');
        await store.saveEnrollment(receipt);
        return await store.readReadiness();
    } catch (error) {
        if (error instanceof TillStorageError) throw error;
        throw new TillStorageError('pairing_unavailable', 'Registration could not finish. Keep this browser profile and retry the same code when connected.');
    } finally {
        store.close();
    }
}
