import { Component } from '@angular/core';
import { CommonModule } from '@angular/common';
import { FormsModule } from '@angular/forms';
import { CatalogService, Product } from '../services/catalog.service';
import { OrdersService } from '../services/orders.service';

@Component({
  standalone: true,
  selector: 'app-catalog',
  imports: [CommonModule, FormsModule],
  template: `
  <div class="card">
    <h3>Products</h3>
    <button (click)="refresh()">Refresh</button>
    <table *ngIf="products.length">
      <thead><tr><th>Name</th><th>Price</th><th>Actions</th></tr></thead>
      <tbody>
        <tr *ngFor="let p of products">
          <td>{{p.name}}</td>
          <td>{{p.price | number:'1.2-2'}}</td>
          <td>
            <input [(ngModel)]="p.price" style="width:100px">
            <button (click)="updatePrice(p)">Update Price</button>
            <button (click)="order(p)">Order x1</button>
          </td>
        </tr>
      </tbody>
    </table>
  </div>

  <div class="card">
    <h3>Create Product</h3>
    <form (ngSubmit)="create()">
      <input [(ngModel)]="newName" name="name" placeholder="Name" required>
      <input [(ngModel)]="newPrice" name="price" type="number" step="0.01" placeholder="Price" required>
      <button>Create</button>
      <span *ngIf="msg" style="margin-left:12px">{{msg}}</span>
    </form>
  </div>
  `
})
export class CatalogComponent {
  products: Product[] = [];
  newName = 'Keyboard';
  newPrice = 1999.99;
  msg = '';
  constructor(private api: CatalogService, private orders: OrdersService) { this.refresh(); }
  refresh() { this.api.list().subscribe(p => this.products = p); }
  create() {
    this.api.create({ name: this.newName, price: this.newPrice }).subscribe({
      next: _ => { this.msg = 'Created ✔'; this.refresh(); },
      error: _ => this.msg = 'Create failed'
    });
  }
  updatePrice(p: Product) {
    this.api.updatePrice(p.id, +p.price).subscribe({
      next: _ => { this.msg = 'Price updated ✔'; this.refresh(); },
      error: _ => this.msg = 'Update failed'
    });
  }
  order(p: Product) {
    this.orders.create(p.id, 1).subscribe({
      next: _ => this.msg = 'Order placed ✔',
      error: _ => this.msg = 'Order failed'
    });
  }
}
