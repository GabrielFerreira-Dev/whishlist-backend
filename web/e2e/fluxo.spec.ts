import { expect, test } from '@playwright/test';

test('organizador monta a lista e o convidado contribui', async ({ page, browser }) => {
  page.on('dialog', (dialog) => dialog.accept());

  await page.goto('/entrar');
  await page.getByRole('button', { name: 'Criar conta' }).click();
  await page.getByLabel('Nome').fill('Ana');
  await page.getByLabel('E-mail').fill(`ana-${Date.now()}@example.com`);
  await page.getByLabel('Senha').fill('senha1234');
  await page.getByRole('button', { name: 'Criar conta' }).click();

  await expect(page.getByRole('heading', { name: 'Meus eventos' })).toBeVisible();
  await page.getByLabel('Nome').fill('Casamento');
  await page.getByRole('button', { name: 'Criar evento' }).click();
  await expect(page.getByRole('heading', { name: 'Casamento' })).toBeVisible();

  await page.getByLabel('Chave Pix').fill('ana@pix');
  await page.getByRole('button', { name: 'Salvar' }).click();

  await page.getByLabel('Nova categoria').fill('Micro-ondas');
  await page.getByRole('button', { name: 'Adicionar categoria' }).click();
  await page.getByRole('button', { name: 'Adicionar opção' }).click();
  const dialog = page.getByRole('dialog');
  await dialog.getByLabel('Título').fill('Micro-ondas 20L');
  await dialog.getByLabel('Preço (R$)').fill('700');
  await dialog.getByRole('button', { name: 'Salvar' }).click();
  await expect(page.getByText('Micro-ondas 20L')).toBeVisible();

  const link = await page.locator('a[href*="/lista/"]').getAttribute('href');
  const guest = await (await browser.newContext()).newPage();
  await guest.goto(link!);
  await guest.getByRole('button', { name: 'Contribuir' }).click();
  await guest.getByLabel('Valor (R$)').fill('210');
  await guest.getByLabel('Seu nome').fill('Bia');
  await guest.getByRole('button', { name: 'Confirmar' }).click();
  await expect(guest.getByText('ana@pix')).toBeVisible();
  await guest.getByRole('button', { name: 'Fechar' }).click();
  await expect(guest.getByText('30% da lista já foi presenteada')).toBeVisible();

  await page.reload();
  await expect(page.getByText('Bia')).toBeVisible();
  await page.getByRole('button', { name: 'Confirmar' }).click();
  await expect(page.getByText('confirmada')).toBeVisible();
});
