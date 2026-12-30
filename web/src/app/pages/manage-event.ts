import { CurrencyPipe, DatePipe } from '@angular/common';
import { HttpClient, HttpErrorResponse } from '@angular/common/http';
import { Component, inject, input, OnInit, signal } from '@angular/core';
import { NonNullableFormBuilder, Validators } from '@angular/forms';
import { MatDialog } from '@angular/material/dialog';
import { Router } from '@angular/router';
import { Observable } from 'rxjs';
import {
  Contribution,
  errorMessage,
  Option,
  OwnerCategory,
  OwnerEvent,
  ProductDetails,
} from '../core/models';
import { STATUS_LABEL, UI } from '../core/ui';
import { OptionDialog } from './option-dialog';

@Component({
  imports: [...UI, CurrencyPipe, DatePipe],
  template: `
    <main class="page">
      @if (error()) {
        <p class="error" role="alert">{{ error() }}</p>
      }
      @if (event(); as event) {
        <h1>{{ event.name }}</h1>
        <mat-progress-bar [value]="event.progressPercent" aria-label="Progresso geral" />
        <p>{{ event.progressPercent }}% da lista</p>

        <mat-card class="card stack">
          <h2>Compartilhar</h2>
          <div class="row">
            <a class="grow" [href]="shareUrl(event)" target="_blank">{{ shareUrl(event) }}</a>
            <button matButton="tonal" (click)="copy(event)">
              {{ copied() ? 'Copiado' : 'Copiar link' }}
            </button>
          </div>
        </mat-card>

        <mat-card class="card">
          <form class="stack" [formGroup]="details" (ngSubmit)="saveDetails()">
            <h2>Dados do evento</h2>
            <div class="row">
              <mat-form-field class="grow"
                ><mat-label>Nome</mat-label><input matInput formControlName="name"
              /></mat-form-field>
              <mat-form-field
                ><mat-label>Data</mat-label><input matInput type="date" formControlName="date"
              /></mat-form-field>
            </div>
            <mat-form-field
              ><mat-label>Mensagem aos convidados</mat-label
              ><textarea matInput formControlName="description"></textarea>
            </mat-form-field>
            <mat-form-field>
              <mat-label>Chave Pix</mat-label><input matInput formControlName="pixKey" />
              <mat-hint>Mostrada só a quem registra uma contribuição</mat-hint>
            </mat-form-field>
            <div class="row spread">
              <button matButton="filled">Salvar</button>
              <button matButton type="button" class="error" (click)="remove(event)">
                Excluir evento
              </button>
            </div>
          </form>
        </mat-card>

        @for (category of event.categories; track category.id) {
          <mat-card class="card stack">
            <div class="row spread">
              <h2>{{ category.name }}</h2>
              <span class="badge">{{ labels[category.status] }}</span>
            </div>
            <mat-progress-bar
              [value]="category.progressPercent"
              [attr.aria-label]="'Progresso de ' + category.name"
            />
            <span class="muted">
              {{ category.progressPercent }}% · meta {{ category.goal | currency }} · arrecadado
              {{ category.raised | currency }}
            </span>

            <div>
              @for (option of category.options; track option.id) {
                <div class="option">
                  @if (option.imageUrl) {
                    <img [src]="option.imageUrl" alt="" referrerpolicy="no-referrer" />
                  }
                  <div class="info">
                    @if (option.url) {
                      <a [href]="option.url" target="_blank" rel="noopener noreferrer">{{
                        option.title
                      }}</a>
                    } @else {
                      {{ option.title }}
                    }
                    <div class="muted">
                      {{ option.store }} {{ option.brand }} · {{ option.totalPrice | currency }}
                    </div>
                  </div>
                  <button matButton (click)="editOption(category, option)">Editar</button>
                  <button matButton (click)="removeOption(category, option)">Remover</button>
                </div>
              }
            </div>

            @if (category.contributions.length) {
              <h3>Contribuições</h3>
              @for (c of category.contributions; track c.id) {
                <div class="option">
                  <div class="info">
                    <strong>{{ c.contributorName }}</strong>
                    {{ c.type === 'Purchase' ? 'comprou ' + c.optionTitle : 'contribuiu' }} ·
                    {{ c.amount | currency }}
                    <div class="muted">
                      {{ c.createdAtUtc | date: 'dd/MM HH:mm' }} ·
                      {{ contributionStatus[c.status] }}
                      @if (c.message) {
                        · “{{ c.message }}”
                      }
                    </div>
                  </div>
                  @if (c.status === 'Pending') {
                    <button matButton="tonal" (click)="setContribution(category, c, 'confirm')">
                      Confirmar
                    </button>
                  }
                  @if (c.status !== 'Cancelled') {
                    <button matButton (click)="setContribution(category, c, 'cancel')">
                      Cancelar
                    </button>
                  }
                </div>
              }
            }

            <div class="row spread">
              <button matButton="tonal" (click)="editOption(category, null)">
                Adicionar opção
              </button>
              <button matButton (click)="removeCategory(category)">Excluir categoria</button>
            </div>
          </mat-card>
        }

        <mat-card class="card">
          <div class="row">
            <mat-form-field class="grow" subscriptSizing="dynamic">
              <mat-label>Nova categoria</mat-label>
              <input
                matInput
                [formControl]="newCategory"
                placeholder="Micro-ondas"
                (keydown.enter)="addCategory()"
              />
            </mat-form-field>
            <button matButton="filled" (click)="addCategory()">Adicionar categoria</button>
          </div>
        </mat-card>
      }
    </main>
  `,
})
export class ManageEvent implements OnInit {
  private readonly http = inject(HttpClient);
  private readonly dialog = inject(MatDialog);
  private readonly router = inject(Router);
  private readonly fb = inject(NonNullableFormBuilder);

