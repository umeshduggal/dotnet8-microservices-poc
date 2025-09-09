import { Component } from '@angular/core';
import { CommonModule } from '@angular/common';
@Component({
  standalone: true,
  selector: 'app-orders',
  imports: [CommonModule],
  template: `
  <div class="card">
    <h3>Orders</h3>
    <p>For demo, create orders from the Catalog page.</p>
  </div>
  `
})
export class OrdersComponent {}
