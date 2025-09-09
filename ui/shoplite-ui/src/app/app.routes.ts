import { Routes } from '@angular/router';
import { CatalogComponent } from './pages/catalog.component';
import { LoginComponent } from './pages/login.component';
import { OrdersComponent } from './pages/orders.component';

export const routes: Routes = [
  { path: '', component: CatalogComponent },
  { path: 'login', component: LoginComponent },
  { path: 'orders', component: OrdersComponent },
  { path: '**', redirectTo: '' }
];
