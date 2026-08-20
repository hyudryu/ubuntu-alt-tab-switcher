import Adw from 'gi://Adw';
import Gio from 'gi://Gio';
import Gtk from 'gi://Gtk';

import {ExtensionPreferences} from 'resource:///org/gnome/Shell/Extensions/js/extensions/prefs.js';

function bindSwitch(settings, key, row) {
    settings.bind(key, row, 'active', Gio.SettingsBindFlags.DEFAULT);
}

export default class UbuntuAltTabSwitcherPreferences extends ExtensionPreferences {
    fillPreferencesWindow(window) {
        const settings = this.getSettings();
        const page = new Adw.PreferencesPage({
            title: 'Switcher',
            icon_name: 'preferences-system-windows-symbolic',
        });
        const behavior = new Adw.PreferencesGroup({title: 'Behavior'});

        const autoAssign = new Adw.SwitchRow({
            title: 'Automatically assign new windows',
            subtitle: 'Put new windows into the first unreserved numbered slot',
        });
        bindSwitch(settings, 'auto-assign-slots', autoAssign);
        behavior.add(autoAssign);

        const currentWorkspace = new Adw.SwitchRow({
            title: 'Current workspace only',
            subtitle: 'Hide windows from other workspaces',
        });
        bindSwitch(settings, 'current-workspace-only', currentWorkspace);
        behavior.add(currentWorkspace);

        const previews = new Adw.SwitchRow({
            title: 'Show live window previews',
            subtitle: 'Use application icons when disabled',
        });
        bindSwitch(settings, 'show-window-previews', previews);
        behavior.add(previews);

        const dragDrop = new Adw.SwitchRow({
            title: 'Enable drag and drop',
            subtitle: 'Drag a window onto another slot to swap positions',
        });
        bindSwitch(settings, 'enable-drag-and-drop', dragDrop);
        behavior.add(dragDrop);

        page.add(behavior);

        const shortcuts = new Adw.PreferencesGroup({title: 'While Alt-Tab is open'});
        shortcuts.add(new Adw.ActionRow({
            title: '1 2 3 4 5 6 7 8 9 0',
            subtitle: 'Activate the corresponding fixed slot',
        }));
        shortcuts.add(new Adw.ActionRow({
            title: 'Ctrl + number',
            subtitle: 'Assign the selected window to that slot',
        }));
        shortcuts.add(new Adw.ActionRow({
            title: 'Drag and drop',
            subtitle: 'Swap two slots and save the new arrangement',
        }));
        page.add(shortcuts);

        const storage = new Adw.PreferencesGroup({title: 'Saved arrangement'});
        const reset = new Adw.ActionRow({
            title: 'Reset all numbered slots',
            subtitle: 'New windows will be assigned again the next time Alt-Tab opens',
        });
        const resetButton = new Gtk.Button({
            label: 'Reset',
            valign: Gtk.Align.CENTER,
        });
        resetButton.add_css_class('destructive-action');
        resetButton.connect('clicked', () => settings.set_string('slot-bindings', '[]'));
        reset.add_suffix(resetButton);
        storage.add(reset);
        page.add(storage);

        window.add(page);
    }
}
