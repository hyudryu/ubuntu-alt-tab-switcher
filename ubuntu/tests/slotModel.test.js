import assert from 'node:assert/strict';
import test from 'node:test';

import {
    bindingsFromEntries,
    descriptorKey,
    matchScore,
    normalizeBindings,
    resolveSlots,
    swapEntries,
} from '../src/slotModel.js';

const terminal = {
    appId: 'org.gnome.Terminal.desktop',
    wmClass: 'gnome-terminal-server',
    role: '',
    title: 'Terminal',
};
const browser = {
    appId: 'google-chrome.desktop',
    wmClass: 'google-chrome',
    role: 'browser',
    title: 'GitHub',
};

test('normalizes malformed and short binding arrays', () => {
    const result = normalizeBindings([terminal, 'bad'], 3);
    assert.equal(result.length, 3);
    assert.deepEqual(result[0], terminal);
    assert.equal(result[1], null);
    assert.equal(result[2], null);
});

test('prefers an exact title and role match for duplicate applications', () => {
    const docs = {...browser, role: 'docs', title: 'Documentation'};
    const mail = {...browser, role: 'mail', title: 'Inbox'};
    assert.ok(matchScore(docs, docs) > matchScore(docs, mail));
});

test('restores windows to persistent slots independent of input order', () => {
    const result = resolveSlots([browser, terminal], [terminal, browser], {
        slotCount: 3,
        autoAssign: false,
    });
    assert.equal(result.entries[0].descriptorIndex, 1);
    assert.equal(result.entries[1].descriptorIndex, 0);
    assert.equal(result.entries[2].descriptor, null);
});

test('keeps a reserved slot empty when its window is closed', () => {
    const result = resolveSlots([browser], [terminal, browser], {
        slotCount: 3,
        autoAssign: true,
    });
    assert.equal(result.entries[0].binding.appId, terminal.appId);
    assert.equal(result.entries[0].descriptor, null);
    assert.equal(result.entries[1].descriptor.appId, browser.appId);
});

test('auto assigns unbound windows without taking reserved slots', () => {
    const editor = {
        appId: 'code.desktop',
        wmClass: 'Code',
        role: '',
        title: 'Project',
    };
    const result = resolveSlots([browser, editor], [terminal, browser], {
        slotCount: 3,
        autoAssign: true,
    });
    assert.equal(result.entries[2].descriptor.appId, editor.appId);
    assert.equal(result.changed, true);
});

test('places windows beyond the numbered capacity into overflow', () => {
    const editor = {...terminal, appId: 'code.desktop', title: 'Editor'};
    const result = resolveSlots([terminal, browser, editor], [], {
        slotCount: 2,
        autoAssign: true,
    });
    assert.equal(result.entries.length, 3);
    assert.equal(result.entries[2].descriptor.appId, editor.appId);
});

test('swaps slots without mutating the original entry list', () => {
    const entries = [{descriptor: terminal}, {descriptor: browser}];
    const swapped = swapEntries(entries, 0, 1);
    assert.equal(swapped[0].descriptor.appId, browser.appId);
    assert.equal(entries[0].descriptor.appId, terminal.appId);
});

test('serializes the visible arrangement back to fixed bindings', () => {
    const entries = [
        {descriptor: browser, binding: null},
        {descriptor: null, binding: terminal},
    ];
    const bindings = bindingsFromEntries(entries, 2);
    assert.equal(descriptorKey(bindings[0]), descriptorKey(browser));
    assert.equal(descriptorKey(bindings[1]), descriptorKey(terminal));
});
