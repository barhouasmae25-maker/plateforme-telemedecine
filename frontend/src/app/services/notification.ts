
import { Injectable, inject } from '@angular/core';
import { HttpClient, HttpHeaders } from '@angular/common/http';
import { Observable } from 'rxjs';

const API_URL = 'http://localhost:5229/api/notifications';

export interface AppNotification {
  id: number;
  userId: string;
  title: string;
  message: string;
  type: string;
  relatedEntityId: number | null;
  isRead: boolean;
  createdAt: string;
}

export interface UnreadCountResponse {
  unreadCount: number;
}

export interface MarkAllReadResponse {
  message: string;
  updatedCount: number;
}

@Injectable({
  providedIn: 'root'
})
export class NotificationService {

  private http = inject(HttpClient);

  private getHeaders(): HttpHeaders {
    const token = localStorage.getItem('auth_token');

    return new HttpHeaders({
      Authorization: `Bearer ${token ?? ''}`
    });
  }

  // Récupérer toutes les notifications du patient
  getMyNotifications(): Observable<AppNotification[]> {
    return this.http.get<AppNotification[]>(
      API_URL,
      { headers: this.getHeaders() }
    );
  }

  // Nombre de notifications non lues
  getUnreadCount(): Observable<UnreadCountResponse> {
    return this.http.get<UnreadCountResponse>(
      `${API_URL}/unread-count`,
      { headers: this.getHeaders() }
    );
  }

  // Marquer une notification comme lue
  markAsRead(id: number): Observable<any> {
    return this.http.put(
      `${API_URL}/${id}/read`,
      {},
      { headers: this.getHeaders() }
    );
  }

  // Marquer toutes les notifications comme lues
  markAllAsRead(): Observable<MarkAllReadResponse> {
    return this.http.put<MarkAllReadResponse>(
      `${API_URL}/read-all`,
      {},
      { headers: this.getHeaders() }
    );
  }
}
