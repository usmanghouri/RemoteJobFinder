import { HttpClient } from '@angular/common/http';
import { inject, Injectable } from '@angular/core';
import { Observable } from 'rxjs';
import { API_URL } from '../config';
import { ChatRequest, ChatResponse } from '../models/chat';

@Injectable({ providedIn: 'root' })
export class ChatService {
  private http = inject(HttpClient);

  send(request: ChatRequest): Observable<ChatResponse> {
    return this.http.post<ChatResponse>(`${API_URL}/chat/message`, request);
  }
}