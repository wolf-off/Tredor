import { Injectable, inject } from '@angular/core';
import { HttpClient } from '@angular/common/http';
import { Observable } from 'rxjs';
import { PendingSubjectGroup, ResponseDetail, ReplyUpsert } from '../models/response';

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

  reply(id: number, data: ReplyUpsert): Observable<void> {
    return this.http.post<void>(`${BASE}/responses/${id}/reply`, data);
  }
}
