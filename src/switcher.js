import Clutter from 'gi://Clutter';
import GObject from 'gi://GObject';
import Meta from 'gi://Meta';
import Shell from 'gi://Shell';
import St from 'gi://St';

import * as DND from 'resource:///org/gnome/shell/ui/dnd.js';
import * as Main from 'resource:///org/gnome/shell/ui/main.js';
import * as SwitcherPopup from 'resource:///org/gnome/shell/ui/switcherPopup.js';

import {SLOT_COUNT, swapEntries} from './slotModel.js';
import {SlotStore} from './slotStore.js';

const PREVIEW_SIZE = 120;
const APP_ICON_SIZE = 40;

const NUMBER_KEYS = new Map([
    [Clutter.KEY_1, 0],
    [Clutter.KEY_2, 1],
    [Clutter.KEY_3, 2],
    [Clutter.KEY_4, 3],
    [Clutter.KEY_5, 4],
    [Clutter.KEY_6, 5],
    [Clutter.KEY_7, 6],
    [Clutter.KEY_8, 7],
    [Clutter.KEY_9, 8],
    [Clutter.KEY_0, 9],
    [Clutter.KEY_KP_1, 0],
    [Clutter.KEY_KP_2, 1],
    [Clutter.KEY_KP_3, 2],
    [Clutter.KEY_KP_4, 3],
    [Clutter.KEY_KP_5, 4],
    [Clutter.KEY_KP_6, 5],
    [Clutter.KEY_KP_7, 6],
    [Clutter.KEY_KP_8, 7],
    [Clutter.KEY_KP_9, 8],
    [Clutter.KEY_KP_0, 9],
]);

function slotLabel(index) {
    if (index >= SLOT_COUNT)
        return '';
    return index === SLOT_COUNT - 1 ? '0' : `${index + 1}`;
}

function createClone(window, size) {
    const actor = window?.get_compositor_private?.();
    if (!actor)
        return null;

    const [width, height] = actor.get_size();
    const scale = Math.min(1, size / width, size / height);
    return new Clutter.Clone({
        source: actor,
        width: Math.max(1, width * scale),
        height: Math.max(1, height * scale),
        x_align: Clutter.ActorAlign.CENTER,
        y_align: Clutter.ActorAlign.CENTER,
        x_expand: true,
        y_expand: true,
    });
}

const SlotIcon = GObject.registerClass(
class SlotIcon extends St.BoxLayout {
    _init(entry, index, settings) {
        super._init({
            style_class: entry.window ? 'uat-slot' : 'uat-slot uat-slot-empty',
            reactive: true,
        });

        if (this.orientation !== undefined)
            this.orientation = Clutter.Orientation.VERTICAL;
        else
            this.vertical = true;

        this.entry = entry;
        this.window = entry.window;
        this._settings = settings;
        this._preview = new St.Widget({
            style_class: 'uat-slot-preview',
            layout_manager: new Clutter.BinLayout(),
        });
        this._preview.set_size(PREVIEW_SIZE, PREVIEW_SIZE);
        this.add_child(this._preview);

        this._buildPreview();

        this.label = new St.Label({
            style_class: 'uat-window-title',
            text: this.window?.get_title?.() ??
                (entry.binding ? entry.binding.appId : 'Empty slot'),
            x_align: Clutter.ActorAlign.CENTER,
        });
        this.add_child(this.label);
        this.updateSlot(index);
    }

    _buildPreview() {
        if (!this.window) {
            this._preview.add_child(new St.Icon({
                style_class: 'uat-empty-icon',
                icon_name: this.entry.binding
                    ? 'view-pin-symbolic'
                    : 'list-add-symbolic',
                icon_size: 32,
                x_align: Clutter.ActorAlign.CENTER,
                y_align: Clutter.ActorAlign.CENTER,
                x_expand: true,
                y_expand: true,
            }));
            return;
        }

        const tracker = Shell.WindowTracker.get_default();
        const app = tracker.get_window_app(this.window);
        const showPreviews = this._settings.get_boolean('show-window-previews');
        const clone = showPreviews ? createClone(this.window, PREVIEW_SIZE) : null;

        if (clone)
            this._preview.add_child(clone);

        if (app) {
            const appIcon = app.create_icon_texture(
                clone ? APP_ICON_SIZE : Math.round(PREVIEW_SIZE * 0.65)
            );
            appIcon.x_expand = appIcon.y_expand = true;
            appIcon.x_align = clone
                ? Clutter.ActorAlign.END
                : Clutter.ActorAlign.CENTER;
            appIcon.y_align = clone
                ? Clutter.ActorAlign.END
                : Clutter.ActorAlign.CENTER;
            this._preview.add_child(appIcon);
        }

        if (!clone && !app) {
            this._preview.add_child(new St.Icon({
                icon_name: 'application-x-executable-symbolic',
                icon_size: 64,
                x_expand: true,
                y_expand: true,
                x_align: Clutter.ActorAlign.CENTER,
                y_align: Clutter.ActorAlign.CENTER,
            }));
        }
    }

    updateSlot(index) {
        this._slotIndex = index;
        this._slotBadge?.destroy();
        this._slotBadge = null;

        const label = slotLabel(index);
        if (!label)
            return;

        this._slotBadge = new St.Label({
            style_class: 'uat-slot-badge',
            text: label,
            x_expand: true,
            y_expand: true,
            x_align: Clutter.ActorAlign.START,
            y_align: Clutter.ActorAlign.START,
        });
        this._preview.add_child(this._slotBadge);
    }
});

