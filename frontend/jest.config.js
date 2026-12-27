const path = require('path');

const root = path.join(__dirname, '..');
const srcFolder = path.join(__dirname, 'src');

// West of Greenwich, where a date mistaken for a moment in time shows a day early
process.env.TZ = 'America/New_York';

// Frontend unit tests. Imports resolve like the webpack build (from frontend/src), code is
// compiled with the repo's Babel config, and styles are replaced by a stub.
module.exports = {
  rootDir: root,
  roots: [srcFolder],
  testEnvironment: 'jsdom',
  testMatch: ['**/*.test.[jt]s?(x)'],
  moduleDirectories: ['node_modules', srcFolder, path.join(srcFolder, 'Shims')],
  moduleFileExtensions: ['ts', 'tsx', 'js', 'json'],
  moduleNameMapper: {
    '\\.css$': path.join(__dirname, 'test', 'styleStub.js')
  },
  transform: {
    '\\.[jt]sx?$': ['babel-jest', { configFile: path.join(__dirname, 'babel.config.js') }]
  }
};
