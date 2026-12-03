function compare(left, right) {
    return left < right ? -1 : left > right ? 1 : 0;
}

export function validInventoryTerms(payload) {
    if (payload.policyVersion === 'inventory-12h-v1')
        return typeof payload.expiryDate === 'string' && payload.supplyIncrement == null;
    const multiple = payload.supplyIncrement;
    return payload.policyVersion === 'inventory-12h-v2' && Number.isSafeInteger(multiple)
        && multiple >= 1 && multiple <= 1000000000 && payload.quantity % multiple === 0
        && (payload.expiryDate == null || typeof payload.expiryDate === 'string');
}

export function usableGrant(grant, now) {
    return !grant.recalledAt && (grant.effectiveState ?? grant.state) === 'Issued'
        && grant.remaining > 0 && now >= Date.parse(grant.payload.issuedAt) && now < Date.parse(grant.payload.expiresAt);
}

export function selectFefo(grants, productId, requested, now) {
    const available = grants.filter(grant => grant.payload.productId === productId && usableGrant(grant, now))
        .sort((left, right) => compare(left.payload.expiryDate == null, right.payload.expiryDate == null)
            || compare(left.payload.expiryDate, right.payload.expiryDate) || compare(left.id, right.id));
    const lines = [];
    let remaining = requested;

    for (const grant of available) {
        if (remaining === 0 || lines.length === 20) break;
        const multiple = grant.payload.supplyIncrement ?? 1;
        const quantity = Math.floor(Math.min(remaining, grant.remaining) / multiple) * multiple;
        if (quantity === 0) continue;
        lines.push({ grantId: grant.id, quantity });
        remaining -= quantity;
    }

    return remaining === 0 ? lines : null;
}
