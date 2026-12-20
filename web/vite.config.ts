/// <reference types="vitest/config" />
import { fileURLToPath, URL } from 'node:url';
import tailwindcss from '@tailwindcss/vite';
import { tanstackRouter } from '@tanstack/router-plugin/vite';
import react from '@vitejs/plugin-react';
import { defineConfig, loadEnv } from 'vite';

export default defineConfig(({ mode }) => {
    const env = loadEnv(mode, process.cwd(), '');

    return {
        plugins: [
            // Must run before the React plugin so generated route files are transformed too.
            tanstackRouter({ target: 'react', autoCodeSplitting: true }),
            react(),
            tailwindcss(),
        ],
        resolve: {
            alias: { '@': fileURLToPath(new URL('./src', import.meta.url)) },
        },
        server: {
            port: 5173,
            proxy: {
                // Same-origin in dev: no CORS round-trips, identical URLs to production behind nginx.
                '/api': { target: env.API_PROXY_TARGET || 'http://localhost:5201', changeOrigin: true },
            },
        },
        build: {
            sourcemap: true,
        },
        test: {
            globals: true,
            environment: 'jsdom',
            setupFiles: ['./src/test/setup.ts'],
            css: false,
            restoreMocks: true,
            coverage: {
                provider: 'v8',
                include: ['src/**/*.{ts,tsx}'],
                exclude: ['src/**/*.test.{ts,tsx}', 'src/routeTree.gen.ts', 'src/test/**'],
            },
        },
    };
});
