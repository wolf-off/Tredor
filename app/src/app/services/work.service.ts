import { Injectable, inject } from '@angular/core';
import { HttpClient } from '@angular/common/http';
import { Observable } from 'rxjs';
import { WorkItem, WorkUpsert } from '../models/work';

const BASE = 'http://localhost:5180/api';

@Injectable({ providedIn: 'root' })
export class WorkService {
  private readonly http = inject(HttpClient);

  getBySubject(subjectId: number): Observable<WorkItem[]> {
    return this.http.get<WorkItem[]>(`${BASE}/subjects/${subjectId}/works`);
  }

  getById(id: number): Observable<WorkItem> {
    return this.http.get<WorkItem>(`${BASE}/works/${id}`);
  }

  create(subjectId: number, data: WorkUpsert): Observable<WorkItem> {
    return this.http.post<WorkItem>(`${BASE}/subjects/${subjectId}/works`, data);
  }

  update(id: number, data: WorkUpsert): Observable<void> {
    return this.http.put<void>(`${BASE}/works/${id}`, data);
  }

  delete(id: number): Observable<void> {
    return this.http.delete<void>(`${BASE}/works/${id}`);
  }
}
