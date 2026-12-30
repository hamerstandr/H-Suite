// Run against the actual published folders when supplied, or stage the same inputs for standalone tests.
const fs = require('node:fs'), path = require('node:path'), os = require('node:os');
if (process.env.HSUITE_CONNECTOR_ROOT) {
  module.exports = path.resolve(process.env.HSUITE_CONNECTOR_ROOT);
} else {
  const source = path.join(__dirname, '../../apps/DownloadManagerH/DownloadManagerH/DownloadManager/Extensions');
  const root = fs.mkdtempSync(path.join(os.tmpdir(), 'dmh-connector-'));
  process.on('exit', () => fs.rmSync(root, { recursive: true, force: true }));
  for (const browser of ['Chrome', 'Edge', 'Firefox']) {
    fs.cpSync(path.join(source, 'Chrome'), path.join(root, browser), { recursive: true });
  }
  fs.copyFileSync(path.join(source, 'Firefox/manifest.json'), path.join(root, 'Firefox/manifest.json'));
  module.exports = root;
}
