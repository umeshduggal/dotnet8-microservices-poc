import { Injectable } from '@angular/core';
import { HttpClient } from '@angular/common/http';
import { tap } from 'rxjs/operators';

@Injectable({ providedIn: 'root' })
export class AuthService {
  constructor(private http: HttpClient) {}

  login(user: string, pass: string) {
    return this.http.post<{token:string}>(`/api/identity/auth/login`, null, { params: { user, pass } })
      .pipe(tap(res => localStorage.setItem('token', res.token)));
  }

  logout() { localStorage.removeItem('token'); }
  get token() { return localStorage.getItem('token'); }
}
