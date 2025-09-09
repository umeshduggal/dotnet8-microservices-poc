import { Component } from '@angular/core';
import { CommonModule } from '@angular/common';
import { FormsModule } from '@angular/forms';
import { AuthService } from '../services/auth.service';

@Component({
  standalone: true,
  selector: 'app-login',
  imports: [CommonModule, FormsModule],
  template: `
  <div class="card">
    <h3>Login</h3>
    <form (ngSubmit)="submit()">
      <input [(ngModel)]="user" name="user" placeholder="user" required>
      <input [(ngModel)]="pass" name="pass" type="password" placeholder="password" required>
      <button>Login</button>
      <span *ngIf="msg" style="margin-left:12px">{{msg}}</span>
    </form>
  </div>
  `
})
export class LoginComponent {
  user = 'alice';
  pass = 'Pass#1234';
  msg = '';
  constructor(private auth: AuthService) {}
  submit() {
    this.auth.login(this.user, this.pass).subscribe({
      next: () => this.msg = 'Logged in ✔',
      error: () => this.msg = 'Login failed'
    });
  }
}
