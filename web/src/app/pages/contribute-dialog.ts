import { CurrencyPipe } from '@angular/common';
import { HttpClient, HttpErrorResponse } from '@angular/common/http';
import { Component, inject, signal } from '@angular/core';
import { NonNullableFormBuilder, Validators } from '@angular/forms';
import { MAT_DIALOG_DATA, MatDialogRef } from '@angular/material/dialog';
import { errorMessage, Option, PublicCategory, PublicEvent } from '../core/models';
import { UI } from '../core/ui';

export interface ContributeData {
  token: string;
  category: PublicCategory;
  // Preenchida quando o visitante está avisando que comprou uma opção.
  option: Option | null;
}

interface Receipt {
  pixKey: string | null;
  event: PublicEvent;
}

@Component({
  imports: [...UI, CurrencyPipe],
  template: `
    <h2 mat-dialog-title>{{ data.option ? 'Comprei este presente' : 'Contribuir' }}</h2>
    @if (receipt(); as receipt) {
      <mat-dialog-content class="stack">
        <p>Obrigado! Registramos a sua contribuição.</p>
        @if (!data.option) {
          @if (receipt.pixKey) {
            <p>Agora envie o Pix para:</p>
            <p>
              <strong style="overflow-wrap: anywhere">{{ receipt.pixKey }}</strong>
            </p>
          } @else {
            <p>Combine o pagamento diretamente com quem organiza o evento.</p>
          }
        }
      </mat-dialog-content>
      <mat-dialog-actions align="end"
        ><button matButton="filled" (click)="ref.close(receipt.event)">
          Fechar
        </button></mat-dialog-actions
      >
    } @else {
      <form [formGroup]="form" (ngSubmit)="send()">
        <mat-dialog-content class="stack">
          @if (data.option; as option) {
            <p>{{ option.title }} · {{ option.totalPrice | currency }}</p>
            <p class="muted">
              Isso fecha a categoria “{{ data.category.name }}” para outras pessoas.
            </p>
            @if (data.category.progressPercent > 0) {
              <p class="error">
                Atenção: esta categoria já recebeu contribuições em dinheiro ({{
                  data.category.progressPercent
                }}%).
              </p>
            }
          } @else {
            <p class="muted">
              Faltam {{ data.category.remaining | currency }} para “{{ data.category.name }}”.
            </p>
            <mat-form-field
              ><mat-label>Valor (R$)</mat-label
              ><input matInput type="number" step="0.01" min="0.01" formControlName="amount"
            /></mat-form-field>
          }
          <mat-form-field
            ><mat-label>Seu nome</mat-label><input matInput formControlName="name"
          /></mat-form-field>
          <mat-form-field
            ><mat-label>Mensagem (opcional)</mat-label
            ><textarea matInput formControlName="message"></textarea>
          </mat-form-field>
          @if (error()) {
            <p class="error" role="alert">{{ error() }}</p>
          }
        </mat-dialog-content>
        <mat-dialog-actions align="end">
          <button matButton type="button" mat-dialog-close>Cancelar</button>
          <button matButton="filled" [disabled]="busy()">Confirmar</button>
        </mat-dialog-actions>
      </form>
    }
  `,
})
export class ContributeDialog {
  private readonly http = inject(HttpClient);
  protected readonly ref = inject<MatDialogRef<ContributeDialog, PublicEvent>>(MatDialogRef);
  protected readonly data = inject<ContributeData>(MAT_DIALOG_DATA);
  protected readonly receipt = signal<Receipt | null>(null);
  protected readonly error = signal('');
  protected readonly busy = signal(false);
  protected readonly form = inject(NonNullableFormBuilder).group({
    name: ['', Validators.required],
    message: '',
    amount: [
      null as number | null,
      this.data.option ? [] : [Validators.required, Validators.min(0.01)],
    ],
  });

  send() {
    if (this.form.invalid) return this.form.markAllAsTouched();

    const { name, message, amount } = this.form.getRawValue();
    const base = `/api/public/events/${this.data.token}/categories/${this.data.category.id}`;
    const request = this.data.option
      ? this.http.post<Receipt>(`${base}/purchases`, {
          optionId: this.data.option.id,
          name,
          message,
        })
      : this.http.post<Receipt>(`${base}/contributions`, { name, message, amount });

    this.busy.set(true);
    request.subscribe({
      next: (receipt) => {
        // Depois de registrado, fechar de qualquer jeito deve atualizar a lista.
        this.ref.disableClose = true;
        this.receipt.set(receipt);
      },
      error: (e: HttpErrorResponse) => {
        this.error.set(errorMessage(e));
        this.busy.set(false);
      },
    });
  }
}
