import { Component, inject } from '@angular/core';
import { MatButtonModule } from '@angular/material/button';
import { MatToolbarModule } from '@angular/material/toolbar';
import { RouterLink, RouterOutlet } from '@angular/router';
import { Auth } from './core/auth';

@Component({
  selector: 'app-root',
  imports: [RouterOutlet, RouterLink, MatToolbarModule, MatButtonModule],
  template: `
    <mat-toolbar>
      <a matButton routerLink="/eventos">Knowletter</a>
      <span style="flex: 1"></span>
      @if (auth.session(); as session) {
        <span class="muted">{{ session.user.name }}</span>
        <button matButton (click)="auth.logout()">Sair</button>
      }
    </mat-toolbar>
    <router-outlet />
  `,
})
export class App {
  protected readonly auth = inject(Auth);
}
