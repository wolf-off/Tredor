import { Injectable, inject } from '@angular/core';
import { HttpClient } from '@angular/common/http';
import { Observable } from 'rxjs';
import { PendingSubjectGroup, ResponseDetail, ReplyUpsert, ResponseEmail, ProcessResult } from '../models/response';

const BASE = 'http://localhost:5180/api';

@Injectable({ providedIn: 'root' })
export class ResponseService {
  private readonly http = inject(HttpClient);

  getDashboard(): Observable<PendingSubjectGroup[]> {
    return this.http.get<PendingSubjectGroup[]>(`${BASE}/dashboard`);
  }

  getById(id: number): Observable<ResponseDetail> {
    return this.http.get<ResponseDetail>(`${BASE}/responses/${id}`);
  }

  getEmail(id: number): Observable<ResponseEmail> {
    return this.http.get<ResponseEmail>(`${BASE}/responses/${id}/email`);
  }

  getAttachmentUrl(id: number, index: number): string {
    return `${BASE}/responses/${id}/email/attachments/${index}`;
  }

  getAttachmentText(id: number, index: number): Observable<string> {
    return this.http.get(`${BASE}/responses/${id}/email/attachments/${index}`, { responseType: 'text' });
  }

  process(id: number): Observable<ProcessResult> {
    return this.http.post<ProcessResult>(`${BASE}/responses/${id}/process`, {});
  }

  reply(id: number, data: ReplyUpsert): Observable<void> {
    return this.http.post<void>(`${BASE}/responses/${id}/reply`, data);
  }
}
