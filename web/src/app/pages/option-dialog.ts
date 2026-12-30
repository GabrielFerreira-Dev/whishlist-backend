import { HttpClient, HttpErrorResponse } from '@angular/common/http';
import { Component, inject, signal } from '@angular/core';
import { NonNullableFormBuilder, Validators } from '@angular/forms';
import { MAT_DIALOG_DATA, MatDialogRef } from '@angular/material/dialog';
import { errorMessage, Option, ProductDetails } from '../core/models';
import { UI } from '../core/ui';

interface Preview {
  title: string | null;
  store: string | null;
  brand: string | null;
  imageUrl: string | null;
  price: number | null;
}

@Component({
  imports: [...UI],
  template: `
    <h2 mat-dialog-title>{{ option ? 'Editar opção' : 'Adicionar opção' }}</h2>
    <form [formGroup]="form" (ngSubmit)="save()">
      <mat-dialog-content class="stack">
        <div class="row">
          <mat-form-field class="grow"
            ><mat-label>Link do produto</mat-label><input matInput type="url" formControlName="url"
          /></mat-form-field>
          <button matButton="tonal" type="button" (click)="fetch()" [disabled]="busy()">
            {{ busy() ? 'Buscando…' : 'Buscar dados' }}
          </button>
        </div>
        @if (notice()) {
          <p class="muted" role="status">{{ notice() }}</p>
        }
        <mat-form-field
          ><mat-label>Título</mat-label><input matInput formControlName="title"
        /></mat-form-field>
        <div class="row">
          <mat-form-field class="grow"
            ><mat-label>Loja</mat-label><input matInput formControlName="store"
          /></mat-form-field>
          <mat-form-field class="grow"
            ><mat-label>Marca</mat-label><input matInput formControlName="brand"
          /></mat-form-field>
        </div>
        <div class="row">
          <mat-form-field class="grow"
            ><mat-label>Preço (R$)</mat-label
            ><input matInput type="number" step="0.01" min="0" formControlName="price"
          /></mat-form-field>
          <mat-form-field class="grow"
            ><mat-label>Frete (R$)</mat-label
            ><input matInput type="number" step="0.01" min="0" formControlName="shipping"
          /></mat-form-field>
        </div>
        <mat-form-field
          ><mat-label>Endereço da imagem</mat-label
          ><input matInput type="url" formControlName="imageUrl"
        /></mat-form-field>
      </mat-dialog-content>
      <mat-dialog-actions align="end">
        <button matButton type="button" mat-dialog-close>Cancelar</button>
        <button matButton="filled">Salvar</button>
      </mat-dialog-actions>
    </form>
  `,
})
export class OptionDialog {
  private readonly http = inject(HttpClient);
  private readonly ref = inject<MatDialogRef<OptionDialog, ProductDetails>>(MatDialogRef);
  protected readonly option = inject<Option | null>(MAT_DIALOG_DATA);
  protected readonly busy = signal(false);
  protected readonly notice = signal('');
  protected readonly form = inject(NonNullableFormBuilder).group({
    url: this.option?.url ?? '',
    title: [this.option?.title ?? '', Validators.required],
    store: this.option?.store ?? '',
    brand: this.option?.brand ?? '',
    price: [this.option?.price ?? null, [Validators.required, Validators.min(0.01)]],
    shipping: this.option?.shipping ?? 0,
    imageUrl: this.option?.imageUrl ?? '',
  });

  fetch() {
    const url = this.form.getRawValue().url.trim();
    if (!url) return;

    this.busy.set(true);
    this.notice.set('');
    this.http.post<Preview>('/api/products/preview', { url }).subscribe({
      next: (p) => {
        const current = this.form.getRawValue();
        this.form.patchValue({
          title: p.title ?? current.title,
          store: p.store ?? current.store,
          brand: p.brand ?? current.brand,
          imageUrl: p.imageUrl ?? current.imageUrl,
          price: p.price ?? current.price,
        });
        this.notice.set(
          p.price
            ? 'Confira os dados antes de salvar.'
            : 'Não encontrei o preço. Preencha manualmente.',
        );
        this.busy.set(false);
      },
      error: (e: HttpErrorResponse) => {
        this.notice.set(errorMessage(e));
        this.busy.set(false);
      },
    });
  }

  save() {
    if (this.form.invalid) return this.form.markAllAsTouched();
    const v = this.form.getRawValue();
    this.ref.close({
      title: v.title,
      url: v.url || null,
      store: v.store || null,
      brand: v.brand || null,
      imageUrl: v.imageUrl || null,
      price: Number(v.price),
      shipping: Number(v.shipping || 0),
    });
  }
}
