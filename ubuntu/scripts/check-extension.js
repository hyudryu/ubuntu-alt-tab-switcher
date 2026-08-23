import {readFileSync} from 'node:fs';

const metadata = JSON.parse(readFileSync('metadata.json', 'utf8'));
const schema = readFileSync(
    'schemas/org.gnome.shell.extensions.ubuntu-alt-tab-switcher.gschema.xml',
    'utf8'
);

const requiredFiles = [
    'extension.js',
    'prefs.js',
    'stylesheet.css',
    'src/slotModel.js',
    'src/slotStore.js',
    'src/switcher.js',
];

if (metadata.uuid !== 'ubuntu-alt-tab-switcher@hyudryu')
    throw new Error('Unexpected extension UUID');
if (!schema.includes(metadata['settings-schema']))
    throw new Error('metadata.json and GSettings schema do not agree');

for (const file of requiredFiles)
    readFileSync(file);

console.log(`Validated ${metadata.name} ${metadata['version-name']}`);
