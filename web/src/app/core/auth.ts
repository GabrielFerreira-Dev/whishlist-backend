import {
  HttpClient,
  HttpErrorResponse,
  HttpInterceptorFn,
  HttpRequest,
} from '@angular/common/http';
import { inject, Injectable, signal } from '@angular/core';
import { CanActivateFn, Router } from '@angular/router';
import { catchError, finalize, Observable, shareReplay, switchMap, tap, throwError } from 'rxjs';

export interface Session {
  accessToken: string;
  refreshToken: string;
  user: { id: string; name: string; email: string };
}

const KEY = 'knowletter.session';

@Injectable({ providedIn: 'root' })
export class Auth {
  private readonly http = inject(HttpClient);
  private readonly router = inject(Router);
  private refreshing?: Observable<Session>;

  readonly session = signal<Session | null>(JSON.parse(localStorage.getItem(KEY) ?? 'null'));

  login(email: string, password: string) {
    return this.http
      .post<Session>('/api/auth/login', { email, password })
      .pipe(tap((s) => this.store(s)));
  }

  register(name: string, email: string, password: string) {
    return this.http
      .post<Session>('/api/auth/register', { name, email, password })
      .pipe(tap((s) => this.store(s)));
  }

  forgot(email: string) {
    return this.http.post<void>('/api/auth/forgot-password', { email });
  }

  reset(token: string, password: string) {
    return this.http.post<void>('/api/auth/reset-password', { token, password });
  }

  // O refresh token só vale uma vez: requisições simultâneas compartilham a mesma renovação.
  refresh(): Observable<Session> {
    return (this.refreshing ??= this.http
      .post<Session>('/api/auth/refresh', { refreshToken: this.session()?.refreshToken ?? '' })
      .pipe(
        tap((s) => this.store(s)),
        finalize(() => (this.refreshing = undefined)),
        shareReplay(1),
      ));
  }

  logout() {
    const refreshToken = this.session()?.refreshToken;
    if (refreshToken) this.http.post('/api/auth/logout', { refreshToken }).subscribe();
    this.clear();
  }

  clear() {
    this.store(null);
    void this.router.navigate(['/entrar']);
  }

  private store(session: Session | null) {
    if (session) localStorage.setItem(KEY, JSON.stringify(session));
    else localStorage.removeItem(KEY);
    this.session.set(session);
  }
}

export const signedIn: CanActivateFn = () =>
  inject(Auth).session() ? true : inject(Router).createUrlTree(['/entrar']);

export const authInterceptor: HttpInterceptorFn = (req, next) => {
  if (req.url.startsWith('/api/auth/') || req.url.startsWith('/api/public/')) return next(req);

  const auth = inject(Auth);
  const withToken = (r: HttpRequest<unknown>) =>
    r.clone({ setHeaders: { Authorization: `Bearer ${auth.session()?.accessToken}` } });

  return next(withToken(req)).pipe(
    catchError((error: HttpErrorResponse) => {
      if (error.status !== 401) return throwError(() => error);

      return auth.refresh().pipe(
        catchError((refreshError) => {
          auth.clear();
          return throwError(() => refreshError);
        }),
        switchMap(() => next(withToken(req))),
      );
    }),
  );
};