  readonly id = input.required<string>();
  protected readonly event = signal<OwnerEvent | null>(null);
  protected readonly error = signal('');
  protected readonly copied = signal(false);
  protected readonly labels = STATUS_LABEL;
  protected readonly contributionStatus = {
    Pending: 'aguardando conferência',
    Confirmed: 'confirmada',
    Cancelled: 'cancelada',
  };
  protected readonly newCategory = this.fb.control('');
  protected readonly details = this.fb.group({
    name: ['', Validators.required],
    date: '',
    description: '',
    pixKey: '',
  });

  private get url() {
    return `/api/events/${this.id()}`;
  }

  ngOnInit() {
    this.run(this.http.get<OwnerEvent>(this.url), (e) => this.fill(e));
  }

  shareUrl(event: OwnerEvent) {
    return `${location.origin}/lista/${event.shareToken}`;
  }

  copy(event: OwnerEvent) {
    void navigator.clipboard.writeText(this.shareUrl(event)).then(() => this.copied.set(true));
  }

  saveDetails() {
    if (this.details.invalid) return;
    const v = this.details.getRawValue();
    this.run(this.http.put<OwnerEvent>(this.url, { ...v, date: v.date || null }), (e) =>
      this.fill(e),
    );
  }

  remove(event: OwnerEvent) {
    if (!confirm(`Excluir “${event.name}” com todas as contribuições?`)) return;
    this.http.delete(this.url).subscribe({
      next: () => void this.router.navigate(['/eventos']),
      error: (e: HttpErrorResponse) => this.error.set(errorMessage(e)),
    });
  }

  addCategory() {
    const name = this.newCategory.value.trim();
    if (!name) return;
    this.run(this.http.post<OwnerEvent>(`${this.url}/categories`, { name }), () =>
      this.newCategory.reset(),
    );
  }

  removeCategory(category: OwnerCategory) {
    if (confirm(`Excluir a categoria “${category.name}”?`))
      this.run(this.http.delete<OwnerEvent>(`${this.url}/categories/${category.id}`));
  }

  editOption(category: OwnerCategory, option: Option | null) {
    this.dialog
      .open<OptionDialog, Option | null, ProductDetails>(OptionDialog, {
        data: option,
        width: '560px',
      })
      .afterClosed()
      .subscribe((details) => {
        if (!details) return;
        const base = `${this.url}/categories/${category.id}/options`;
        this.run(
          option
            ? this.http.put<OwnerEvent>(`${base}/${option.id}`, details)
            : this.http.post<OwnerEvent>(base, details),
        );
      });
  }

  removeOption(category: OwnerCategory, option: Option) {
    if (confirm(`Remover “${option.title}”?`))
      this.run(
        this.http.delete<OwnerEvent>(`${this.url}/categories/${category.id}/options/${option.id}`),
      );
  }

  setContribution(category: OwnerCategory, c: Contribution, action: 'confirm' | 'cancel') {
    if (action === 'cancel' && !confirm(`Cancelar a contribuição de ${c.contributorName}?`)) return;
    this.run(
      this.http.post<OwnerEvent>(
        `${this.url}/categories/${category.id}/contributions/${c.id}/${action}`,
        {},
      ),
    );
  }

  private fill(event: OwnerEvent) {
    this.details.setValue({
      name: event.name,
      date: event.date ?? '',
      description: event.description ?? '',
      pixKey: event.pixKey ?? '',
    });
  }

  // Toda alteração devolve o evento atualizado.
  private run(request: Observable<OwnerEvent>, then?: (event: OwnerEvent) => void) {
    this.error.set('');
    request.subscribe({
      next: (event) => {
        this.event.set(event);
        then?.(event);
      },
      error: (e: HttpErrorResponse) => {
        this.error.set(errorMessage(e));
        window.scrollTo({ top: 0, behavior: 'smooth' });
      },
    });
  }
}
