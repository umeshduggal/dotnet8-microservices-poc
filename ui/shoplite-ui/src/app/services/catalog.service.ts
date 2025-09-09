import { Injectable } from '@angular/core';
import { HttpClient } from '@angular/common/http';

export interface Product { id: string; name: string; price: number; }

@Injectable({ providedIn: 'root' })
export class CatalogService {
  constructor(private http: HttpClient) {}
  list() { return this.http.get<Product[]>(`/api/catalog/products`); }
  create(p: Partial<Product>) { return this.http.post<Product>(`/api/catalog/products`, p); }
  updatePrice(id: string, price: number) { return this.http.put(`/api/catalog/products/${id}/price`, {}, { params: { newPrice: price } }); }
}
