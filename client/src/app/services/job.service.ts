import { HttpClient, HttpParams } from '@angular/common/http';
import { inject, Injectable } from '@angular/core';
import { Observable } from 'rxjs';
import { API_URL } from '../config';
import { Job } from '../models/job';

@Injectable({ providedIn: 'root' })
export class JobService {
  private http = inject(HttpClient);

  search(query: string, category: string): Observable<Job[]> {
    let params = new HttpParams();
    if (query.trim()) params = params.set('query', query.trim());
    if (category) params = params.set('category', category);
    return this.http.get<Job[]>(`${API_URL}/jobs`, { params });
  }
}