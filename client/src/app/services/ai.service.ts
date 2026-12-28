import { HttpClient } from '@angular/common/http';
import { inject, Injectable } from '@angular/core';
import { Observable } from 'rxjs';
import { API_URL } from '../config';
import { CoverLetterRequest, CoverLetterResponse } from '../models/cover-letter';

@Injectable({ providedIn: 'root' })
export class AiService {
  private http = inject(HttpClient);

  generateCoverLetter(request: CoverLetterRequest): Observable<CoverLetterResponse> {
    return this.http.post<CoverLetterResponse>(`${API_URL}/cover-letter`, request);
  }
}