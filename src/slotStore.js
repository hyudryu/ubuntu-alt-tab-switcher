import Shell from 'gi://Shell';

import {
    bindingsFromEntries,
    normalizeBindings,
    resolveSlots,
    SLOT_COUNT,
} from './slotModel.js';

export class SlotStore {
    constructor(settings) {
        this._settings = settings;
        this._tracker = Shell.WindowTracker.get_default();
    }

    describeWindow(window) {
        const app = this._tracker.get_window_app(window);
        return {
            appId: app?.get_id() ?? '',
            wmClass: window.get_wm_class_instance?.() ??
                window.get_wm_class?.() ?? '',
            role: window.get_role?.() ?? '',
            title: window.get_title?.() ?? '',
        };
    }

    getBindings() {
        try {
            return normalizeBindings(
                JSON.parse(this._settings.get_string('slot-bindings')),
                SLOT_COUNT
            );
        } catch (error) {
            console.warn(`Ubuntu Alt-Tab Switcher: invalid slot data: ${error}`);
            return normalizeBindings([], SLOT_COUNT);
        }
    }

    setBindings(bindings) {
        this._settings.set_string('slot-bindings', JSON.stringify(bindings));
    }

    resolve(windows) {
        const orderedWindows = windows.slice().sort(
            (a, b) => a.get_stable_sequence() - b.get_stable_sequence()
        );
        const descriptors = orderedWindows.map(window => this.describeWindow(window));
        const result = resolveSlots(descriptors, this.getBindings(), {
            autoAssign: this._settings.get_boolean('auto-assign-slots'),
        });

        if (result.changed)
            this.setBindings(result.bindings);

        return result.entries.map(entry => ({
            ...entry,
            window: entry.descriptorIndex >= 0
                ? orderedWindows[entry.descriptorIndex]
                : null,
        }));
    }

    persistEntries(entries) {
        this.setBindings(bindingsFromEntries(entries, SLOT_COUNT));
    }

    clear() {
        this.setBindings(normalizeBindings([], SLOT_COUNT));
    }
}
