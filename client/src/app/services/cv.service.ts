import { HttpClient } from '@angular/common/http';
import { inject, Injectable } from '@angular/core';
import { Observable } from 'rxjs';
import { API_URL } from '../config';
import { CvReviewResult, CvUploadResponse } from '../models/cv';

@Injectable({ providedIn: 'root' })
export class CvService {
  private http = inject(HttpClient);

  upload(file: File): Observable<CvUploadResponse> {
    const form = new FormData();
    form.append('file', file);
    return this.http.post<CvUploadResponse>(`${API_URL}/cv/upload`, form);
  }

  review(cvText: string, targetRole: string): Observable<CvReviewResult> {
    return this.http.post<CvReviewResult>(`${API_URL}/cv/review`, {
      cvText,
      targetRole: targetRole.trim() || null,
    });
  }
}