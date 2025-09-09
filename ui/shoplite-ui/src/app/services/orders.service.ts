import { Injectable } from '@angular/core';
import { HttpClient } from '@angular/common/http';

@Injectable({ providedIn: 'root' })
export class OrdersService {
  constructor(private http: HttpClient) {}
  create(productId: string, quantity: number) {
    return this.http.post<{id:string}>(`/api/orders/orders`, { productId, quantity });
  }
}
