import { defineConfig } from 'vite';
import react from '@vitejs/plugin-react';

// public/ holds the published core (_framework/) and the data files, copied in by `npm run core`. The worker
// imports _framework/dotnet.js at run time, so Vite serves and copies it as it is, without bundling it.
export default defineConfig({
  plugins: [react()],
  worker: { format: 'es' },
});