const SlotSwitcherList = GObject.registerClass(
class SlotSwitcherList extends SwitcherPopup.SwitcherList {
    _init(entries, settings, store, popup) {
        super._init(true);
        this.entries = entries;
        this.icons = [];
        this._settings = settings;
        this._store = store;
        this._popup = popup;
        this._pendingActorSync = null;

        entries.forEach((entry, index) => this._addEntry(entry, index));
        this.connect('destroy', this._onDestroy.bind(this));
    }

    _addEntry(entry, index) {
        const icon = new SlotIcon(entry, index, this._settings);
        const button = this.addItem(icon, icon.label);
        button._uatIndex = index;
        button._delegate = button;
        this.icons.push(icon);

        if (entry.window) {
            entry.window.connectObject(
                'unmanaged', () => this._popup.fadeAndDestroy(), this);
        }

        if (!entry.window || !this._settings.get_boolean('enable-drag-and-drop'))
            return;

        button._uatDraggable = DND.makeDraggable(button, {
            restoreOnSuccess: true,
        });
        button._uatDraggable.connect('drag-begin', () => {
            button.add_style_pseudo_class('uat-dragging');
        });
        button._uatDraggable.connect('drag-end', () => {
            button.remove_style_pseudo_class('uat-dragging');
            if (this._pendingActorSync !== null) {
                const selectedIndex = this._pendingActorSync;
                this._pendingActorSync = null;
                this._syncActorOrder(selectedIndex);
            }
        });
    }

    enableDropTargets() {
        this._items.forEach(button => {
            button.handleDragOver = source => {
                return source?._uatIndex >= 0
                    ? DND.DragMotionResult.MOVE_DROP
                    : DND.DragMotionResult.CONTINUE;
            };
            button.acceptDrop = source => {
                const from = source?._uatIndex ?? -1;
                const to = button._uatIndex;
                if (from < 0 || from === to)
                    return false;

                this.swap(from, to, true);
                return true;
            };
        });
    }

    swap(firstIndex, secondIndex, deferActorSync = false) {
        this.entries = swapEntries(this.entries, firstIndex, secondIndex);
        [this.icons[firstIndex], this.icons[secondIndex]] =
            [this.icons[secondIndex], this.icons[firstIndex]];
        [this._items[firstIndex], this._items[secondIndex]] =
            [this._items[secondIndex], this._items[firstIndex]];

        this._items.forEach((button, index) => {
            button._uatIndex = index;
            button.get_child().updateSlot(index);
        });

        this._store.persistEntries(this.entries);

        if (deferActorSync)
            this._pendingActorSync = secondIndex;
        else
            this._syncActorOrder(secondIndex);
    }

    _syncActorOrder(selectedIndex) {
        this._items.forEach((button, index) => {
            if (button.get_parent() === this._list)
                this._list.set_child_at_index(button, index);
        });
        this._popup.selectIndex(selectedIndex);
    }

    _onDestroy() {
        this.entries.forEach(entry => entry.window?.disconnectObject(this));
    }
});

