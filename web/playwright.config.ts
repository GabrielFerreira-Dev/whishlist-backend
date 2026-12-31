import { defineConfig } from '@playwright/test';

// Sobe a API e o front; precisa do PostgreSQL do docker compose.
export default defineConfig({
  testDir: 'e2e',
  use: { baseURL: 'http://localhost:4200', locale: 'pt-BR' },
  webServer: [
    {
      command: 'dotnet run --project ../src/Knowletter.Api --no-build',
      url: 'http://localhost:5080/swagger/index.html',
      reuseExistingServer: true,
      timeout: 120_000,
    },
    { command: 'npm start', url: 'http://localhost:4200', reuseExistingServer: true, timeout: 120_000 },
  ],
});
