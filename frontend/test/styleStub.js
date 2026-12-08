// CSS modules in tests: each class name is returned as itself
module.exports = new Proxy({}, { get: (target, name) => (name === '__esModule' ? false : name) });
