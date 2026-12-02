import { defineConfig } from 'vite';

export default defineConfig({
  server: {
    port: 5173,
    proxy: {
      // Proxies Equipment #1 to local Blazor WASM dev server during local development
      '/labs/vbnet-winforms': {
        target: 'http://localhost:5155',
        changeOrigin: true,
        ws: true,
        rewrite: (path) => path.replace(/^\/labs\/vbnet-winforms/, '') || '/'
      }
    }
  },
  preview: {
    proxy: {}
  },
  build: {
    outDir: 'dist',
    emptyOutDir: true
  }
});