export const SlotSwitcherPopup = GObject.registerClass(
class SlotSwitcherPopup extends SwitcherPopup.SwitcherPopup {
    _init(settings) {
        super._init();
        this._settings = settings;
        this._store = new SlotStore(settings);

        const windows = this._getWindowList();
        this._entries = this._store.resolve(windows);
        this._switcherList = new SlotSwitcherList(
            this._entries,
            settings,
            this._store,
            this
        );
        this._items = this._switcherList.icons;
        this._switcherList.enableDropTargets();
    }

    show(backward, binding, mask) {
        if (!this._entries.some(entry => entry.window))
            return false;
        return super.show(backward, binding, mask);
    }

    _getWindowList() {
        const workspace = this._settings.get_boolean('current-workspace-only')
            ? global.workspace_manager.get_active_workspace()
            : null;
        const windows = global.display.get_tab_list(
            Meta.TabList.NORMAL_ALL,
            workspace
        );

        return windows
            .map(window => window.is_attached_dialog()
                ? window.get_transient_for()
                : window)
            .filter((window, index, list) =>
                !window.skip_taskbar && list.indexOf(window) === index);
    }

    _initialSelection(backward) {
        const focused = global.display.focus_window;
        const focusedIndex = this._entries.findIndex(
            entry => entry.window === focused);
        const start = focusedIndex >= 0
            ? focusedIndex
            : (backward ? 0 : this._entries.length - 1);
        this._select(this._nextOccupied(start, backward ? -1 : 1));
    }

    _nextOccupied(startIndex, direction) {
        for (let offset = 1; offset <= this._entries.length; offset++) {
            const index = SwitcherPopup.mod(
                startIndex + direction * offset,
                this._entries.length
            );
            if (this._entries[index]?.window)
                return index;
        }
        return Math.max(0, startIndex);
    }

    _keyPressHandler(keysym, action) {
        const rtl = Clutter.get_default_text_direction() ===
            Clutter.TextDirection.RTL;

        if (action === Meta.KeyBindingAction.SWITCH_WINDOWS) {
            this._select(this._nextOccupied(this._selectedIndex, 1));
        } else if (action === Meta.KeyBindingAction.SWITCH_WINDOWS_BACKWARD) {
            this._select(this._nextOccupied(this._selectedIndex, -1));
        } else if (keysym === Clutter.KEY_Left) {
            this._select(this._nextOccupied(
                this._selectedIndex,
                rtl ? 1 : -1
            ));
        } else if (keysym === Clutter.KEY_Right) {
            this._select(this._nextOccupied(
                this._selectedIndex,
                rtl ? -1 : 1
            ));
        } else if (keysym === Clutter.KEY_w || keysym === Clutter.KEY_W ||
                   keysym === Clutter.KEY_F4) {
            this._entries[this._selectedIndex]?.window?.delete(
                global.get_current_time()
            );
        } else {
            return Clutter.EVENT_PROPAGATE;
        }

        return Clutter.EVENT_STOP;
    }

    vfunc_key_press_event(event) {
        const slot = NUMBER_KEYS.get(event.get_key_symbol());
        if (slot !== undefined) {
            const state = event.get_state();
            if (state & Clutter.ModifierType.CONTROL_MASK)
                this._assignSelectedToSlot(slot);
            else
                this._activateIndex(slot, event.get_time());

            this._showImmediately();
            return Clutter.EVENT_STOP;
        }

        return super.vfunc_key_press_event(event);
    }

    _assignSelectedToSlot(slot) {
        const selected = this._entries[this._selectedIndex];
        if (!selected?.window || slot >= SLOT_COUNT)
            return;

        this._switcherList.swap(this._selectedIndex, slot);
        this._entries = this._switcherList.entries;
    }

    _activateIndex(index, timestamp) {
        const window = this._entries[index]?.window;
        if (!window)
            return;

        this._select(index);
        Main.activateWindow(window, timestamp);
        this.fadeAndDestroy();
    }

    selectIndex(index) {
        this._entries = this._switcherList.entries;
        this._select(index);
    }

    _finish(timestamp) {
        const window = this._entries[this._selectedIndex]?.window;
        if (window)
            Main.activateWindow(window, timestamp);
        super._finish(timestamp);
    }
});
