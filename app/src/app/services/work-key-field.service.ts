import { Injectable, inject } from '@angular/core';
import { HttpClient } from '@angular/common/http';
import { Observable } from 'rxjs';
import { WorkKeyFieldItem, WorkKeyFieldListItem, WorkKeyFieldUpsert } from '../models/work-key-field';

const BASE = 'http://localhost:5180/api';

@Injectable({ providedIn: 'root' })
export class WorkKeyFieldService {
  private readonly http = inject(HttpClient);

  getByWork(workId: number): Observable<WorkKeyFieldListItem[]> {
    return this.http.get<WorkKeyFieldListItem[]>(`${BASE}/works/${workId}/key-fields`);
  }

  getById(id: number): Observable<WorkKeyFieldItem> {
    return this.http.get<WorkKeyFieldItem>(`${BASE}/key-fields/${id}`);
  }

  create(workId: number, data: WorkKeyFieldUpsert): Observable<WorkKeyFieldItem> {
    return this.http.post<WorkKeyFieldItem>(`${BASE}/works/${workId}/key-fields`, data);
  }

  update(id: number, data: WorkKeyFieldUpsert): Observable<void> {
    return this.http.put<void>(`${BASE}/key-fields/${id}`, data);
  }

  delete(id: number): Observable<void> {
    return this.http.delete<void>(`${BASE}/key-fields/${id}`);
  }
}
