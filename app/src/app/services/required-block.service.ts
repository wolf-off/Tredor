import { Injectable, inject } from '@angular/core';
import { HttpClient } from '@angular/common/http';
import { Observable } from 'rxjs';
import { RequiredBlockItem, RequiredBlockUpsert } from '../models/required-block';

const BASE = 'http://localhost:5180/api';

@Injectable({ providedIn: 'root' })
export class RequiredBlockService {
  private readonly http = inject(HttpClient);

  getByWork(workId: number): Observable<RequiredBlockItem[]> {
    return this.http.get<RequiredBlockItem[]>(`${BASE}/works/${workId}/blocks`);
  }

  getById(id: number): Observable<RequiredBlockItem> {
    return this.http.get<RequiredBlockItem>(`${BASE}/blocks/${id}`);
  }

  create(workId: number, data: RequiredBlockUpsert): Observable<RequiredBlockItem> {
    return this.http.post<RequiredBlockItem>(`${BASE}/works/${workId}/blocks`, data);
  }

  update(id: number, data: RequiredBlockUpsert): Observable<void> {
    return this.http.put<void>(`${BASE}/blocks/${id}`, data);
  }

  delete(id: number): Observable<void> {
    return this.http.delete<void>(`${BASE}/blocks/${id}`);
  }
}
