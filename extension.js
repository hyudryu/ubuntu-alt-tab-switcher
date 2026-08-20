import Shell from 'gi://Shell';

import * as Main from 'resource:///org/gnome/shell/ui/main.js';
import {Extension} from 'resource:///org/gnome/shell/extensions/extension.js';

import {SlotSwitcherPopup} from './src/switcher.js';

const KEYBINDINGS = [
    'switch-windows',
    'switch-windows-backward',
];

export default class UbuntuAltTabSwitcherExtension extends Extension {
    enable() {
        this._settings = this.getSettings();
        this._startSwitcherHandler = this._startSwitcher.bind(this);

        for (const name of KEYBINDINGS) {
            Main.wm.setCustomKeybindingHandler(
                name,
                Shell.ActionMode.NORMAL,
                this._startSwitcherHandler
            );
        }
    }

    disable() {
        for (const name of KEYBINDINGS) {
            Main.wm.setCustomKeybindingHandler(
                name,
                Shell.ActionMode.NORMAL,
                Main.wm._startSwitcher.bind(Main.wm)
            );
        }

        this._settings = null;
        this._startSwitcherHandler = null;
    }

    _startSwitcher(_display, _window, binding) {
        if (Main.wm._workspaceSwitcherPopup)
            Main.wm._workspaceSwitcherPopup.destroy();

        const popup = new SlotSwitcherPopup(this._settings);
        const shown = popup.show(
            binding.is_reversed(),
            binding.get_name(),
            binding.get_mask()
        );

        if (!shown)
            popup.destroy();
    }
}
