import { Component } from '@angular/core';
import { RouterLink, RouterOutlet } from '@angular/router';

@Component({
  selector: 'app-root',
  standalone: true,
  imports: [RouterOutlet, RouterLink],
  template: `
  <div class="container">
    <h2>ShopLite UI</h2>
    <nav>
      <a routerLink="/">Catalog</a>
      <a routerLink="/orders">Orders</a>
      <a routerLink="/login" style="float:right">Login</a>
    </nav>
    <router-outlet></router-outlet>
  </div>
  `
})
export class AppComponent {}
