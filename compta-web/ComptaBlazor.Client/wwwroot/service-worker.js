// In development, always fetch from the network and do not enable offline support.
// This is because caching would make development dangerous (ignoring changed files).
self.addEventListener('fetch', () => { });
