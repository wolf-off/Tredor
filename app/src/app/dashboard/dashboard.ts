import { Component, inject, OnInit } from '@angular/core';
import { RouterLink } from '@angular/router';
import { DatePipe } from '@angular/common';
import { ResponseService } from '../services/response.service';
import { PendingSubjectGroup } from '../models/response';

@Component({
  selector: 'app-dashboard',
  imports: [RouterLink, DatePipe],
  templateUrl: './dashboard.html',
  styleUrl: './dashboard.css'
})
export class Dashboard implements OnInit {
  private readonly service = inject(ResponseService);

  groups: PendingSubjectGroup[] = [];
  loading = true;
  error: string | null = null;

  ngOnInit(): void {
    this.load();
  }

  load(): void {
    this.loading = true;
    this.error = null;

    this.service.getDashboard().subscribe({
      next: (groups) => {
        this.groups = groups;
        this.loading = false;
      },
      error: (err) => {
        this.error = err?.error?.message ?? err?.message ?? 'Не удалось загрузить сообщения';
        this.loading = false;
      }
    });
  }
}
