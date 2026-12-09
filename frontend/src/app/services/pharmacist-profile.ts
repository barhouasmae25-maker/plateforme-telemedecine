
import { Injectable, inject } from '@angular/core';
import { HttpClient, HttpHeaders } from '@angular/common/http';
import { Observable } from 'rxjs';

const API_URL = 'http://localhost:5229/api/pharmacist/profile';

export interface PharmacistProfile {
  id: number;
  userId: string;
  firstName: string;
  lastName: string;
  email: string;
  phoneNumber: string;
  pharmacyName: string;
  licenseNumber: string;
  pharmacyAddress: string;
  city: string;
  createdAt: string;
}

export interface UpdatePharmacistProfileRequest {
  pharmacyName: string;
  licenseNumber: string;
  pharmacyAddress: string;
  city: string;
}

@Injectable({
  providedIn: 'root'
})
export class PharmacistProfileService {
  private http = inject(HttpClient);

  private getHeaders(): HttpHeaders {
    const token = localStorage.getItem('auth_token');

    return new HttpHeaders({
      Authorization: `Bearer ${token ?? ''}`
    });
  }

  getProfile(): Observable<PharmacistProfile> {
    return this.http.get<PharmacistProfile>(API_URL, {
      headers: this.getHeaders()
    });
  }

  updateProfile(
    data: UpdatePharmacistProfileRequest
  ): Observable<any> {
    return this.http.put(API_URL, data, {
      headers: this.getHeaders()
    });
  }
}
