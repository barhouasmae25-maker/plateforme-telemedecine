
import { Injectable, inject } from '@angular/core';
import { HttpClient, HttpHeaders } from '@angular/common/http';
import { Observable } from 'rxjs';

const API_URL = 'http://localhost:5229/api/pharmacy-stock';

export interface PharmacyStock {
  id: number;
  medicineId: number;
  medicineName: string;
  activeIngredient: string;
  dosage: string;
  quantity: number;
  unitPrice: number;
  minimumStock: number;
  isLowStock: boolean;
  isAvailable: boolean;
  updatedAt: string;
}

export interface StockRequest {
  medicineId: number;
  quantity: number;
  unitPrice: number;
  minimumStock: number;
}

@Injectable({
  providedIn: 'root'
})
export class PharmacyStockService {
  private readonly http = inject(HttpClient);

  private getHeaders(): HttpHeaders {
    const token = localStorage.getItem('auth_token');

    return new HttpHeaders({
      Authorization: `Bearer ${token ?? ''}`
    });
  }

  // Consulter tout le stock
  getAll(): Observable<PharmacyStock[]> {
    return this.http.get<PharmacyStock[]>(API_URL, {
      headers: this.getHeaders()
    });
  }

  // Consulter un produit du stock
  getById(id: number): Observable<PharmacyStock> {
    return this.http.get<PharmacyStock>(`${API_URL}/${id}`, {
      headers: this.getHeaders()
    });
  }

  // Ajouter un produit au stock
  add(data: StockRequest): Observable<PharmacyStock> {
    return this.http.post<PharmacyStock>(API_URL, data, {
      headers: this.getHeaders()
    });
  }

  // Modifier le stock
  update(id: number, data: StockRequest): Observable<unknown> {
    return this.http.put(`${API_URL}/${id}`, data, {
      headers: this.getHeaders()
    });
  }

  // Supprimer un produit du stock
  delete(id: number): Observable<unknown> {
    return this.http.delete(`${API_URL}/${id}`, {
      headers: this.getHeaders()
    });
  }
}
