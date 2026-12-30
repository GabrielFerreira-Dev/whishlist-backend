import { DatePipe } from '@angular/common';
import { HttpClient, HttpErrorResponse } from '@angular/common/http';
import { Component, inject, signal } from '@angular/core';
import { NonNullableFormBuilder, Validators } from '@angular/forms';
import { Router, RouterLink } from '@angular/router';
import { errorMessage, EventSummary, OwnerEvent } from '../core/models';
import { UI } from '../core/ui';

@Component({
  imports: [...UI, RouterLink, DatePipe],
  template: `
    <main class="page">
      <h1>Meus eventos</h1>
      @for (event of events(); track event.id) {
        <mat-card class="card stack">
          <div class="row spread">
            <h2>{{ event.name }}</h2>
            <a matButton="tonal" [routerLink]="['/eventos', event.id]">Gerenciar</a>
          </div>
          <span class="muted">
            @if (event.date) {
              {{ event.date | date: 'dd/MM/yyyy' }} ·
            }
            {{ event.categoryCount }} {{ event.categoryCount === 1 ? 'categoria' : 'categorias' }} ·
            {{ event.progressPercent }}%
          </span>
          <mat-progress-bar
            [value]="event.progressPercent"
            [attr.aria-label]="'Progresso de ' + event.name"
          />
        </mat-card>
      } @empty {
        <p class="muted">Você ainda não tem eventos. Crie o primeiro abaixo.</p>
      }

      <mat-card class="card">
        <form class="stack" [formGroup]="form" (ngSubmit)="create()">
          <h2>Novo evento</h2>
          <div class="row">
            <mat-form-field class="grow"
              ><mat-label>Nome</mat-label
              ><input matInput formControlName="name" placeholder="Nosso casamento"
            /></mat-form-field>
            <mat-form-field
              ><mat-label>Data</mat-label><input matInput type="date" formControlName="date"
            /></mat-form-field>
          </div>
          @if (error()) {
            <p class="error" role="alert">{{ error() }}</p>
          }
          <button matButton="filled">Criar evento</button>
        </form>
      </mat-card>
    </main>
  `,
})
export class Events {
  private readonly http = inject(HttpClient);
  private readonly router = inject(Router);
  protected readonly events = signal<EventSummary[]>([]);
  protected readonly error = signal('');
  protected readonly form = inject(NonNullableFormBuilder).group({
    name: ['', Validators.required],
    date: '',
  });

  constructor() {
    this.http.get<EventSummary[]>('/api/events').subscribe({
      next: (events) => this.events.set(events),
      error: (e: HttpErrorResponse) => this.error.set(errorMessage(e)),
    });
  }

  create() {
    if (this.form.invalid) return this.form.markAllAsTouched();
    const { name, date } = this.form.getRawValue();
    this.http.post<OwnerEvent>('/api/events', { name, date: date || null }).subscribe({
      next: (event) => void this.router.navigate(['/eventos', event.id]),
      error: (e: HttpErrorResponse) => this.error.set(errorMessage(e)),
    });
  }
}
