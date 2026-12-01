function compare(left, right) {
    return left < right ? -1 : left > right ? 1 : 0;
}

export function usableGrant(grant, now) {
    return !grant.recalledAt && (grant.effectiveState ?? grant.state) === 'Issued'
        && grant.remaining > 0 && now >= Date.parse(grant.payload.issuedAt) && now < Date.parse(grant.payload.expiresAt);
}

export function selectFefo(grants, productId, requested, now) {
    const available = grants.filter(grant => grant.payload.productId === productId && usableGrant(grant, now))
        .sort((left, right) => compare(left.payload.expiryDate, right.payload.expiryDate) || compare(left.id, right.id));
    const lines = [];
    let remaining = requested;

    for (const grant of available) {
        if (remaining === 0 || lines.length === 20) break;
        const quantity = Math.min(remaining, grant.remaining);
        lines.push({ grantId: grant.id, quantity });
        remaining -= quantity;
    }

    return remaining === 0 ? lines : null;
}
