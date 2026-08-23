export const SLOT_COUNT = 10;

function clean(value) {
    return typeof value === 'string' ? value.trim() : '';
}

export function normalizeDescriptor(value = {}) {
    return {
        appId: clean(value.appId),
        wmClass: clean(value.wmClass),
        role: clean(value.role),
        title: clean(value.title),
    };
}

export function descriptorKey(value) {
    const descriptor = normalizeDescriptor(value);
    return [
        descriptor.appId,
        descriptor.wmClass,
        descriptor.role,
        descriptor.title,
    ].join('\u241f');
}

export function normalizeBindings(rawBindings, slotCount = SLOT_COUNT) {
    const bindings = Array.isArray(rawBindings) ? rawBindings : [];
    return Array.from({length: slotCount}, (_, index) => {
        const binding = bindings[index];
        if (!binding || typeof binding !== 'object')
            return null;

        const normalized = normalizeDescriptor(binding);
        return normalized.appId || normalized.wmClass ? normalized : null;
    });
}

export function matchScore(bindingValue, windowValue) {
    const binding = normalizeDescriptor(bindingValue);
    const window = normalizeDescriptor(windowValue);

    if (binding.appId && binding.appId !== window.appId)
        return -1;
    if (!binding.appId && binding.wmClass && binding.wmClass !== window.wmClass)
        return -1;

    let score = binding.appId ? 100 : 50;
    if (binding.wmClass && binding.wmClass === window.wmClass)
        score += 30;
    if (binding.role && binding.role === window.role)
        score += 60;
    if (binding.title && binding.title === window.title)
        score += 80;

    return score;
}

function bestUnusedMatch(binding, descriptors, used) {
    let bestIndex = -1;
    let bestScore = -1;

    descriptors.forEach((descriptor, index) => {
        if (used.has(index))
            return;

        const score = matchScore(binding, descriptor);
        if (score > bestScore) {
            bestScore = score;
            bestIndex = index;
        }
    });

    return bestIndex;
}

export function resolveSlots(
    descriptorValues,
    rawBindings,
    {slotCount = SLOT_COUNT, autoAssign = true} = {}
) {
    const descriptors = descriptorValues.map(normalizeDescriptor);
    const bindings = normalizeBindings(rawBindings, slotCount);
    const used = new Set();
    let changed = false;

    const entries = bindings.map((binding, slot) => {
        if (!binding)
            return {slot, binding: null, descriptor: null, descriptorIndex: -1};

        const descriptorIndex = bestUnusedMatch(binding, descriptors, used);
        if (descriptorIndex >= 0)
            used.add(descriptorIndex);

        return {
            slot,
            binding,
            descriptor: descriptorIndex >= 0 ? descriptors[descriptorIndex] : null,
            descriptorIndex,
        };
    });

    if (autoAssign) {
        descriptors.forEach((descriptor, descriptorIndex) => {
            if (used.has(descriptorIndex))
                return;

            const emptyEntry = entries.find(entry => entry.binding === null);
            if (!emptyEntry)
                return;

            emptyEntry.binding = descriptor;
            emptyEntry.descriptor = descriptor;
            emptyEntry.descriptorIndex = descriptorIndex;
            bindings[emptyEntry.slot] = descriptor;
            used.add(descriptorIndex);
            changed = true;
        });
    }

    descriptors.forEach((descriptor, descriptorIndex) => {
        if (!used.has(descriptorIndex)) {
            entries.push({
                slot: entries.length,
                binding: null,
                descriptor,
                descriptorIndex,
            });
        }
    });

    return {entries, bindings, changed};
}

export function swapEntries(entries, firstIndex, secondIndex) {
    if (firstIndex === secondIndex)
        return entries.slice();
    if (firstIndex < 0 || secondIndex < 0 ||
        firstIndex >= entries.length || secondIndex >= entries.length)
        return entries.slice();

    const result = entries.slice();
    [result[firstIndex], result[secondIndex]] =
        [result[secondIndex], result[firstIndex]];
    return result;
}

export function bindingsFromEntries(entries, slotCount = SLOT_COUNT) {
    return Array.from({length: slotCount}, (_, slot) => {
        const entry = entries[slot];
        return entry?.descriptor ?? entry?.binding ?? null;
    }).map(binding => binding ? normalizeDescriptor(binding) : null);
}
