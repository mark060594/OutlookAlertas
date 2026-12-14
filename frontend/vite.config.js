export default {
  base: './',
  cacheDir: '.vite-cache',
  server: { proxy: { '/api': { target: 'http://127.0.0.1:5080', ws: true } } },
}