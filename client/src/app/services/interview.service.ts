import { HttpClient } from '@angular/common/http';
import { inject, Injectable } from '@angular/core';
import { Observable } from 'rxjs';
import { API_URL } from '../config';
import {
  InterviewNextRequest,
  InterviewNextResponse,
  InterviewReport,
  InterviewReportRequest,
} from '../models/interview';

@Injectable({ providedIn: 'root' })
export class InterviewService {
  private http = inject(HttpClient);

  next(req: InterviewNextRequest): Observable<InterviewNextResponse> {
    return this.http.post<InterviewNextResponse>(`${API_URL}/interview/next`, req);
  }

  report(req: InterviewReportRequest): Observable<InterviewReport> {
    return this.http.post<InterviewReport>(`${API_URL}/interview/report`, req);
  }

  pdf(report: InterviewReport): Observable<Blob> {
    return this.http.post(`${API_URL}/interview/report/pdf`, report, { responseType: 'blob' });
  }
}