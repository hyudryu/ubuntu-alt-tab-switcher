namespace UbuntuAltTabSwitcher.Core;

public static class SlotResolver
{
    public const int SlotCount = 10;

    public static int MatchScore(SlotDescriptor bindingValue, SlotDescriptor windowValue)
    {
        var binding = SlotDescriptor.Normalize(bindingValue);
        var window = SlotDescriptor.Normalize(windowValue);

        if (!string.IsNullOrEmpty(binding.ExecutablePath) &&
            !EqualsIgnoreCase(binding.ExecutablePath, window.ExecutablePath))
        {
            return -1;
        }

        if (string.IsNullOrEmpty(binding.ExecutablePath) &&
            !string.IsNullOrEmpty(binding.ProcessName) &&
            !EqualsIgnoreCase(binding.ProcessName, window.ProcessName))
        {
            return -1;
        }

        if (string.IsNullOrEmpty(binding.ExecutablePath) &&
            string.IsNullOrEmpty(binding.ProcessName) &&
            !string.IsNullOrEmpty(binding.WindowClass) &&
            !EqualsIgnoreCase(binding.WindowClass, window.WindowClass))
        {
            return -1;
        }

        var score = !string.IsNullOrEmpty(binding.ExecutablePath)
            ? 100
            : !string.IsNullOrEmpty(binding.ProcessName) ? 70 : 40;

        if (!string.IsNullOrEmpty(binding.WindowClass) &&
            EqualsIgnoreCase(binding.WindowClass, window.WindowClass))
        {
            score += 30;
        }

        if (!string.IsNullOrEmpty(binding.Title) &&
            string.Equals(binding.Title, window.Title, StringComparison.Ordinal))
        {
            score += 80;
        }

        return score;
    }

    public static SlotResolution Resolve(
        IReadOnlyList<SlotDescriptor> descriptorValues,
        IReadOnlyList<SlotDescriptor?>? rawBindings,
        bool autoAssign = true,
        int slotCount = SlotCount)
    {
        var descriptors = descriptorValues.Select(SlotDescriptor.Normalize).ToList();
        var bindings = NormalizeBindings(rawBindings, slotCount).ToList();
        var used = new HashSet<int>();
        var entries = new List<ResolvedSlot>(slotCount + descriptors.Count);
        var changed = false;

        for (var slot = 0; slot < slotCount; slot++)
        {
            var binding = bindings[slot];
            if (binding is null)
            {
                entries.Add(new ResolvedSlot(slot, null, null, -1));
                continue;
            }

            var descriptorIndex = BestUnusedMatch(binding, descriptors, used);
            if (descriptorIndex >= 0)
                used.Add(descriptorIndex);

            entries.Add(new ResolvedSlot(
                slot,
                binding,
                descriptorIndex >= 0 ? descriptors[descriptorIndex] : null,
                descriptorIndex));
        }

        if (autoAssign)
        {
            for (var descriptorIndex = 0; descriptorIndex < descriptors.Count; descriptorIndex++)
            {
                if (used.Contains(descriptorIndex))
                    continue;

                var emptyIndex = entries.FindIndex(entry => entry.Binding is null);
                if (emptyIndex < 0)
                    break;

                var descriptor = descriptors[descriptorIndex];
                entries[emptyIndex] = new ResolvedSlot(
                    emptyIndex, descriptor, descriptor, descriptorIndex);
                bindings[emptyIndex] = descriptor;
                used.Add(descriptorIndex);
                changed = true;
            }
        }

        for (var descriptorIndex = 0; descriptorIndex < descriptors.Count; descriptorIndex++)
        {
            if (!used.Contains(descriptorIndex))
            {
                entries.Add(new ResolvedSlot(
                    entries.Count, null, descriptors[descriptorIndex], descriptorIndex));
            }
        }

        return new SlotResolution(entries, bindings, changed);
    }

    public static IReadOnlyList<SlotDescriptor?> NormalizeBindings(
        IReadOnlyList<SlotDescriptor?>? rawBindings,
        int slotCount = SlotCount)
    {
        var bindings = new SlotDescriptor?[slotCount];
        for (var index = 0; index < slotCount; index++)
        {
            var binding = rawBindings is not null && index < rawBindings.Count
                ? rawBindings[index]
                : null;
            if (binding is null)
                continue;

            var normalized = SlotDescriptor.Normalize(binding);
            bindings[index] = normalized.HasStableIdentity ? normalized : null;
        }

        return bindings;
    }

    public static IReadOnlyList<SlotDescriptor?> BindingsFromEntries(
        IReadOnlyList<ResolvedSlot> entries,
        int slotCount = SlotCount)
    {
        var bindings = new SlotDescriptor?[slotCount];
        for (var index = 0; index < slotCount; index++)
        {
            if (index >= entries.Count)
                continue;

            bindings[index] = entries[index].Descriptor ?? entries[index].Binding;
        }

        return NormalizeBindings(bindings, slotCount);
    }

    public static IReadOnlyList<ResolvedSlot> Swap(
        IReadOnlyList<ResolvedSlot> entries,
        int firstIndex,
        int secondIndex)
    {
        var result = entries.ToList();
        if (firstIndex < 0 || secondIndex < 0 ||
            firstIndex >= result.Count || secondIndex >= result.Count ||
            firstIndex == secondIndex)
        {
            return result;
        }

        (result[firstIndex], result[secondIndex]) =
            (result[secondIndex], result[firstIndex]);
        return result;
    }

    private static int BestUnusedMatch(
        SlotDescriptor binding,
        IReadOnlyList<SlotDescriptor> descriptors,
        IReadOnlySet<int> used)
    {
        var bestIndex = -1;
        var bestScore = -1;
        for (var index = 0; index < descriptors.Count; index++)
        {
            if (used.Contains(index))
                continue;

            var score = MatchScore(binding, descriptors[index]);
            if (score > bestScore)
            {
                bestScore = score;
                bestIndex = index;
            }
        }

        return bestIndex;
    }

    private static bool EqualsIgnoreCase(string left, string right) =>
        string.Equals(left, right, StringComparison.OrdinalIgnoreCase);
}
