import { setupServer } from 'msw/node';

// Tests never reach a real backend: each test registers the responses it needs with `server.use(...)`.
export const server = setupServer();
